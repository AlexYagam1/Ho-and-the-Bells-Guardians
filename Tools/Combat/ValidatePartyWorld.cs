using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed class ValidatePartyWorld
{
    public static string Result="Not started";
    private readonly List<string> checks=new List<string>();
    private PartyController party;private AdventurePlayerMotor motor;private CatHealth health;
    private string[] team;private string active,chosen,downed;private MotionSnapshot motion;
    private Vector3 destination,previous;private float started;private int phase;private bool persistence;
    private readonly Dictionary<string,(int lives,int bank,float timer)> states=new Dictionary<string,(int,int,float)>();
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var runner=new ValidatePartyWorld();runner.party=PartyController.Instance;runner.motor=runner.party.GetComponent<AdventurePlayerMotor>();runner.health=runner.party.GetComponent<CatHealth>();
        runner.team=PartySession.Team.ToArray();runner.active=PartySession.ActiveId;runner.motion=runner.motor.CaptureMotion();runner.persistence=PartySession.PersistenceEnabled;
        foreach(var character in runner.party.roster){var m=PartySession.Member(character.id);runner.states[character.id]=(m.lives,m.bankedHearts,m.unavailable);}
        PartySession.PersistenceEnabled=false;Result="Running";runner.started=Time.realtimeSinceStartup;
        try
        {
            PartySession.HealAll();runner.party.RebuildCompanions();runner.chosen=PartySession.Team.First(id=>id!=PartySession.ActiveId);
            runner.destination=runner.party.Followers[runner.chosen].transform.position;runner.previous=runner.party.transform.position;
            runner.Check(runner.party.RequestSwitch(Array.IndexOf(PartySession.Team,runner.chosen)),"troca manual aceita integrante disponível");
            EditorApplication.update+=runner.Tick;
        }
        catch(Exception e){runner.Finish(e.Message);}
    }
    private void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
    private void Tick()
    {
        try
        {
            if(Time.realtimeSinceStartup-started>15)throw new Exception("Tempo excedido em fase "+phase);
            if(party.Busy)return;
            if(phase==0)
            {
                Check(PartySession.ActiveId==chosen,"controle muda para integrante escolhido");
                Check(Vector3.Distance(party.transform.position,destination)<.6f,"controle assume posição física do aliado");
                Check(party.Followers.ContainsKey(active) && Vector3.Distance(party.Followers[active].transform.position,previous)<.8f,"gato anterior permanece na posição antiga");
                Check(party.Followers.Count==PartySession.Team.Length-1,"troca mantém quantidade de companheiros");
                downed=PartySession.ActiveId;PartySession.SetLives(downed,1);Check(health.TakeDamage(),"dano final aceito no controlado");phase=1;return;
            }
            if(phase==1)
            {
                Check(PartySession.ActiveId!=downed,"derrota troca automaticamente de gato");
                var member=PartySession.Member(downed);Check(member.lives==0 && member.unavailable>28,"derrotado fica indisponível com timer");
                PartySession.CollectHeart();Check(member.bankedHearts==1 && !member.Available,"coração fica reservado durante indisponibilidade");
                PartySession.Tick(30);party.RebuildCompanions();Check(member.Available && member.lives==2,"retorno aplica vida base e coração reservado");
                Check(party.Followers.ContainsKey(downed),"integrante recuperado reaparece como companheiro");
                var zone=Object.FindAnyObjectByType<SafeRecruitmentZone>();var point=zone.console.position-zone.console.forward*2;point.y=zone.transform.position.y+.05f;
                motor.ResetToPose(point,Quaternion.LookRotation(zone.console.forward));PartySession.Down(downed);zone.Open();
                Check(zone.IsOpen && zone.camera.enabled,"recrutamento abre câmera ampla");
                Check(zone.previewRoots.Length==8 && zone.previewRoots.All(t=>t && t.gameObject.activeSelf),"oito gatos apresentados em fileira");
                Check(PartySession.Team.All(id=>PartySession.Member(id).lives==7 && PartySession.Member(id).unavailable==0),"área segura recupera todos imediatamente");
                Check(party.GetComponent<AdventurePlayerInput>().RecruitmentActive,"recrutamento bloqueia controles de combate");
                var menu=zone.GetComponent<RecruitmentMenu>();Check(menu.Assign(0,"nimbo"),"escolha de personagem no recrutamento");
                Check(party.CommitTeam(new[]{"nimbo","mare"}),"equipe pode ser reduzida a dois");
                Check(!party.CommitTeam(new[]{"nimbo"}),"recrutamento rejeita equipe de um");
                Check(!party.CommitTeam(new[]{"nimbo","nimbo"}),"recrutamento rejeita integrantes duplicados");
                zone.Close();Check(!zone.camera.enabled && !party.GetComponent<AdventurePlayerInput>().RecruitmentActive,"fechar devolve câmera e controles");
                Finish("Passed");
            }
        }
        catch(Exception e){Finish("FAIL: "+e.Message);}
    }
    private void Finish(string result)
    {
        EditorApplication.update-=Tick;
        foreach(var zone in SafeRecruitmentZone.All.ToArray())if(zone && zone.IsOpen)zone.Close();
        // Restore the live fixture; profile writes stayed disabled for every team change.
        PartySession.SetTeam(team);PartySession.ActiveId=active;
        foreach(var entry in states){var m=PartySession.Member(entry.Key);m.lives=entry.Value.lives;m.bankedHearts=entry.Value.bank;m.unavailable=entry.Value.timer;}
        party.Character(active).Apply(party.appearance);party.GetComponent<PartyTarget>().characterId=active;health.RestoreLives(PartySession.Member(active).lives);
        motor.RestoreMotion(motion);party.RebuildCompanions();PartySession.PersistenceEnabled=persistence;
        Result=result;Directory.CreateDirectory("Temp/CombatValidation");
        File.WriteAllText("Temp/CombatValidation/party-world.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented));
        if(result!="Passed")Debug.LogError(result);
    }
}
