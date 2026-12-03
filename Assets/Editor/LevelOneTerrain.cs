using System;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class LevelOneTerrain
    {
        public static MeshCollider GroundCollider;
        public static Vector3 Ground(float x,float z)
        {
            if(GroundCollider.Raycast(new Ray(new Vector3(x,120,z),Vector3.down),out var hit,240))return hit.point;
            throw new InvalidOperationException("Sem terreno em "+x+", "+z);
        }
        public static Vector3 High(float x,float z)
        {
            for(int ring=0;ring<5;ring++)for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;float px=x+Mathf.Cos(a)*ring*2,pz=z+Mathf.Sin(a)*ring*2;
                if(GroundCollider.Raycast(new Ray(new Vector3(px,120,pz),Vector3.down),out var hit,240) && hit.point.y>18 && hit.normal.y>.95f)return hit.point;
            }
            throw new InvalidOperationException("Sem chão alto seguro em "+x+", "+z);
        }
        public static RaisingPuzzleStairs Stairs(Transform parent,RailPuzzle[] puzzles)
        {
            var root=new GameObject("Escadas que emergem");root.transform.SetParent(parent,false);
            var authored=LevelOneAssets.Model("IslandStairs",root.transform);
            var high=Ground(-40,25);var low=Ground(-6,25);
            authored.transform.SetPositionAndRotation(new Vector3(-45,high.y-19.888445f,25),Quaternion.Euler(0,90,0));
            // The authored five tall treads remain the foundation; smaller treads cover the risers.
            const int steps=84;float run=34f/steps,rise=(high.y-low.y)/steps;
            var material=LevelOneAssets.Mat("Concreto",new Color(.56f,.59f,.59f));
            for(int i=0;i<steps;i++)
            {
                var step=GameObject.CreatePrimitive(PrimitiveType.Cube);step.name="Degrau caminhável "+(i+1);step.transform.SetParent(root.transform,true);
                float height=(i+1)*rise;
                step.transform.position=new Vector3(-6-(i+.5f)*run,low.y+height*.5f,25);
                step.transform.localScale=new Vector3(run+.015f,Mathf.Max(.1f,height),8);
                step.GetComponent<Renderer>().sharedMaterial=material;step.GetComponent<Collider>().enabled=false;
            }
            var stairs=root.AddComponent<RaisingPuzzleStairs>();stairs.stairs=root.transform;stairs.puzzles=puzzles;stairs.burialDepth=26;
            var text=new GameObject("Estado das escadas",typeof(TextMesh));text.transform.SetParent(parent,false);text.transform.position=low+new Vector3(2,3,2);
            stairs.status=text.GetComponent<TextMesh>();stairs.status.text="MECANISMOS: 0 / 2";stairs.status.fontSize=42;stairs.status.characterSize=.06f;stairs.status.anchor=TextAnchor.MiddleCenter;
            return stairs;
        }
        public static void Enemies(Transform parent)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab");
            Vector2[] locations={new Vector2(-54,-6),new Vector2(-48,2),new Vector2(-42,18),new Vector2(-49,-30),new Vector2(-26,-43),new Vector2(-4,-52)};
            for(int i=0;i<locations.Length;i++)
            {
                var p=High(locations[i].x,locations[i].y);var enemy=(GameObject)PrefabUtility.InstantiatePrefab(prefab);enemy.name="Guardião sombrio "+(i+1);enemy.transform.SetParent(parent,true);enemy.transform.position=p+Vector3.up*.02f;
                var brain=enemy.GetComponent<EnemyBrain>();brain.home=p;brain.arena=new Bounds(new Vector3(-27,20,-17),new Vector3(100,45,110));brain.respawnEnabled=false;
                brain.fighter.appearance.model=i%4;brain.fighter.appearance.needle=i%2==1;brain.fighter.appearance.Apply();
            }
        }
        public static NavMeshSurface Navigation(Transform parent,AdventurePlayerMotor player)
        {
            var root=new GameObject("Navegação da fase 1");root.transform.SetParent(parent,false);var surface=root.AddComponent<NavMeshSurface>();
            surface.agentTypeID=0;surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(-15,15,0);surface.size=new Vector3(225,95,185);
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.12f;surface.buildHeightMesh=true;
            bool active=player.gameObject.activeSelf;try{player.gameObject.SetActive(false);surface.BuildNavMesh();}finally{player.gameObject.SetActive(active);}
            const string path=LevelOneAssets.Root+"/IslandOneNavigation.asset";var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.navMeshData.name="IslandOneNavigation";
            if(old){EditorUtility.CopySerialized(surface.navMeshData,old);surface.navMeshData=old;EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(surface.navMeshData,path);
            surface.RemoveData();surface.AddData();return surface;
        }
        public static void Decorate(Transform parent)
        {
            var random=new System.Random(3318);
            for(int i=0;i<30;i++)
            {
                float x=(float)random.NextDouble()*100-50,z=(float)random.NextDouble()*100-45;
                if(Mathf.Abs(z-25)<12 || (Mathf.Abs(x)<20 && z<25 && z>-10) || Vector2.Distance(new Vector2(x,z),new Vector2(25,35))<14)continue;
                if(!GroundCollider.Raycast(new Ray(new Vector3(x,100,z),Vector3.down),out var hit,200) || hit.normal.y<.95f)continue;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Presentation/Rock"+(i%3)+".prefab");
                var rock=(GameObject)PrefabUtility.InstantiatePrefab(prefab);rock.transform.SetParent(parent,true);rock.transform.position=hit.point+Vector3.up*.01f;rock.transform.rotation=Quaternion.Euler(0,random.Next(360),0);rock.transform.localScale=Vector3.one*(.8f+(float)random.NextDouble());
            }
        }
    }
}
