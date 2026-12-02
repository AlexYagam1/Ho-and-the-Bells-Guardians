using System;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class BaseIslandRevision
    {
        [MenuItem("Ho & Grão/Atualizar árvore e vila da base")]
        public static void Apply()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            if(SceneManager.GetActiveScene().path!=IslandTravel.BaseScene)
                throw new InvalidOperationException("Abra BaseIsland antes de atualizar.");
            BaseIslandImport.Import("GreatTree");
            var environment=GameObject.Find("Base Island Environment").transform;
            VillagePlacement.Arrange(GameObject.Find("Elevated Village").transform);
            AlignTreePortal();
            var cats=Object.FindObjectsByType<CatNpcWander>().OrderBy(c=>c.name).ToArray();
            int agentType=cats[0].GetComponent<NavMeshAgent>().agentTypeID;
            IslandVillageSetup.Bake(environment,agentType);
            RepositionCats(cats,agentType);
            var scene=SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }

        public static void AlignTreePortal()
        {
            var tree=GameObject.Find("GreatTree");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(BaseIslandImport.Art+"/GreatTree.fbx");
            var grounded=tree.transform.position;
            grounded.y=BaseIslandSetup.Ground(grounded.x,grounded.z-4.3f).y-.02f;
            tree.transform.position=grounded;
            // The authored recess is on +Z; face that side toward the village approach at -Z.
            tree.transform.rotation=Quaternion.Euler(0,180,0)*source.transform.rotation;
            BaseIslandImport.MeshColliders(tree);Physics.SyncTransforms();
            var site=Object.FindAnyObjectByType<IslandPortalSite>();
            site.transform.SetPositionAndRotation(tree.transform.position+Vector3.back*5.8f,Quaternion.identity);
            SetFloorMarker(site.entrance,site.transform.TransformPoint(new Vector3(0,0,-2)));
            SetFloorMarker(site.inside,tree.transform.position+Vector3.back*4.3f);
            SetFloorMarker(site.arrival,site.transform.TransformPoint(new Vector3(0,0,-11)));
            site.arrival.rotation=Quaternion.Euler(0,180,0);
            site.selectionFocus.localPosition=new Vector3(-3.7f,1.65f,-.8f);
            site.selectionCamera.localPosition=new Vector3(-2.1f,2.7f,-7.5f);
            foreach(var relic in site.relics)relic.transform.position=site.selectionFocus.position;
            var surface=site.transform.Find("Portal Surface");
            FitPortalSurface(surface,tree,site.inside.position.y+.16f);
            var anchor=GameObject.Find("Tree Portal Anchor").transform;
            anchor.SetPositionAndRotation(site.transform.position,site.transform.rotation);
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();
            player.transform.SetPositionAndRotation(site.arrival.position,site.arrival.rotation);
            var data=new SerializedObject(Object.FindAnyObjectByType<VoidIsland>());
            var spawn=(Transform)data.FindProperty("spawn").objectReferenceValue;
            spawn.SetPositionAndRotation(site.arrival.position,site.arrival.rotation);
            Physics.SyncTransforms();
        }
        private static void FitPortalSurface(Transform surface,GameObject tree,float floor)
        {
            surface.localPosition=Vector3.zero;surface.localRotation=Quaternion.identity;surface.localScale=Vector3.one;
            var collider=tree.GetComponentInChildren<MeshCollider>();
            const int rows=9,columns=5;
            var vertices=new Vector3[rows*columns];var uv=new Vector2[vertices.Length];
            var triangles=new System.Collections.Generic.List<int>();
            for(int row=0;row<rows;row++)for(int column=0;column<columns;column++)
            {
                float y=floor+.06f+row*5.2f/(rows-1);
                float sampleY=Mathf.Max(tree.transform.position.y+.03f,y);
                var origin=new Vector3(tree.transform.position.x-1.2f+column*2.4f/(columns-1),sampleY,tree.transform.position.z-10);
                if(!collider.Raycast(new Ray(origin,Vector3.forward),out var hit,20))
                    throw new InvalidOperationException("Portal corner has no cavity back wall");
                // Follow both inner panels of the recess instead of putting a plane in front of the bark.
                var point=hit.point+hit.normal*.07f;point.y=y;
                int index=row*columns+column;
                vertices[index]=surface.InverseTransformPoint(point);uv[index]=new Vector2((float)column/(columns-1),(float)row/(rows-1));
                if(row<rows-1&&column<columns-1)
                    triangles.AddRange(new[]{index,index+columns,index+1,index+1,index+columns,index+columns+1});
            }
            var mesh=new Mesh{name="Portal Cavity Surface",vertices=vertices,
                triangles=triangles.ToArray(),uv=uv};
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            const string path=BaseIslandImport.Art+"/PortalCavitySurface.asset";
            var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset==null){AssetDatabase.CreateAsset(mesh,path);asset=mesh;}
            else{EditorUtility.CopySerialized(mesh,asset);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);}
            surface.GetComponent<MeshFilter>().sharedMesh=asset;
        }
        private static void SetFloorMarker(Transform marker,Vector3 position)
        {
            float floor=BaseIslandSetup.Ground(position.x,position.z).y;
            var tree=GameObject.Find("GreatTree").GetComponentInChildren<MeshCollider>();
            if(tree.Raycast(new Ray(position+Vector3.up*2,Vector3.down),out var hit,5)&&hit.normal.y>.7f)
                floor=Mathf.Max(floor,hit.point.y);
            marker.position=new Vector3(position.x,floor-.16f,position.z);
        }
        private static void RepositionCats(CatNpcWander[] cats,int agentType)
        {
            var root=GameObject.Find("Village Walk Points").transform;
            var filter=new NavMeshQueryFilter{agentTypeID=agentType,areaMask=NavMesh.AllAreas};
            var points=new Transform[12];
            for(int i=0;i<points.Length;i++)
            {
                float angle=i*Mathf.PI/6;
                var at=VillagePlacement.Square+new Vector3(Mathf.Cos(angle)*8,0,Mathf.Sin(angle)*8);
                at=BaseIslandSetup.Ground(at.x,at.z);
                if(!NavMesh.SamplePosition(at,out var hit,2,filter))throw new InvalidOperationException("No upper village NavMesh at "+at);
                points[i]=root.Find("Village Walk "+i);points[i].position=hit.position;
            }
            for(int i=0;i<cats.Length;i++)
            {
                cats[i].transform.position=points[i*points.Length/cats.Length].position;
                var animator=cats[i].GetComponentInChildren<Animator>();
                cats[i].Configure(animator,animator.transform,points,Array.Empty<CatStairRoute>(),i);
                EditorUtility.SetDirty(cats[i]);
            }
        }
        public static string ValidateLayout()
        {
            var village=GameObject.Find("Elevated Village").transform;
            var rows=new System.Collections.Generic.List<string>();
            for(int i=1;i<=6;i++)
            {
                var house=village.Find("House0"+i).gameObject;var bounds=VillagePlacement.HouseBounds(house);
                if(!VillagePlacement.Supported(bounds,out _,out _))throw new InvalidOperationException("Unsupported hilltop footprint: "+house.name);
                var foundation=village.Find("Stone Foundation "+i).GetComponent<Renderer>().bounds;
                if(!VillagePlacement.ClearOfRamp(foundation))throw new InvalidOperationException("Foundation blocks ramp: "+i);
                rows.Add(house.name+" "+house.transform.position+" hilltop / ramp clear");
            }
            return string.Join("\n",rows);
        }
    }
}
