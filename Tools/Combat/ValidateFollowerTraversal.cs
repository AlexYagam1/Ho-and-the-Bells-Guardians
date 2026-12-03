using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HoAndTheBells.Audio;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed class ValidateFollowerTraversal
{
    public static string Result="Not started";
    private readonly List<string> checks=new List<string>();
    private PartyController party;private CompanionFollower follower;private AdventurePlayerMotor motor;
    private MotionSnapshot original;private bool enabled;private float started,peak;private int phase,sounds;
    private bool second;private static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    private Vector3 start=new Vector3(-46,0,-5),landing;
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var r=new ValidateFollowerTraversal();r.party=PartyController.Instance;r.motor=r.party.GetComponent<AdventurePlayerMotor>();r.original=r.motor.CaptureMotion();r.enabled=r.motor.enabled;
        r.motor.enabled=false;r.motor.ResetToPose(new Vector3(-30,.05f,-10),Quaternion.identity);
        var obj=Object.Instantiate(r.party.companionPrefab,r.start,Quaternion.identity);obj.name="Temporary follower traversal";
        r.follower=obj.GetComponent<CompanionFollower>();r.follower.Configure(r.party,r.party.roster[1]);obj.GetComponent<CatFighter>().Animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        r.started=Time.realtimeSinceStartup;Result="Running";
        try{r.StartJump(false);EditorApplication.update+=r.Tick;}catch(Exception e){r.Finish("FAIL: "+e.Message);}
    }
    private void Check(bool condition,string text){if(!condition)throw new Exception(text);checks.Add(text);}
    private void StartJump(bool twice)
    {
        typeof(CompanionFollower).GetMethod("Teleport",Flags).Invoke(follower,new object[]{start});
        landing=start+Vector3.right*(twice?4.8f:2.7f);peak=0;second=false;
        Check((bool)typeof(CompanionFollower).GetMethod("TryJump",Flags).Invoke(follower,new object[]{landing}),twice?"trajetória de salto duplo validada":"trajetória de salto simples validada");
        Check(follower.Flying,"travessia usa controlador aéreo");
        sounds=follower.GetComponent<MovementAudio>().PlayedCount;
    }
    private void Tick()
    {
        try
        {
            if(Time.realtimeSinceStartup-started>12)throw new Exception("Tempo excedido");
            peak=Mathf.Max(peak,follower.transform.position.y-start.y);
            if(follower.GetComponent<CatFighter>().Animator.GetCurrentAnimatorStateInfo(0).IsName("DoubleJump"))second=true;
            if(phase<2 && follower.Flying)return;
            if(phase==0)
            {
                Check(Vector3.Distance(follower.transform.position,landing)<.6f,"salto simples pousa no ponto navegável");
                Check(peak>1 && peak<1.4f,"altura de salto simples usa AirImpulse");
                phase=1;StartJump(true);return;
            }
            if(phase==1)
            {
                Check(Vector3.Distance(follower.transform.position,landing)<.6f,"salto duplo pousa no ponto navegável");
                Check(peak>1.4f && second,"segundo impulso apresenta animação e ganho vertical");
                Check(follower.GetComponent<MovementAudio>().PlayedCount>=sounds+2,"segundo impulso emite salto duplo e dash");
                motor.RestoreMotion(original);phase=2;return;
            }
            if(Vector3.Distance(follower.transform.position,party.transform.position)>6)return;
            Check(Vector3.Distance(follower.transform.position,party.transform.position)<6,"separação grande recupera companheiro perto do líder");
            Check(Physics.Raycast(follower.transform.position+Vector3.up*.4f,Vector3.down,.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"recuperação escolhe chão físico");
            Finish("Passed");
        }
        catch(Exception e){Finish("FAIL: "+e.Message);}
    }
    private void Finish(string result)
    {
        EditorApplication.update-=Tick;Result=result;
        motor.enabled=enabled;motor.RestoreMotion(original);if(follower)Object.Destroy(follower.gameObject);
        Directory.CreateDirectory("Temp/CombatValidation");File.WriteAllText("Temp/CombatValidation/follower-traversal.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented));
        if(result!="Passed")Debug.LogError(result);
    }
}
