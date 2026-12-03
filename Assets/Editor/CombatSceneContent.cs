using System;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class CombatSceneContent
    {
        public static Transform Root;
        private static readonly System.Collections.Generic.List<Collider> floors=new System.Collections.Generic.List<Collider>();
        private static Material stone,trim;
        public static void Build(bool test,PartyCharacter[] roster,GameObject enemy,GameObject barrel)
        {
            var previous=GameObject.Find("Combat and Recruitment");if(previous)Object.DestroyImmediate(previous);
            Root=new GameObject("Combat and Recruitment").transform;floors.Clear();
            stone=CombatArtwork.Material("CombatStone",new Color(.35f,.42f,.39f));trim=CombatArtwork.Material("RecruitmentTrim",new Color(.28f,.53f,.49f));
            if(test)Wing(enemy);
            Recruit(test,roster);Barrels(test,barrel);Navigation(test);
            var island=Object.FindAnyObjectByType<VoidIsland>();var fields=new SerializedObject(island);var surfaces=fields.FindProperty("surfaces");
            int old=surfaces.arraySize;surfaces.arraySize+=floors.Count;
            for(int i=0;i<floors.Count;i++)surfaces.GetArrayElementAtIndex(old+i).objectReferenceValue=floors[i];fields.ApplyModifiedPropertiesWithoutUndo();
        }
        private static GameObject Box(string name,Vector3 position,Vector3 size,Material material,bool floor=false)
        {
            var box=ShowcaseSetup.Box(name,Root,position,size,material);if(floor)floors.Add(box.GetComponent<Collider>());return box;
        }
        private static void Sign(string title,Vector3 position,int font=42)
        {
            var label=new GameObject(title,typeof(TextMesh));label.transform.SetParent(Root,false);label.transform.position=position;
            var text=label.GetComponent<TextMesh>();text.text=title;text.fontSize=font;text.characterSize=.08f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.98f,.92f,.72f);
        }
        private static void Wing(GameObject enemy)
        {
            Box("Praça segura de recrutamento",new Vector3(-34,-.25f,-7),new Vector3(32,.5f,18),trim,true);
            Box("Passarela de recrutamento",new Vector3(-15,-.25f,-3),new Vector3(8,.5f,4),stone,true);
            Box("Passarela para arena",new Vector3(-36,-.25f,6),new Vector3(6,.5f,14),stone,true);
            Box("Arena de combate — piso",new Vector3(-36,-.25f,25),new Vector3(32,.5f,28),stone,true);
            foreach(float x in new[]{-52f,-20f})Box("Arena — mureta lateral",new Vector3(x,.45f,25),new Vector3(.25f,.9f,28),trim);
            Box("Arena — mureta norte",new Vector3(-36,.45f,39),new Vector3(32,.9f,.25f),trim);
            var west=GameObject.Find("West Wall");if(!west)west=GameObject.Find("West Wall — norte");
            if(west)
            {
                var parent=west.transform.parent;var material=west.GetComponent<Renderer>().sharedMaterial;Object.DestroyImmediate(west);
                var south=GameObject.Find("West Wall — sul");if(south)Object.DestroyImmediate(south);
                ShowcaseSetup.Box("West Wall — norte",parent,new Vector3(-12,1.5f,5.5f),new Vector3(.5f,3,13),material);
                ShowcaseSetup.Box("West Wall — sul",parent,new Vector3(-12,1.5f,-8.5f),new Vector3(.5f,3,7),material);
            }
            Sign("TREINO DE COMBATE",new Vector3(-36,3.2f,38));
            Sign("ÁREA SEGURA · RECRUTAMENTO",new Vector3(-34,2.7f,-1),32);
            Vector3[] homes={new Vector3(-43,.03f,28),new Vector3(-36,.03f,33),new Vector3(-28,.03f,25)};
            for(int i=0;i<homes.Length;i++)
            {
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(enemy);actor.transform.SetParent(Root,false);actor.transform.position=homes[i];actor.name="Gato sombrio "+(i+1);
                var brain=actor.GetComponent<EnemyBrain>();brain.home=homes[i];brain.arena=new Bounds(new Vector3(-36,3,25),new Vector3(32,10,28));
                var appearance=actor.GetComponentInChildren<CatAppearance>();appearance.model=i;appearance.Apply();
            }
        }
        private static void Recruit(bool test,PartyCharacter[] roster)
        {
            var center=test?new Vector3(-34,0,-7):VillagePlacement.Square;
            var root=new GameObject("Área segura de recrutamento");root.transform.SetParent(Root,false);root.transform.position=center;
            var zone=root.AddComponent<SafeRecruitmentZone>();zone.size=test?new Vector3(32,8,18):new Vector3(20,8,14);
            var console=ShowcaseSetup.Box("Console de recrutamento",root.transform,new Vector3(0,.65f,-5.5f),new Vector3(2,1.3f,.65f),trim);
            zone.console=console.transform;console.AddComponent<AimInteractionSurface>().target=zone;
            var camera=new GameObject("Recruitment Cinemachine").AddComponent<CinemachineCamera>();camera.transform.SetParent(root.transform,false);
            camera.transform.localPosition=new Vector3(0,2.5f,-7);camera.transform.LookAt(center+new Vector3(0,-.4f,2));camera.Lens.FieldOfView=50;camera.Lens.NearClipPlane=.05f;camera.Lens.FarClipPlane=300;camera.Priority=-100;camera.enabled=false;zone.camera=camera;
            zone.previewRoots=new Transform[roster.Length];
            for(int i=0;i<roster.Length;i++)
            {
                var preview=new GameObject("Recruta — "+roster[i].displayName);preview.transform.SetParent(root.transform,false);
                float x=(i-(roster.Length-1)*.5f)*1.7f;preview.transform.localPosition=new Vector3(x,.03f,2);preview.transform.localRotation=Quaternion.Euler(0,180,0);
                if(!test){var position=preview.transform.position;preview.transform.position=BaseIslandSetup.Ground(position.x,position.z)+Vector3.up*.03f;}
                var visual=new GameObject("Visual");visual.transform.SetParent(preview.transform,false);visual.transform.localScale=Vector3.one*.25f;PresentationSetup.ReplaceVisual(visual,roster[i].model,null);
                var appearance=visual.GetComponent<CatAppearance>();appearance.palette=roster[i].palette;appearance.needle=roster[i].needle;appearance.Apply();zone.previewRoots[i]=preview.transform;preview.SetActive(false);
            }
        }
        private static void Barrels(bool test,GameObject prefab)
        {
            Vector3[] tests={new Vector3(-47,0,17),new Vector3(-26,0,35),new Vector3(-48,0,34),new Vector3(-24,0,16),new Vector3(-45,0,-12),new Vector3(-23,0,-12)};
            int count=test?6:18,placed=0;var random=new System.Random(3872);
            var ground=test?null:GameObject.Find("IslandGround").GetComponentInChildren<MeshCollider>();
            for(int attempt=0;attempt<1500 && placed<count;attempt++)
            {
                Vector3 point=test?tests[placed]:new Vector3((float)random.NextDouble()*105-52.5f,0,(float)random.NextDouble()*134-95);
                if(!test)
                {
                    if(Mathf.Abs(point.x)<8 && point.z< -20)continue;
                    if(!ground.Raycast(new Ray(point+Vector3.up*120,Vector3.down),out var hit,240) || hit.normal.y<.95f)continue;
                    point=hit.point;
                    if(Root.GetComponentsInChildren<SafeRecruitmentZone>().Any(z=>z.Contains(point)))continue;
                    if(Physics.OverlapBox(point+Vector3.up*.5f,new Vector3(.6f,.45f,.6f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(ground.transform) && !(c is CharacterController)))continue;
                }
                var barrel=(GameObject)PrefabUtility.InstantiatePrefab(prefab);barrel.transform.SetParent(Root,false);barrel.transform.position=point+Vector3.up*.01f;
                barrel.transform.rotation=Quaternion.Euler(0,random.Next(360),0);barrel.GetComponent<BreakableBarrel>().persistentId=(test?"test-barrel-":"base-barrel-")+placed.ToString("00");placed++;Physics.SyncTransforms();
            }
            if(placed!=count)throw new InvalidOperationException("Não foi possível posicionar os barris: "+placed+"/"+count);
        }
        private static void Navigation(bool test)
        {
            var obj=new GameObject("Party Navigation");obj.transform.SetParent(Root,false);var surface=obj.AddComponent<NavMeshSurface>();
            surface.agentTypeID=0;surface.collectObjects=CollectObjects.Volume;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.center=test?new Vector3(-4,3,36):new Vector3(0,15,-15);surface.size=test?new Vector3(112,18,108):new Vector3(175,85,245);
            surface.overrideVoxelSize=true;surface.voxelSize=.1f;surface.buildHeightMesh=true;
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();bool enabled=player && player.gameObject.activeSelf;
            try{if(player)player.gameObject.SetActive(false);surface.BuildNavMesh();}
            finally{if(player)player.gameObject.SetActive(enabled);}
            string path=CombatArtwork.Root+"/"+(test?"Test":"Base")+"PartyNavigation.asset";surface.navMeshData.name=(test?"Test":"Base")+"PartyNavigation";var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(existing){EditorUtility.CopySerialized(surface.navMeshData,existing);surface.navMeshData=existing;EditorUtility.SetDirty(existing);}
            else AssetDatabase.CreateAsset(surface.navMeshData,path);
            surface.RemoveData();surface.AddData();
        }
    }
}
