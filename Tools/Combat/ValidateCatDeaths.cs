using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed class ValidateCatDeaths
{
    private readonly List<string> checks=new List<string>(),errors=new List<string>();
    private PartyController party;
    private EnemyBrain[] enemies;
    private CatDeathPresentation bag,needle,controlled,companion;
    private string oldId,companionId;
    private float started;
    private int phase;
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var test=new ValidateCatDeaths();test.party=PartyController.Instance;
        PartySession.PersistenceEnabled=false;test.party.HealAtSafeArea();
        test.enemies=Object.FindObjectsByType<EnemyBrain>().Take(2).ToArray();
        for(int i=0;i<2;i++)
        {
            var enemy=test.enemies[i];enemy.fighter.appearance.needle=i==1;enemy.fighter.appearance.Apply();
            test.Check(enemy.ReceiveHit(new AttackImpact(91000+i,6,test.party.transform,enemy.AimPoint)),"golpe fatal aceito "+i);
            var death=CatDeathPresentation.Play(enemy.fighter.appearance,null,enemy.defeatParticles);
            test.Check(death && !enemy.IsAlive && !enemy.fighter.appearance.gameObject.activeSelf,"morte substitui visual vivo "+i);
            test.Check(!death.Animator.applyRootMotion && death.Animator.runtimeAnimatorController.animationClips.Single(c=>c.name=="Die").isLooping==false,"Die único e sem root motion "+i);
            test.Check(!enemy.ReceiveHit(new AttackImpact(92000+i,6,test.party.transform,enemy.AimPoint)),"não duplica derrota "+i);
            if(i==0)test.bag=death;else test.needle=death;
        }
        var follower=test.party.Followers.Values.First(f=>f.GetComponent<CatFighter>().appearance.needle);
        var target=follower.GetComponent<PartyTarget>();test.companionId=target.characterId;
        PartySession.SetLives(target.characterId,1);
        test.Check(target.ReceiveHit(new AttackImpact(93000,1,test.enemies[0].transform,target.AimPoint)),"companheiro recebe golpe fatal");
        test.companion=CatDeathPresentation.Play(follower.GetComponent<CatFighter>().appearance,target.characterId);
        test.Check(test.companion && !follower.gameObject.activeSelf,"companheiro anima após sair da formação");
        test.oldId=PartySession.ActiveId;var health=test.party.GetComponent<CatHealth>();health.RestoreLives(1);
        test.Check(health.TakeDamage(),"controlado recebe golpe fatal");
        test.controlled=CatDeathPresentation.Play(test.party.appearance,test.oldId);
        test.Check(test.controlled,"controlado deixa corpo completo no local");
        test.started=Time.time;Application.logMessageReceived+=test.Log;EditorApplication.update+=test.Tick;
    }
    private void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
    private void Log(string message,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors.Add(message);}
    private void Tick()
    {
        float elapsed=Time.time-started;
        try
        {
            if(errors.Count>0)throw new Exception(string.Join("\n",errors));
            if(phase==0 && elapsed>.45f)
            {
                Check(bag && needle && bag.Animator.GetCurrentAnimatorStateInfo(0).IsName("Die") && needle.Animator.GetCurrentAnimatorStateInfo(0).IsName("Die"),"os dois rigs executam Die por frames reais");
                Check(bag.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime>0 && needle.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime>0,"as duas animações avançam");
                Check(PartySession.ActiveId!=oldId && controlled,"troca ocorre antes do fim da morte");
                Check(PartySession.Member(oldId).unavailable>28 && PartySession.Member(companionId).unavailable>28,"timers de trinta segundos preservados");
                Check(party.GetComponent<FirstPersonBody>().ShowingFirstPerson && party.GetComponent<FirstPersonBody>().VisibleCopies>0,"novo controlado mantém corpo em primeira pessoa");
                phase=1;
            }
            if(phase==1 && elapsed>2.3f)
            {
                Check(!bag && !needle && !controlled && !companion,"visuais desaparecem após clip, pose final e efeito");
                Check(enemies.All(e=>!e.IsAlive),"inimigos aguardam o timer de reaparecimento");phase=2;
            }
            if(phase==2 && elapsed>15.3f)
            {
                Check(enemies.All(e=>e.IsAlive && e.fighter.appearance.gameObject.activeSelf),"inimigos retornam após quinze segundos");
                Check(enemies.All(e=>!e.fighter.Animator.GetCurrentAnimatorStateInfo(0).IsName("Die")),"reaparecimento sai do estado de morte");
                Finish("Passed");
            }
            if(elapsed>20)throw new Exception("Tempo excedido na fase "+phase);
        }
        catch(Exception e){Finish("FAIL: "+e.Message);}
    }
    private void Finish(string result)
    {
        Application.logMessageReceived-=Log;EditorApplication.update-=Tick;
        Directory.CreateDirectory("Temp/CombatValidation");
        File.WriteAllText("Temp/CombatValidation/deaths.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,count=checks.Count,checks,errors},Newtonsoft.Json.Formatting.Indented));
        if(result!="Passed")Debug.LogError(result);
    }
}
