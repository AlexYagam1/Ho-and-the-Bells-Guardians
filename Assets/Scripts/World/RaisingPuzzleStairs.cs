using System.Collections;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using Unity.AI.Navigation;
using UnityEngine;
namespace HoAndTheBells.World
{
    public sealed class RaisingPuzzleStairs : MonoBehaviour
    {
        public RailPuzzle[] puzzles;
        public Transform stairs;
        public NavMeshSurface navigation;
        public float seconds=2,burialDepth=23;
        public TextMesh status;
        public bool Raised {get;private set;}
        private Vector3 finalPosition;
        private Collider[] colliders;
        private bool raising;
        private UnityEngine.AI.NavMeshData runtimeNavigation;
        private void Awake()
        {
            finalPosition=stairs.position;stairs.position-=Vector3.up*burialDepth;colliders=stairs.GetComponentsInChildren<Collider>();
            foreach(var c in colliders)c.enabled=false;
            foreach(var p in puzzles)p.Solved+=Solved;
            if(navigation && navigation.navMeshData)
            {
                runtimeNavigation=Instantiate(navigation.navMeshData);navigation.RemoveData();navigation.navMeshData=runtimeNavigation;navigation.AddData();
            }
            Refresh();
        }
        private void Refresh()
        {
            int count=0;foreach(var p in puzzles)if(p.Complete)count++;
            if(status){status.text="MECANISMOS: "+count+" / "+puzzles.Length+(Raised?"\nESCADAS LIBERADAS":"");status.color=count==puzzles.Length?Color.green:Color.white;}
        }
        private void Solved(RailPuzzle puzzle)
        {Refresh();foreach(var p in puzzles)if(!p.Complete)return;if(!raising){raising=true;StartCoroutine(Raise());}}
        private IEnumerator Raise()
        {
            var start=stairs.position;
            for(float t=0;t<seconds;t+=Time.deltaTime){stairs.position=Vector3.Lerp(start,finalPosition,Mathf.SmoothStep(0,1,t/seconds));yield return null;}
            stairs.position=finalPosition;foreach(var c in colliders)c.enabled=true;Physics.SyncTransforms();
            var party=PartyController.Instance;
            if(party)
            {
                var capsule=party.GetComponent<CharacterController>();
                foreach(var c in colliders)if(c.bounds.Intersects(capsule.bounds) && c.Raycast(new Ray(party.transform.position+Vector3.up*50,Vector3.down),out var hit,100))
                {
                    if(hit.point.y>party.transform.position.y+capsule.center.y-capsule.height/2)
                        party.GetComponent<AdventurePlayerMotor>().ResetToPose(hit.point-Vector3.up*(capsule.center.y-capsule.height/2)+Vector3.up*.04f,party.transform.rotation);
                }
            }
            Raised=true;Refresh();if(navigation && runtimeNavigation)yield return navigation.UpdateNavMesh(runtimeNavigation);
            if(party)foreach(var follower in party.Followers.Values)
            {
                if(!follower)continue;
                foreach(var c in colliders)if(c.Raycast(new Ray(follower.transform.position+Vector3.up*50,Vector3.down),out var hit,100) && hit.point.y>follower.transform.position.y+.1f)
                {follower.RestoreMotion(new MotionSnapshot {position=hit.point+Vector3.up*.02f,rotation=follower.transform.rotation,verticalSpeed=-2,airJumpAvailable=true});break;}
            }
        }
        private void OnDestroy(){foreach(var p in puzzles)if(p)p.Solved-=Solved;if(runtimeNavigation)Destroy(runtimeNavigation);}
    }
}
