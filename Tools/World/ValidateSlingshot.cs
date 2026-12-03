using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

public sealed class ValidateSlingshot
{
    private PartyController party;
    private PlayerSlingshotController sling;
    private AdventurePlayerMotor motor;
    private CharacterController capsule;
    private SlingshotSite site;
    private PauseMenuController pause;
    private readonly List<string> checks=new List<string>(),errors=new List<string>();
    private float started,phaseAt;
    private int phase;
    private Vector3 goal,pausedPosition;
    private Vector3[] followerPositions;
    private Mouse realMouse,virtualMouse;
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var t=new ValidateSlingshot();t.party=PartyController.Instance;t.sling=t.party.GetComponent<PlayerSlingshotController>();
        t.motor=t.party.GetComponent<AdventurePlayerMotor>();t.capsule=t.party.GetComponent<CharacterController>();
        t.site=Object.FindAnyObjectByType<SlingshotSite>();t.pause=Object.FindAnyObjectByType<PauseMenuController>();
        PartySession.PersistenceEnabled=false;t.sling.Abort();t.party.HealAtSafeArea();
        t.realMouse=Mouse.current;t.virtualMouse=InputSystem.AddDevice<Mouse>();t.virtualMouse.MakeCurrent();
        t.Place();t.party.appearance.needle=false;t.party.appearance.Apply();
        t.Check(!t.sling.TryBegin(t.site),"mochila não usa o estilingue");
        t.party.appearance.needle=true;t.party.appearance.Apply();
        t.Check(t.sling.TryBegin(t.site),"agulha inicia mirando na corda a menos de 2,5 m");
        t.Check(!t.party.RequestSwitch(1),"troca bloqueada durante preparação");
        t.Check(!SlingshotTrajectory.InSector(t.site,t.site.launch.position+Vector3.forward*7),"distância mínima de oito metros");
        t.Check(!SlingshotTrajectory.InSector(t.site,t.site.launch.position+Vector3.forward*41),"distância máxima de quarenta metros");
        t.Check(!SlingshotTrajectory.InSector(t.site,t.site.launch.position+Quaternion.Euler(0,31,0)*Vector3.forward*20),"fora dos sessenta graus é rejeitado");
        t.Check(!SlingshotTrajectory.SafeLanding(new Vector3(1000,0,1000),t.capsule,out _),"vazio não aceita aterrissagem");
        t.started=t.phaseAt=Time.realtimeSinceStartup;Application.logMessageReceived+=t.Log;EditorApplication.update+=t.Tick;
    }
    private void Place()
    {
        sling.Abort();motor.ResetToPose(site.launch.position,site.transform.rotation);motor.Simulate(Vector2.zero,false,false,.1f);
        party.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);
        Camera.main.transform.position=party.GetComponent<AdventurePlayerLook>().EyeTarget.position;Camera.main.transform.LookAt(site.interaction.position);
    }
    private void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
    private void Log(string message,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors.Add(message);}
    private void Next(int value){phase=value;phaseAt=Time.realtimeSinceStartup;}
    private void Tick()
    {
        try
        {
            if(errors.Count>0)throw new Exception(string.Join("\n",errors));
            if(Time.realtimeSinceStartup-started>25)throw new Exception("Timeout na fase "+phase);
            switch(phase)
            {
                case 0:
                    if(sling.Phase!=PlayerSlingshotController.Stage.Selecting)return;
                    Check(!party.GetComponent<FirstPersonBody>().ShowingFirstPerson,"câmera externa mostra o gato completo");
                    Check(Cursor.lockState==CursorLockMode.None,"cursor livre na seleção");
                    Check(sling.TryGetNeedleTip(out var tip),"ponta real da agulha disponível");
                    var vertices=site.rope.sharedMesh.vertices;var middle=vertices.Where(v=>Mathf.Abs(v.x-site.RopeCenter.x)<.01f).ToArray();
                    var center=middle.Aggregate(Vector3.zero,(sum,v)=>sum+v)/middle.Length;
                    Check(Vector3.Distance(site.AttachmentPoint,tip)<.03f,"centro da corda acompanha a ponta");
                    goal=site.launch.position+site.transform.forward*20;
                    Check(SlingshotTrajectory.TryPlan(site,capsule,goal,motor.ScriptedGravity,out var arc,out _),"destino livre gera arco válido");
                    Check(Vector3.Distance(arc.Point(arc.duration),arc.landing)<.001f,"parábola termina no destino indicado");
                    var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="Slingshot validation obstruction";obstacle.transform.position=arc.Point(arc.duration*.5f)+Vector3.up*.8f;obstacle.transform.localScale=new Vector3(3,4,.3f);Physics.SyncTransforms();
                    bool obstructed=!SlingshotTrajectory.TryPlan(site,capsule,goal,motor.ScriptedGravity,out _,out _);Object.DestroyImmediate(obstacle);Physics.SyncTransforms();
                    Check(obstructed,"obstáculo interceptando o arco impede lançar");
                    Check(sling.TryCancelSelection(),"cancelamento disponível antes do lançamento");Next(1);break;
                case 1:
                    if(sling.Active)return;
                    Check(!party.GetComponent<AdventurePlayerInput>().SlingshotActive && !site.User,"cancelamento libera controle e corda");
                    Place();Check(sling.TryBegin(site),"estilingue pode ser reutilizado após cancelar");Next(2);break;
                case 2:
                    if(sling.Phase!=PlayerSlingshotController.Stage.Selecting)return;
                    followerPositions=party.Followers.Values.Select(f=>f.transform.position).ToArray();
                    Check(sling.TryLaunch(goal),"clique em destino válido inicia voo");Check(!party.RequestSwitch(1),"troca bloqueada durante voo");
                    pause.Pause();pausedPosition=party.transform.position;Next(3);break;
                case 3:
                    if(Time.realtimeSinceStartup-phaseAt<.2f)return;
                    Check(Time.timeScale==0 && Vector3.Distance(pausedPosition,party.transform.position)<.001f,"pausa congela o voo");
                    Check(party.Followers.Values.Select((f,i)=>Vector3.Distance(f.transform.position,followerPositions[i])).All(d=>d<.05f),"companheiros aguardam durante a seleção e o voo");
                    pause.Resume();party.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);Next(4);break;
                case 4:
                    if(sling.Active)return;
                    Check(Vector3.Distance(party.transform.position,sling.TargetPoint)<.12f,"pouso corresponde à prévia");
                    Check(Mathf.Abs(capsule.stepOffset-.3f)<.001f,"degrau automático restaurado após voo");
                    Check(party.GetComponent<FirstPersonBody>().ShowingFirstPerson,"retorno à primeira pessoa");Next(5);break;
                case 5:
                    if(Time.realtimeSinceStartup-phaseAt<8)return;
                    Check(party.Followers.Values.All(f=>Vector3.Distance(f.transform.position,party.transform.position)<7),"companheiros retomam formação no destino");
                    Place();Check(sling.TryBegin(site),"reutilização após aterrissar");
                    var health=party.GetComponent<CatHealth>();health.RestoreLives(1);health.TakeDamage();
                    Check(!sling.Active && !site.User,"derrota encerra interação antes da troca automática");Next(6);break;
                case 6:
                    if(Time.realtimeSinceStartup-phaseAt<.5f)return;
                    Place();party.appearance.needle=true;party.appearance.Apply();Check(sling.TryBegin(site),"novo integrante consegue usar a agulha");
                    party.GetComponent<AdventurePlayerInput>().SetSceneTransitionActive();Check(!sling.Active && !site.User,"transição de cena encerra interação");Finish("Passed");break;
            }
        }
        catch(Exception e){Finish("FAIL: "+e.Message);}
    }
    private void Finish(string result)
    {
        Application.logMessageReceived-=Log;EditorApplication.update-=Tick;
        if(pause.IsPaused)pause.Resume();sling.Abort();
        InputSystem.RemoveDevice(virtualMouse);if(realMouse!=null)realMouse.MakeCurrent();
        Directory.CreateDirectory("Temp/CombatValidation");File.WriteAllText("Temp/CombatValidation/slingshot.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,count=checks.Count,checks,errors},Newtonsoft.Json.Formatting.Indented));
        if(result!="Passed")Debug.LogError(result);
    }
}
