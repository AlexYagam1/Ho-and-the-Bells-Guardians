using System.Collections;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.Combat;
using UnityEngine;
using UnityEngine.AI;
namespace HoAndTheBells.World
{
    public sealed class TutorialMentor : MonoBehaviour
    {
        public static TutorialMentor Instance {get;private set;}
        public Transform[] stations,playerStarts;
        public TutorialDummy dummy;
        public RailPuzzle rail;
        public YarnAnchor anchor;
        public TextMesh speech;
        public SlingshotSite trainingSlingshot;
        public Transform slingStart,slingStation;
        private bool NeedsSling=>Step==9 && !CampaignStore.HasEvent("tutorial-slingshot");
        private string lastPraise="";
        private PlayerSlingshotController sling;
        public float practiceRadius=7;
        public int Step=>CampaignStore.Active?CampaignStore.Data.tutorial:10;
        public int ExplainedStep {get;private set;}=-1;
        private static readonly string[] Actions={"move","run","jump","double","climb","switch","hit","pull","anchor","book"};
        private static readonly string[][] Lessons={
            new[]{"Sou Mestre Linho. Antes de caçar lendas, vamos conhecer nossas patas!","Olhe ao redor com o mouse e caminhe aqui comigo usando W, A, S e D."},
            new[]{"Muito bem. Agora vamos ganhar velocidade neste trecho aberto.","Segure Shift enquanto anda. Corra alguns passos perto de mim."},
            new[]{"Não tenha pressa de pousar: primeiro aprenda a sair do chão.","Pressione Espaço para saltar neste círculo de prática."},
            new[]{"Uma segunda impulsão pode salvar um gato de uma queda.","Salte e pressione Espaço de novo ainda no ar: é o pulo duplo com dash."},
            new[]{"Não é só aqui: suas garras conseguem escalar paredes pelo caminho.","Salte perto da superfície e mantenha W para agarrar e subir. Ctrl solta. Vamos praticar nesta parede de alvenaria."},
            new[]{"Dois irmãos enxergam caminhos diferentes. Vamos praticar a troca.","Use a tecla do outro irmão, indicada no retrato: 1 ou 2. Espere o fade terminar."},
            new[]{"Uma agulha alcança mais longe; a bolsa bate mais forte.","Mire no boneco e clique com o botão esquerdo. Um clique, um golpe."},
            new[]{"Agora assuma Ho, o gato utilitário. Esta lição pede delicadeza com a lã.","Fique do lado para onde o trilho avança, mire no prendedor e segure o botão direito. Solte com alcance suficiente para mover a peça."},
            new[]{"Alguns fios trazem coisas. Outros levam você até elas.","Com Ho, entre no círculo amarelo, mire no brilho e carregue o botão direito. Solte para subir e entrar no patamar."},
            new[]{"Suas patas estão prontas! Vamos subir pela passagem até a vila. Eu espero se você ficar para trás.","Procure o livro na bancada, mire nele e pressione E. Ali você salva a jornada. O Quadro ao lado organiza a equipe. Depois converse com Seu Bento para receber o rubi."}
        };
        private static readonly string[] Praise={"É isso! Suas patas já sabem o caminho.","Boa corrida! Não esqueça de respirar.","Um salto firme!","Excelente segunda impulsão!","Muito bem! Agora você reconhece uma parede de verdade.","Perfeito! Ho e Grão trabalham juntos.","Belo golpe!","Viu? Foi a lã que moveu o prendedor.","Pouso seguro! Vamos conhecer o livro da vila.","Treino concluído! Seu Bento está esperando vocês com o rubi."};
        public CatPersonality.Instruction Instruction=>new CatPersonality.Instruction{id="mentor-step-"+Step,initiallyAvailable=true,lines=LessonLines()};
        private string[] LessonLines()
        {
            var lines=NeedsSling?new[]{"Agora é a vez de Grão. A agulha pode tensionar a corda deste estilingue.","Mire no centro da corda de perto e clique com o botão direito. Escolha o patamar com o mouse e clique esquerdo para lançar. Antes de lançar, Esc ou botão direito cancela. Eu espero seu pouso!"}:Step<10?Lessons[Step]:new[]{"Bom trabalho, meus jovens. Procurem Seu Bento para receber o rubi. E voltem sempre que precisarem de companhia."};
            return string.IsNullOrEmpty(lastPraise)?lines:new[]{lastPraise}.Concat(lines).ToArray();
        }
        private PartyController party;
        private AdventurePlayerInput input;
        private AdventurePlayerMotor motor;
        private CatDialogueController dialogue;
        private CatDialogueActor actor;
        private NavMeshAgent agent;
        private Animator animator;
        private YarnAnchorFlight flight;
        private int current=-1;
        private float walked,sprinted,looked,pulled,nextPath,speechUntil;
        private Vector3 previous;
        private bool jumped;
        private IEnumerator Start()
        {
            Instance=this;actor=GetComponent<CatDialogueActor>();agent=GetComponent<NavMeshAgent>();animator=GetComponentInChildren<Animator>();
            while(!PartyController.Instance || !CampaignScene.Instance || !CampaignScene.Instance.Ready || CampaignScene.Instance.Sequencing)yield return null;
            party=PartyController.Instance;input=party.GetComponent<AdventurePlayerInput>();motor=party.GetComponent<AdventurePlayerMotor>();flight=party.GetComponent<YarnAnchorFlight>();
            dialogue=FindAnyObjectByType<CatDialogueController>();dialogue.DialogueCompleted+=Explained;party.SwitchCompleted+=Switched;motor.MovementSound+=Movement;party.GetComponent<CatFighter>().HitLanded+=Hit;flight.Landed+=Landed;
            rail.Pulled+=RailMoved;sling=party.GetComponent<PlayerSlingshotController>();if(sling)sling.Landed+=SlingLanded;
            EnterStep(true);
            if(Step<10 && playerStarts.Length>Step)
            {
                while(input.PortalActive)yield return null;
                var start=NeedsSling && slingStart?slingStart:playerStarts[Step];var capsule=party.GetComponent<CharacterController>();
                if(SlingshotTrajectory.SafeLanding(start.position,capsule,out var root)){motor.ResetToPose(root,start.rotation);party.GetComponent<PlayerSafeGround>().ResetHistory();}
            }
            previous=party.transform.position;
        }
        private void EnterStep(bool restore)
        {
            current=Step;ExplainedStep=-1;walked=sprinted=looked=pulled=0;jumped=false;
            if(rail && current==7)rail.ResetForPractice();
            if(restore && stations.Length>Mathf.Min(current,9))
            {
                if(NavMesh.SamplePosition((NeedsSling && slingStation?slingStation:stations[Mathf.Min(current,9)]).position,out var point,3,new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=NavMesh.AllAreas}))agent.Warp(point.position);
                var wander=GetComponent<CatNpcWander>();if(wander)wander.enabled=true;
            }
            if(party && current<10 && playerStarts.Length>current)
            {
                var island=party.GetComponent<PlayerSafeGround>().Island;if(island && island.Spawn)island.Spawn.SetPositionAndRotation((NeedsSling && slingStart?slingStart:playerStarts[current]).position-Vector3.up*.16f,(NeedsSling && slingStart?slingStart:playerStarts[current]).rotation);
            }
            nextPath=0;
        }
        public bool InPracticeArea=>party && Step<10 && stations.Length>Step && Vector3.Distance(party.transform.position,playerStarts[Step].position)<=practiceRadius;
        private void Explained(string catId,string blockId,bool skipped)
        {
            if(actor && catId==actor.Personality.CatId && blockId=="mentor-step-"+Step){ExplainedStep=Step;previous=party.transform.position;walked=sprinted=looked=pulled=0;jumped=false;}
        }
        private void Update()
        {
            if(!party || !CampaignStore.Active || !agent || !agent.enabled || !agent.isOnNavMesh || Time.timeScale<=0)return;
            if(current!=Step)EnterStep(false);
            if(speech){speech.gameObject.SetActive(Time.time<speechUntil);if(Camera.main)speech.transform.rotation=Camera.main.transform.rotation;}
            if(CampaignScene.Instance?.Sequencing==true || input.RecoveryActive){agent.isStopped=true;return;}
            var target=NeedsSling && slingStation?slingStation:stations[Mathf.Min(Step,stations.Length-1)];bool far=Vector3.Distance(party.transform.position,transform.position)>14;
            if(!actor.IsTalking)
            {
                agent.isStopped=far || Step>=10;
                if(!agent.isStopped && Time.time>=nextPath){nextPath=Time.time+.5f;agent.SetDestination(target.position);}
                if(animator)animator.SetFloat("Speed",agent.velocity.magnitude,.1f,Time.deltaTime);
            }
            bool arrived=Vector3.Distance(transform.position,target.position)<1.5f;
            if(Step<10 && ExplainedStep!=Step && !dialogue.HasConversation && !party.Busy && motor.IsGrounded && Vector3.Distance(party.transform.position,transform.position)<4 && (arrived || Step==9 || !string.IsNullOrEmpty(lastPraise)))dialogue.Begin(actor);
            float distance=Vector3.Distance(previous,party.transform.position);previous=party.transform.position;
            if(Step==7 && rail && rail.Complete)rail.ResetForPractice();
            if(InPracticeArea && ExplainedStep==Step && input.HasControl)
            {
                if(distance<1){walked+=distance;if(input.Sprint)sprinted+=distance;}looked+=input.Look.magnitude;
                if(Step==0 && walked>=2 && looked>=40)Record("move");
                if(Step==1 && sprinted>=3)Record("run");
                if(Step==4 && motor.State==AdventurePlayerMotor.MovementState.Climbing)Record("climb");
            }
        }
        private void RailMoved(RailPuzzle target,float distance)
        {
            if(target!=rail || Step!=7 || ExplainedStep!=7 || !InPracticeArea || party.ActiveCharacter.needle)return;
            pulled+=distance;if(pulled>=.25f)Record("pull");
        }
        private void Movement(HoAndTheBells.Audio.MovementCue cue)
        {
            if(!InPracticeArea || ExplainedStep!=Step)return;
            if(cue==HoAndTheBells.Audio.MovementCue.Jump){jumped=true;if(Step==2)Record("jump");}
            if(cue==HoAndTheBells.Audio.MovementCue.DoubleJump && jumped && Step==3)Record("double");
        }
        private void Switched(string before,string after)
        {
            if((before=="ho" && after=="grao") || (before=="grao" && after=="ho"))Record("switch");
        }
        private void Hit(CombatTarget target){if(target==dummy)Record("hit");}
        private void Landed(YarnAnchor target){if(target==anchor)Record("anchor");}
        public bool Record(string action)
        {
            int step=Step;if(step>=10 || Actions[step]!=action || ExplainedStep!=step || !InPracticeArea)return false;
            if(action=="book" && NeedsSling)return false;
            if(action=="anchor" && (flight.Active || Vector3.Distance(party.transform.position,anchor.landing.position)>1.5f))return false;
            lastPraise=Praise[step];CampaignStore.Data.tutorial++;CampaignStore.Save(false);
            if(speech){speech.text=Praise[step];speechUntil=Time.time+6;speech.gameObject.SetActive(true);}CampaignScene.Instance?.Vocalize();EnterStep(false);return true;
        }
        private void SlingLanded(SlingshotSite site)
        {
            if(site!=trainingSlingshot || !NeedsSling || ExplainedStep!=9)return;
            CampaignStore.Mark("tutorial-slingshot");CampaignStore.Save(false);lastPraise="Que belo voo, Grão! Agora vamos ao livro da vila.";EnterStep(false);
        }
        private void OnDestroy()
        {
            if(Instance==this)Instance=null;if(dialogue)dialogue.DialogueCompleted-=Explained;
            if(rail)rail.Pulled-=RailMoved;if(sling)sling.Landed-=SlingLanded;
            if(party){party.SwitchCompleted-=Switched;if(motor)motor.MovementSound-=Movement;party.GetComponent<CatFighter>().HitLanded-=Hit;}if(flight)flight.Landed-=Landed;
        }
    }
}
