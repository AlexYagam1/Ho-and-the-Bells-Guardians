using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ValidateYarn
{
    public static object Run()
    {
        if(!Application.isPlaying)throw new Exception("Run in Play Mode.");
        var controller=Object.FindAnyObjectByType<PlayerCombatController>();
        var motor=controller.GetComponent<AdventurePlayerMotor>();
        var enemy=Object.FindObjectsByType<EnemyBrain>().First(e=>e.IsAlive);
        var checks=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        var playerPose=new Pose(motor.transform.position,motor.transform.rotation);
        var camera=Camera.main;var cameraPose=new Pose(camera.transform.position,camera.transform.rotation);
        var enemyPose=new Pose(enemy.transform.position,enemy.transform.rotation);var originalArena=enemy.arena;
        var ownSettings=Object.Instantiate(controller.yarn.settings);ownSettings.yarnCooldown=0;
        var fakeVisual=new GameObject("Yarn validation appearance");var appearance=fakeVisual.AddComponent<CatAppearance>();
        var fighter=controller.gameObject.AddComponent<CatFighter>();fighter.settings=ownSettings;fighter.appearance=appearance;
        var yarn=controller.gameObject.AddComponent<YarnAbility>();yarn.settings=ownSettings;yarn.fighter=fighter;yarn.firstPerson=controller.yarn.firstPerson;
        var obstacles=new List<GameObject>();float originalHealth=enemy.Health;
        void RestoreEnemy()
        {
            enemy.EndPull();if(enemy.agent.enabled && enemy.agent.isOnNavMesh)enemy.agent.Warp(enemyPose.position);
            else enemy.transform.position=enemyPose.position;
            enemy.transform.rotation=enemyPose.rotation;Physics.SyncTransforms();
        }
        void Aim(float distance)
        {
            motor.ResetToPose(enemyPose.position-Vector3.forward*distance,Quaternion.identity);
            camera.transform.SetPositionAndRotation(motor.transform.position+Vector3.up*1.37f,Quaternion.LookRotation(enemy.AimPoint-(motor.transform.position+Vector3.up*1.37f)));
            Physics.SyncTransforms();
        }
        try
        {
            controller.Cancel();Aim(4);
            yarn.Tick(true,false,.1f);Check(yarn.Target==enemy,"mira identifica inimigo");
            Check(!yarn.Ready,"distância de quatro metros exige carga");
            yarn.Tick(true,false,.5f);Check(yarn.Ready,"carga suficiente habilita alvo próximo");
            yarn.Tick(false,true,.016f);Check(yarn.Pulling && enemy.Pulled,"soltar inicia puxada");
            yarn.Tick(false,false,.3f);
            Check(Vector3.Distance(enemy.transform.position,motor.transform.position+motor.transform.forward*1.5f)<.3f,"inimigo para à frente do jogador");
            Check(!yarn.Pulling && !enemy.Pulled,"puxada termina sem deixar navegação suspensa");
            Check(enemy.Health==originalHealth,"lã não aplica dano");RestoreEnemy();
            Aim(9);yarn.Tick(true,false,3);Check(yarn.Ready && Mathf.Abs(yarn.AvailableRange-ownSettings.yarnMaxRange)<.001f,"carga longa atinge o limite configurado");
            yarn.Tick(true,false,5);Check(yarn.AvailableRange<=ownSettings.yarnMaxRange,"segurar além da carga não aumenta alcance máximo");yarn.Cancel();
            Aim(ownSettings.yarnMaxRange+2);yarn.Tick(true,false,3);Check(!yarn.Target && !yarn.Ready,"inimigo além do alcance máximo não pode ser marcado");yarn.Cancel();
            Aim(4);yarn.Tick(true,false,1);
            var wall=new GameObject("Yarn validation wall");obstacles.Add(wall);wall.transform.position=motor.transform.position+Vector3.forward*2+Vector3.up;
            wall.AddComponent<BoxCollider>().size=new Vector3(3,3,.2f);Physics.SyncTransforms();
            yarn.Tick(true,false,.1f);Check(!yarn.Target && !yarn.Ready,"parede remove a marca e impede disparar");yarn.Cancel();wall.SetActive(false);Physics.SyncTransforms();
            Aim(4);yarn.Tick(true,false,1);yarn.Tick(false,true,.016f);var before=enemy.transform.position;
            wall.SetActive(true);Physics.SyncTransforms();yarn.Tick(false,false,.2f);
            Check(!yarn.Pulling && Vector3.Distance(before,enemy.transform.position)<.05f,"parede surgindo durante a puxada interrompe a lã");wall.SetActive(false);RestoreEnemy();
            var safe=new GameObject("Yarn validation safe zone");obstacles.Add(safe);safe.transform.position=enemyPose.position-Vector3.forward*1.3f;
            var zone=safe.AddComponent<SafeRecruitmentZone>();zone.size=Vector3.one;
            before=enemy.transform.position;enemy.BeginPull();enemy.PullTowards(before-Vector3.forward*3,.2f);
            Check(Vector3.Distance(before,enemy.transform.position)<.05f,"puxada não atravessa área segura");enemy.EndPull();safe.SetActive(false);RestoreEnemy();
            enemy.arena=new Bounds(enemyPose.position,new Vector3(2,8,2));enemy.BeginPull();enemy.PullTowards(enemyPose.position+Vector3.right*2,.2f);enemy.EndPull();
            Check(enemy.Returning,"lã pode tirar inimigo da arena");int attacks=enemy.fighter.AttacksStarted;enemy.SendMessage("Update");
            Check(enemy.fighter.AttacksStarted==attacks && !enemy.fighter.Busy,"inimigo fora da arena retorna sem iniciar ataque");
            RestoreEnemy();enemy.SendMessage("Update");enemy.agent.Warp(enemyPose.position+Vector3.right*2);enemy.SendMessage("Update");
            Check(enemy.Inside(enemy.transform.position),"movimento normal não permite escapar da arena");
            return Save(checks);
        }
        finally
        {
            yarn.Cancel();enemy.arena=originalArena;RestoreEnemy();motor.ResetToPose(playerPose.position,playerPose.rotation);
            camera.transform.SetPositionAndRotation(cameraPose.position,cameraPose.rotation);
            Object.Destroy(yarn);Object.Destroy(fighter);Object.Destroy(fakeVisual);Object.Destroy(ownSettings);
            foreach(var obstacle in obstacles)if(obstacle)Object.Destroy(obstacle);
        }
    }
    private static object Save(List<string> checks)
    {
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        Directory.CreateDirectory("Temp/CombatValidation");File.WriteAllText("Temp/CombatValidation/yarn.json",json);return json;
    }
}
