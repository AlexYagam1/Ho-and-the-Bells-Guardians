using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static class ValidateIntegration
{
    public static object Run()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var checks=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        var party=PartyController.Instance;var body=party.GetComponent<FirstPersonBody>();
        var appearance=body.appearance;var definition=party.ActiveCharacter;var fighter=party.GetComponent<CatFighter>();
        var camera=Camera.main;var pose=new Pose(camera.transform.position,camera.transform.rotation);
        var fixture=new GameObject("Aim validation fixture");fixture.transform.position=new Vector3(1500,20,1500);
        try
        {
            Check(party.roster.Length==8 && party.roster.All(c=>c.portrait && c.palette),"oito personagens com retratos e pelagens");
            Check(party.roster.Count(c=>c.needle)==4,"quatro bolsas e quatro agulhas");
            Check(party.Followers.Count==PartySession.Team.Length-1,"apenas integrantes não controlados seguem o jogador");
            foreach(bool needle in new[]{false,true})for(int model=0;model<4;model++)
            {
                fighter.Cancel();appearance.model=model;appearance.needle=needle;appearance.Apply();
                body.SendMessage("LateUpdate");
                var full=appearance.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name.StartsWith("G.Calda"));
                var headless=(needle?body.needleMeshes:body.backpackMeshes)[model];
                Check(headless && headless.triangles.Length<full.sharedMesh.triangles.Length,"cabeça removida em "+needle+"/"+model);
                Check(body.ShowingFirstPerson && body.VisibleCopies==(needle?2:3),"corpo e equipamento visíveis em primeira pessoa "+needle+"/"+model);
                Check(full.shadowCastingMode==ShadowCastingMode.ShadowsOnly,"modelo completo mantém sombra "+needle+"/"+model);
                Check(fighter.Animator.HasState(0,Animator.StringToHash("Hit")),"Hit disponível "+needle+"/"+model);
                Check(fighter.Animator.runtimeAnimatorController.animationClips.Single(c=>c.name=="Hit").isLooping==false,"Hit sem loop "+needle+"/"+model);
            }
            var input=party.GetComponent<AdventurePlayerInput>();input.SetRecruitmentActive(true);body.SendMessage("LateUpdate");
            Check(!body.ShowingFirstPerson && body.VisibleCopies==0,"câmera externa esconde cópias sem cabeça");
            Check(appearance.GetComponentsInChildren<SkinnedMeshRenderer>().All(r=>r.shadowCastingMode==ShadowCastingMode.On),"câmera externa mostra gato completo");
            input.SetRecruitmentActive(false);body.SendMessage("LateUpdate");
            var marker=new GameObject("Alvo de interação");marker.transform.SetParent(fixture.transform,false);marker.transform.localPosition=Vector3.forward*2;
            var site=marker.AddComponent<HoAndTheBells.World.IslandPortalSite>();var box=marker.AddComponent<BoxCollider>();box.isTrigger=true;box.size=Vector3.one;
            marker.AddComponent<AimInteractionSurface>().target=site;
            camera.transform.SetPositionAndRotation(fixture.transform.position,Quaternion.identity);Physics.SyncTransforms();
            Check(AimQuery.Interaction(camera,3,party.transform)==site,"mira seleciona alvo à frente");
            camera.transform.rotation=Quaternion.Euler(0,90,0);
            Check(!AimQuery.Interaction(camera,3,party.transform),"proximidade sem mirar não interage");camera.transform.rotation=Quaternion.identity;
            var wall=new GameObject("Parede de interação");wall.transform.SetParent(fixture.transform,false);wall.transform.localPosition=Vector3.forward;
            wall.AddComponent<BoxCollider>().size=new Vector3(2,2,.1f);Physics.SyncTransforms();
            Check(!AimQuery.Interaction(camera,3,party.transform),"parede bloqueia interação");wall.SetActive(false);Physics.SyncTransforms();
            Check(!AimQuery.Interaction(camera,.5f,party.transform),"distância máxima de interação respeitada");
            Check(party.GetComponent<PlayerCombatController>() && party.GetComponent<YarnAbility>(),"combate e lã conectados ao jogador");
            Check(Object.FindObjectsByType<BreakableBarrel>().Count(b=>!string.IsNullOrEmpty(b.persistentId) && b.persistentId.StartsWith("test-barrel-"))==6,"seis barris no campo de testes");
            Check(Object.FindObjectsByType<EnemyBrain>().Length==3,"três inimigos na arena");
            return Save(checks);
        }
        finally
        {
            party.GetComponent<AdventurePlayerInput>().SetRecruitmentActive(false);definition.Apply(appearance);body.SendMessage("LateUpdate");
            camera.transform.SetPositionAndRotation(pose.position,pose.rotation);Object.Destroy(fixture);
        }
    }
    private static object Save(List<string> checks)
    {
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        Directory.CreateDirectory("Temp/CombatValidation");File.WriteAllText("Temp/CombatValidation/integration.json",json);return json;
    }
}
