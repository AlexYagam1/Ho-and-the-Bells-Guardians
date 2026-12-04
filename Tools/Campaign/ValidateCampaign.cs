using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
public sealed class ValidateCampaign
{
    private readonly List<string> checks=new List<string>();
    private int phase;
    private float at,start;
    private CampaignScene scene;
    private PartyController party;
    private YarnAnchorFlight flight;
    private CampaignBook book;
    private EnemyBrain ranged;
    private bool sawShot;
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play required");
        if(string.IsNullOrEmpty(CampaignStore.RootOverride))throw new Exception("Temporary profile required");
        var test=new ValidateCampaign();CampaignStore.NewGame();PartySession.ReloadProfile();CampaignStore.Mark("opening");CampaignStore.Mark("departure");CampaignStore.Mark("sapphire");
        IslandTravel.Load(IslandTravel.BaseScene);test.start=test.at=Time.realtimeSinceStartup;EditorApplication.update+=test.Tick;
    }
    private void Check(bool condition,string message){if(!condition)throw new Exception(message);checks.Add(message);}
    private void Next(int p){phase=p;at=Time.realtimeSinceStartup;}
    private float Age=>Time.realtimeSinceStartup-at;
    private void Place(Vector3 ground)
    {
        var capsule=party.GetComponent<CharacterController>();var motor=party.GetComponent<AdventurePlayerMotor>();
        motor.ResetToPose(ground-Vector3.up*(capsule.center.y-capsule.height/2)+Vector3.up*.03f,Quaternion.identity);motor.Simulate(Vector2.zero,false,false,.08f);
        party.GetComponent<AdventurePlayerInput>().SetControlEnabled(false);
    }
    private Vector3 Floor(float x,float z)
    {if(!SlingshotTrajectory.Ground(new Vector3(x,100,z),200,party.transform,out var hit))throw new Exception("floor "+x+","+z);return hit.point;}
    private void Tick()
    {
        try
        {
            if(Time.realtimeSinceStartup-start>200)throw new Exception("Timeout phase "+phase);
            switch(phase)
            {
                case 0:
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.BaseScene || Age<3)return;
                    scene=CampaignScene.Instance;party=PartyController.Instance;if(!party || party.Busy)return;
                    Check(party.roster.Length==10,"dez personagens preservados, incluindo Ho e Grão");
                    Check(PartySession.Team.Contains("ho") && PartySession.Team.Contains("grao"),"irmãos na equipe inicial");
                    Check(!PartySession.SetTeam(new[]{"nimbo","mare"}),"irmãos não removíveis da campanha");
                    Check(!Object.FindAnyObjectByType<RubyNpcReward>().Pending,"rubi bloqueado antes do tutorial");
                    scene.TutorialAction("run");Check(CampaignStore.Data.tutorial==0,"etapa incorreta não avança tutorial");
                    foreach(var action in new[]{"move","run","jump","double","climb","switch","hit","pull"})scene.TutorialAction(action);
                    var anchor=Object.FindAnyObjectByType<YarnAnchor>();Place(Floor(anchor.transform.position.x,anchor.transform.position.z-4));
                    party.appearance.needle=false;party.appearance.Apply();flight=party.GetComponent<YarnAnchorFlight>();
                    Check(flight.TryPlan(anchor,out _),"arco e chegada da âncora válidos");Check(flight.Launch(anchor),"impulso da âncora iniciado");
                    Check(!party.RequestSwitch(1),"troca bloqueada durante impulso");Next(1);break;
                case 1:
                    if(flight.Active)return;Check(CampaignStore.Data.tutorial==9,"âncora completa etapa do tutorial");
                    book=Object.FindAnyObjectByType<CampaignBook>();Place(Floor(book.transform.position.x,book.transform.position.z-1.4f));book.Open();
                    Check(book.IsOpen,"livro abre na vila");Check(CampaignStore.Data.tutorial==10,"tutorial completo após abrir livro");book.Save();
                    Check(File.Exists(Path.Combine(CampaignStore.Root,"campaign-manual.json")),"save manual separado criado");
                    typeof(CampaignBook).GetMethod("Edit",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(book,null);
                    Check(book.recruitment.IsOpen,"livro transfere à edição da equipe");book.recruitment.Close();Next(2);break;
                case 2:
                    if(Age<.3f)return;Check(book.IsOpen,"retorno da edição mantém livro aberto");book.TryClose();
                    Check(!party.GetComponent<AdventurePlayerInput>().CampaignActive,"fechar livro libera bloqueio de campanha");
                    var reward=Object.FindAnyObjectByType<RubyNpcReward>();Check(reward.Pending,"rubi disponível após tutorial");
                    Place(Floor(reward.transform.position.x+2,reward.transform.position.z));var dialogue=Object.FindAnyObjectByType<CatDialogueController>();
                    Check(dialogue.Begin(reward.GetComponent<CatDialogueActor>()),"conversa de entrega inicia");dialogue.Abort();Check(!GemProgress.Has("ruby"),"interromper conversa não concede rubi");
                    Check(dialogue.Begin(reward.GetComponent<CatDialogueActor>()),"conversa pode reiniciar");dialogue.Skip();Check(GemProgress.Has("ruby"),"pular conversa concede rubi uma vez");
                    Check(!GemProgress.Grant("ruby"),"joia duplicada rejeitada");
                    CampaignStore.Save(false);Check(CampaignStore.CanContinue,"continue encontra save válido");
                    IslandTravel.Load(IslandTravel.LevelOneScene);Next(3);break;
                case 3:
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.LevelOneScene || Age<3)return;
                    party=PartyController.Instance;scene=CampaignScene.Instance;var enemies=Object.FindObjectsByType<EnemyBrain>();
                    Check(enemies.Length==6 && enemies.Count(e=>e.ranged)==2,"primeira ilha: seis inimigos, dois de distância");
                    Check(Object.FindObjectsByType<SafeRecruitmentZone>().All(z=>z.bookOnly),"recrutamento externo desativado");
                    foreach(var e in enemies)e.enabled=false;
                    ranged=enemies.First(e=>e.ranged);ranged.enabled=true;
                    Place(Floor(ranged.home.x,ranged.home.z+8));party.GetComponent<CatHealth>().RestoreAll();
                    foreach(var f in party.Followers.Values)if(f)f.enabled=false;
                    Next(4);break;
                case 4:
                    sawShot|=Object.FindObjectsByType<DarkYarnProjectile>().Length>0;
                    if(Age<5)return;Check(ranged.maximumHealth==4,"range possui quatro pontos de vida");
                    Check(sawShot,"range disparou projétil real após preparação");
                    GemProgress.Grant("sapphire");IslandTravel.Load(IslandTravel.LevelTwoScene);Next(5);break;
                case 5:
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.LevelTwoScene || Age<3)return;
                    party=PartyController.Instance;scene=CampaignScene.Instance;
                    Check(Object.FindObjectsByType<RailPuzzle>().Length==2,"ruínas: dois contrapesos");Check(Object.FindObjectsByType<YarnAnchor>().Length==2,"ruínas: duas âncoras");
                    foreach(var e in Object.FindObjectsByType<EnemyBrain>())e.enabled=false;
                    int id=20000;foreach(var p in Object.FindObjectsByType<RailPuzzle>())
                    {var source=new GameObject("Fixture pusher").transform;source.rotation=p.transform.rotation;for(int i=0;i<7;i++){source.position=p.handle.position-p.transform.forward*2;p.ReceiveHit(new AttackImpact(++id,1,source,p.AimPoint));}Object.Destroy(source.gameObject);Check(p.Complete,"contrapeso concluído "+p.name);}
                    Next(6);break;
                case 6:
                    if(Age<3)return;Check(Object.FindAnyObjectByType<RaisingPuzzleStairs>().Raised,"ponte ergue após os contrapesos");
                    var gem=Object.FindAnyObjectByType<GemPickup>();Check(gem.gem.id=="emerald" && gem.Collect(),"esmeralda coletável");Check(!gem.Collect(),"esmeralda não duplica");
                    IslandTravel.Load(IslandTravel.TempleScene);Next(7);break;
                case 7:
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.TempleScene || Age<2)return;
                    scene=CampaignScene.Instance;if(scene.Sequencing){scene.SkipCurrent();return;}
                    party=PartyController.Instance;var boss=Object.FindAnyObjectByType<DesfiadorBoss>();Check(boss.BellsRemaining==3 && boss.Phase==1,"chefe inicia com três guizos");
                    Check(!boss.CanBePulled,"chefe não deslocável pela lã");Check(!boss.ReceiveHit(new AttackImpact(30000,12,party.transform,boss.AimPoint)),"hits não removem guizos");boss.ReceiveBomb(30001,boss.transform.position,7);Check(boss.BellsRemaining==2,"primeira bomba remove um guizo");
                    boss.ReceiveBomb(30002,boss.transform.position,7);Check(boss.BellsRemaining==1,"segunda bomba remove um guizo");
                    boss.ReceiveBomb(30003,boss.transform.position,7);Check(CampaignStore.HasEvent("boss-defeated") && CampaignStore.Data.bells==3,"vitória libera três guizos uma vez");Next(8);break;
                case 8:
                    scene=CampaignScene.Instance;if(scene && scene.Sequencing)scene.SkipCurrent();
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IslandTravel.BaseScene || !CampaignStore.Data.finished)return;
                    Check(CampaignStore.HasEvent("ending"),"encerramento concluído e persistido");
                    Check(GemProgress.Has("ruby") && GemProgress.Has("sapphire") && GemProgress.Has("emerald"),"joias preservadas entre capítulos");
                    Finish(null);break;
            }
        }
        catch(Exception e){Finish(e.ToString());}
    }
    private void Finish(string error)
    {
        EditorApplication.update-=Tick;Directory.CreateDirectory("Temp/CampaignValidation");
        File.WriteAllText("Temp/CampaignValidation/focused-results.txt",string.Join("\n",checks.Select(c=>"PASS "+c))+"\n"+(error==null?"PASSED":"FAILED phase "+phase+"\n"+error));
        Debug.Log(error==null?"Campaign focused validation passed ("+checks.Count+")":"Campaign validation stopped: "+error);
    }
}
