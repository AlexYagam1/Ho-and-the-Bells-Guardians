using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEditor;
using UnityEngine;

public sealed class TraceSlingshot
{
    private PlayerSlingshotController player;
    private float started;
    private bool launched;
    private readonly List<object> frames=new List<object>();
    public static void Begin()
    {
        var p=PartyController.Instance;var s=p.GetComponent<PlayerSlingshotController>();s.Abort();
        var site=Object.FindAnyObjectByType<SlingshotSite>();var motor=p.GetComponent<AdventurePlayerMotor>();
        p.appearance.needle=true;p.appearance.Apply();motor.ResetToPose(site.launch.position,Quaternion.identity);motor.Simulate(Vector2.zero,false,false,.1f);
        p.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);
        Camera.main.transform.position=p.GetComponent<AdventurePlayerLook>().EyeTarget.position;Camera.main.transform.LookAt(site.interaction.position);
        if(!s.TryBegin(site))throw new System.Exception("Could not begin: "+Newtonsoft.Json.JsonConvert.SerializeObject(new{p.Busy,motor.IsGrounded,aim=AimQuery.Interaction(Camera.main,2.5f,p.transform)?.name,clear=SlingshotTrajectory.ClearAt(site.launch.position,p.GetComponent<CharacterController>())}));
        var test=new TraceSlingshot {player=s,started=Time.time};EditorApplication.update+=test.Tick;
    }
    private void Tick()
    {
        if(player.Phase==PlayerSlingshotController.Stage.Selecting && !launched)
        {launched=true;player.TryLaunch(player.Site.launch.position+player.Site.transform.forward*20);}
        if(launched)
        {
            float t=(float)typeof(PlayerSlingshotController).GetField("flightTime",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(player);
            var c=player.GetComponent<CharacterController>();
            frames.Add(new{time=Time.time-started,phase=player.Phase.ToString(),flight=t,p=player.transform.position.ToString("F4"),expected=player.Preview.Point(t).ToString("F4"),flags=c.collisionFlags.ToString()});
        }
        if((launched && !player.Active) || Time.time-started>8)
        {
            EditorApplication.update-=Tick;File.WriteAllText("Temp/CombatValidation/slingshot-trace.json",Newtonsoft.Json.JsonConvert.SerializeObject(frames,Newtonsoft.Json.Formatting.Indented));
        }
    }
}
