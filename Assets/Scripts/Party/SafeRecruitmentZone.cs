using System.Collections.Generic;
using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
namespace HoAndTheBells.Party
{
    [DefaultExecutionOrder(600)]
    public sealed class SafeRecruitmentZone : MonoBehaviour
    {
        public static readonly HashSet<SafeRecruitmentZone> All=new HashSet<SafeRecruitmentZone>();
        public static SafeRecruitmentZone Active {get;private set;}
        public bool bookOnly;
        public Transform boardSurface;
        public SafeBoundary boundary;
        public Vector3 size=new Vector3(20,8,12);
        public Transform console;
        public CinemachineCamera camera;
        public Transform[] previewRoots;
        private RecruitmentMenu menu;
        private Canvas promptCanvas;
        private UnityEngine.UI.Text prompt;
        private bool inside;
        private readonly Dictionary<Behaviour,bool> pausedNpcs=new Dictionary<Behaviour,bool>();
        private readonly Dictionary<UnityEngine.AI.NavMeshAgent,bool> pausedAgents=new Dictionary<UnityEngine.AI.NavMeshAgent,bool>();
        private readonly Dictionary<Renderer,bool> hidden=new Dictionary<Renderer,bool>();
        public bool IsOpen=>menu && menu.IsOpen;
        public bool Contains(Vector3 point)
        {return new Bounds(Vector3.zero,size).Contains(transform.InverseTransformPoint(point));}
        private void Awake()
        {
            menu=gameObject.AddComponent<RecruitmentMenu>();menu.zone=this;menu.boardSurface=boardSurface;
            if(camera){camera.enabled=false;camera.Priority=-100;}
            if(previewRoots!=null)foreach(var root in previewRoots)if(root)root.gameObject.SetActive(false);
            promptCanvas=GameUi.Canvas("Área segura",60);
            prompt=GameUi.Label("",promptCanvas.transform,new Vector2(.22f,.09f),new Vector2(.78f,.16f),25);prompt.alignment=TextAnchor.MiddleCenter;
        }
        private void OnEnable()=>All.Add(this);
        private void OnDisable(){All.Remove(this);if(IsOpen)Close();}
        private void Update()
        {
            var party=PartyController.Instance;if(!party)return;
            bool current=Contains(party.transform.position);
            if(current && !inside){party.HealAtSafeArea();if(boundary)boundary.Pulse();var scene=HoAndTheBells.World.CampaignScene.Instance;if(scene && !scene.Sequencing)scene.Vocalize();}inside=current;
            if(IsOpen)
            {
                if(!boardSurface)FrameRoster();
                HidePartyVisuals();
                prompt.text="";
                if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)Close();
                return;
            }
            var input=party.GetComponent<AdventurePlayerInput>();
            bool can=!bookOnly && current && input.HasControl && !party.Busy && AimQuery.IsAimedAt(this,3.5f,party.transform);
            prompt.text=can?"E — organizar cartazes da equipe":"";
            if(can && Keyboard.current?.eKey.wasPressedThisFrame==true)Open();
        }
        public void OpenFromBook(){if(HoAndTheBells.World.CampaignStore.Active && (!HoAndTheBells.World.CampaignBook.Active || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=HoAndTheBells.World.IslandTravel.BaseScene))return;OpenInternal();}
        public void Open(){if(bookOnly)return;OpenInternal();}
        private void OpenInternal()
        {
            var party=PartyController.Instance;
            if(IsOpen || !party || !Contains(party.transform.position) || party.Busy)return;
            Active=this;party.HealAtSafeArea();party.GetComponent<PlayerCombatController>()?.Cancel();
            foreach(var follower in party.Followers.Values)if(follower)follower.GetComponent<CatFighter>()?.Cancel();
            party.GetComponent<AdventurePlayerInput>().SetRecruitmentActive(true);
            if(!boardSurface && previewRoots!=null)foreach(var root in previewRoots)if(root)root.gameObject.SetActive(true);
            if(!boardSurface)FrameRoster();if(camera){camera.Priority=150;camera.enabled=true;}menu.Open();
            HidePartyVisuals();
        }
        private void HidePartyVisuals()
        {
            var party=PartyController.Instance;if(!party)return;
            void Hide(Renderer renderer){if(!hidden.ContainsKey(renderer))hidden[renderer]=renderer.forceRenderingOff;renderer.forceRenderingOff=true;}
            foreach(var renderer in party.appearance.GetComponentsInChildren<Renderer>(true))Hide(renderer);
            foreach(var follower in party.Followers.Values)if(follower)foreach(var renderer in follower.GetComponentsInChildren<Renderer>(true))Hide(renderer);
        }
        private void LateUpdate()
        {
            if(!IsOpen)return;HidePartyVisuals();if(!boardSurface)return;
            foreach(var npc in FindObjectsByType<HoAndTheBells.NPC.CatNpcWander>())if(Vector3.Distance(npc.transform.position,boardSurface.position)<12)
            {
                if(!pausedNpcs.ContainsKey(npc))pausedNpcs[npc]=npc.enabled;npc.enabled=false;
                var agent=npc.GetComponent<UnityEngine.AI.NavMeshAgent>();if(agent && agent.enabled && agent.isOnNavMesh){if(!pausedAgents.ContainsKey(agent))pausedAgents[agent]=agent.isStopped;agent.isStopped=true;}
                foreach(var r in npc.GetComponentsInChildren<Renderer>(true)){if(!hidden.ContainsKey(r))hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
            }
        }
        private void FrameRoster()
        {
            if(!camera)return;
            float aspect=Screen.height>0?(float)Screen.width/Screen.height:16f/9;
            // Include the two protagonists when framing the original eight-character roster.
            float rosterWidth=Mathf.Max(1,(previewRoots?.Length??8)/8f);
            camera.Lens.FieldOfView=Mathf.Clamp(2*Mathf.Atan(Mathf.Tan(25*Mathf.Deg2Rad)*rosterWidth*(16f/9)/aspect)*Mathf.Rad2Deg,20,85);
        }
        public void Close()
        {
            foreach(var entry in hidden)if(entry.Key)entry.Key.forceRenderingOff=entry.Value;hidden.Clear();
            foreach(var npc in pausedNpcs)if(npc.Key)npc.Key.enabled=npc.Value;pausedNpcs.Clear();foreach(var agent in pausedAgents)if(agent.Key && agent.Key.enabled && agent.Key.isOnNavMesh)agent.Key.isStopped=agent.Value;pausedAgents.Clear();
            menu?.Close();if(camera){camera.enabled=false;camera.Priority=-100;}
            if(previewRoots!=null)foreach(var root in previewRoots)if(root)root.gameObject.SetActive(false);
            if(PartyController.Instance)PartyController.Instance.GetComponent<AdventurePlayerInput>().SetRecruitmentActive(false);
            if(Active==this)Active=null;
        }
        private void OnDestroy(){if(promptCanvas)Destroy(promptCanvas.gameObject);All.Remove(this);}
        private void OnDrawGizmosSelected(){Gizmos.color=new Color(.2f,1,.5f,.3f);Gizmos.matrix=transform.localToWorldMatrix;Gizmos.DrawWireCube(Vector3.zero,size);}
    }
}
