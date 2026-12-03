using System;
using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.UI;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class CampaignLevels
    {
        private static Material stone=>CampaignAssets.Material("RuinsStone",new Color(.32f,.4f,.39f));
        private static Material gold=>CampaignAssets.Material("GoldenThread",new Color(1,.65f,.08f),true);
        private static Transform Start(string destination)
        {
            EditorSceneManager.OpenScene(IslandTravel.LevelOneScene);EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),destination,true);EditorSceneManager.OpenScene(destination);
            string[] keep={"Main Camera","Directional Light","Global Volume","Adventure Player","Pause Menu Canvas","Gameplay EventSystem","Cat Dialogue","Void and Life System","Settings Canvas","Speed Lines Canvas","Island Soundscape"};
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())if(!keep.Contains(root.name) && !root.GetComponent<SafeRecruitmentZone>())Object.DestroyImmediate(root);
            foreach(var nav in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>())Object.DestroyImmediate(nav);
            var environment=new GameObject("Campanha · Cenário").transform;CampaignSetup.ConfigureParty();
            var safe=Object.FindAnyObjectByType<SafeRecruitmentZone>();safe.transform.position=new Vector3(-10,0,-15);safe.size=new Vector3(16,8,12);safe.bookOnly=true;
            return environment;
        }
        private static GameObject Island(Transform parent,Vector3 center,float scale)
        {
            var model=LevelOneAssets.Model("BonusIsland",parent);model.transform.position=center;model.transform.localScale=new Vector3(scale,1,scale);LevelOneAssets.MeshColliders(model);return model;
        }
        private static Vector3 Ground(float x,float z)
        {
            var hits=Physics.RaycastAll(new Vector3(x,100,z),Vector3.down,200,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.GetComponentInParent<CombatTarget>() && h.normal.y>.9f).OrderBy(h=>h.distance).ToArray();
            if(hits.Length==0)throw new Exception("Sem chão: "+x+","+z);return hits[0].point;
        }
        [MenuItem("Ho & Grão/Campanha/2 - Ruínas dos fios")]
        public static void Ruins()
        {
            var root=Start(IslandTravel.LevelTwoScene);Island(root,Vector3.zero,3);Island(root,new Vector3(0,7,46),1.5f);Island(root,new Vector3(0,13,69),1);
            Physics.SyncTransforms();var puzzles=new[]{LevelOneActors.Puzzle(root,Ground(-7,0)+Vector3.up*.09f,"Contrapeso do fio A"),LevelOneActors.Puzzle(root,Ground(5,0)+Vector3.up*.09f,"Contrapeso do fio B")};
            var bridge=new GameObject("Ponte dos contrapesos").transform;bridge.SetParent(root,true);
            for(int i=0;i<28;i++)
            {
                float t=(i+.5f)/28;var go=CampaignAssets.Primitive("Degrau da ponte "+i,PrimitiveType.Cube,bridge,new Vector3(0,(i+1)*7f/28*.5f,17+t*13),new Vector3(5,(i+1)*7f/28,13f/28+.03f),stone);go.GetComponent<Collider>().enabled=false;
            }
            var landing=CampaignAssets.Primitive("Patamar da ponte",PrimitiveType.Cube,bridge,new Vector3(0,6.8f,33),new Vector3(5,.4f,6),stone);landing.GetComponent<Collider>().enabled=false;
            var raising=bridge.gameObject.AddComponent<RaisingPuzzleStairs>();raising.stairs=bridge;raising.puzzles=puzzles;raising.burialDepth=12;raising.status=CampaignAssets.Label("CONTRAPESOS: 0 / 2",root,new Vector3(0,3,18));
            var wall=CampaignAssets.Primitive("Parede da primeira âncora",PrimitiveType.Cube,root,new Vector3(-10,3,31),new Vector3(7,6,2),stone);wall.AddComponent<ClimbableSurface>();
            CampaignSetup.Anchor(root,new Vector3(-10,5.5f,29.8f),Ground(-7,37)+Vector3.up*.03f);
            var highWall=CampaignAssets.Primitive("Parede da segunda âncora",PrimitiveType.Cube,root,new Vector3(0,10,59),new Vector3(6,6,2),stone);highWall.AddComponent<ClimbableSurface>();
            CampaignSetup.Anchor(root,new Vector3(0,12,57.8f),Ground(0,63)+Vector3.up*.03f);
            // A needle route supplements the two bag launch anchors.
            var capsule=Object.FindAnyObjectByType<AdventurePlayerMotor>().GetComponent<CharacterController>();LevelOneActors.Sling(root,Ground(13,16),Quaternion.identity,capsule);
            LevelOneActors.Sling(root,Ground(13,43),Quaternion.Euler(0,180,0),capsule);
            Enemy(root,Ground(-12,9),true,"Atirador isolado");
            Enemy(root,Ground(6,13),false,"Obscurus do contrapeso");Enemy(root,Ground(-5,45),false,"Obscurus das ruínas A");Enemy(root,Ground(6,46),true,"Atirador das ruínas");Enemy(root,Ground(2,51),false,"Obscurus das ruínas B");
            LevelOneActors.Gem(root,Ground(0,69));var pickup=Object.FindAnyObjectByType<GemPickup>();pickup.gem=LevelOneAssets.Gem("Emerald");Object.DestroyImmediate(pickup.visual.gameObject);
            var model=Object.Instantiate(pickup.gem.model,pickup.transform);model.transform.localPosition=Vector3.up*1.25f;pickup.visual=model.transform;pickup.collectedLabel.text="ESMERALDA JÁ COLETADA";
            CampaignAssets.Label("RUÍNAS DOS FIOS\nOs contrapesos erguem a ponte.\nPontos brilhantes respondem à bolsa.",root,new Vector3(0,3,-8),.055f);
            for(int i=0;i<10;i++)
            {
                float x=i%2==0?-20:20,z=-7+(i/2)*5;var p=Ground(x,z);CampaignAssets.Primitive("Coluna quebrada",PrimitiveType.Cylinder,root,p+Vector3.up*1.5f,new Vector3(1.2f,1.5f,1.2f),stone);
            }
            var portal=Portal(root,new Vector3(0,0,-24));Finish(root,portal,raising,"RuinsNavigation");
        }
        private static EnemyBrain Enemy(Transform root,Vector3 p,bool ranged,string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(root,true);go.transform.position=p+Vector3.up*.02f;go.name=name;
            var brain=go.GetComponent<EnemyBrain>();brain.home=p;brain.arena=new Bounds(new Vector3(0,12,35),new Vector3(65,50,110));brain.ranged=ranged;brain.respawnEnabled=false;brain.projectileMaterial=CampaignAssets.Material("DarkYarn",new Color(.18f,.06f,.25f),true);return brain;
        }
        [MenuItem("Ho & Grão/Campanha/3 - Templo")]
        public static void Temple()
        {
            var root=Start(IslandTravel.TempleScene);Island(root,Vector3.zero,3.5f);Physics.SyncTransforms();
            var portal=Portal(root,new Vector3(0,0,-26));
            var bossRoot=new GameObject("O Desfiador");bossRoot.transform.SetParent(root,true);bossRoot.transform.position=Ground(0,6);
            var boss=bossRoot.AddComponent<DesfiadorBoss>();var box=bossRoot.AddComponent<CapsuleCollider>();box.center=Vector3.up*1.7f;box.height=3.4f;box.radius=1.15f;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab").GetComponent<CatFighter>().appearance;
            boss.appearance=Object.Instantiate(source,bossRoot.transform);boss.appearance.transform.localScale*=3.5f;boss.appearance.needle=true;boss.appearance.Apply();
            boss.status=CampaignAssets.Label("O DESFIADOR · 36 / 36",root,bossRoot.transform.position+Vector3.up*6,.08f);
            var ring=CampaignAssets.Primitive("Argola da bolsa",PrimitiveType.Sphere,bossRoot.transform,bossRoot.transform.position+new Vector3(1.5f,2.3f,0),Vector3.one*.6f,gold);boss.ring=ring.GetComponent<Renderer>();ring.AddComponent<BossYarnRing>().boss=boss;
            var bells=new GameObject("Três guizos dourados").transform;bells.SetParent(bossRoot.transform,false);boss.bells=bells;
            for(int i=0;i<3;i++){var bell=CampaignAssets.Primitive("Guizo "+(i+1),PrimitiveType.Sphere,bells,bossRoot.transform.position+new Vector3((i-1)*.8f,4.2f,0),Vector3.one*.65f,gold,false);CampaignAssets.Primitive("Fenda do guizo",PrimitiveType.Cube,bell.transform,bell.transform.position+new Vector3(0,-.18f,-.3f),new Vector3(.12f,.04f,.2f),stone,false);}
            var line=new GameObject("Sinalização espacial do chefe").AddComponent<LineRenderer>();line.transform.SetParent(root,false);line.sharedMaterial=CampaignAssets.Material("BossWarning",new Color(1,.22f,.07f),true);line.startWidth=line.endWidth=.1f;line.enabled=false;boss.telegraph=line;
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-9:9,z=i<2?-2:13;var p=Ground(x,z);var pillar=CampaignAssets.Primitive("Cobertura do templo "+i,PrimitiveType.Cylinder,root,p+Vector3.up*2,new Vector3(2.2f,2,2.2f),stone);pillar.AddComponent<ClimbableSurface>();Object.DestroyImmediate(pillar.GetComponent<Collider>());pillar.AddComponent<MeshCollider>().sharedMesh=pillar.GetComponent<MeshFilter>().sharedMesh;
                CampaignSetup.Anchor(root,p+new Vector3(0,3,-1.15f),p+Vector3.up*4.03f);
            }
            var doorway=new GameObject("Entrada do novelo").transform;doorway.SetParent(root,true);doorway.position=Ground(0,25);
            CampaignAssets.Primitive("Pilar do templo esquerdo",PrimitiveType.Cube,doorway,doorway.position+new Vector3(-4,3,0),new Vector3(2,6,2),stone);
            CampaignAssets.Primitive("Pilar do templo direito",PrimitiveType.Cube,doorway,doorway.position+new Vector3(4,3,0),new Vector3(2,6,2),stone);
            CampaignAssets.Primitive("Lintel",PrimitiveType.Cube,doorway,doorway.position+Vector3.up*6,new Vector3(10,1,2),stone);
            var door=CampaignAssets.Primitive("Porta dos três guizos",PrimitiveType.Cube,doorway,doorway.position+Vector3.up*3,new Vector3(6,6,1),gold);boss.templeDoor=door.transform;
            var yarn=CampaignAssets.Primitive("Novelo dourado lendário",PrimitiveType.Sphere,doorway,doorway.position+new Vector3(0,2,3),Vector3.one*1.4f,gold,false);var light=yarn.AddComponent<Light>();light.color=new Color(1,.7f,.2f);light.intensity=4;light.range=12;
            Finish(root,portal,null,"TempleNavigation");var campaign=Object.FindAnyObjectByType<CampaignScene>();campaign.stage.position=new Vector3(0,bossRoot.transform.position.y,3);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        private static IslandPortalSite Portal(Transform root,Vector3 point)
        {
            var anchor=new GameObject("Portal de retorno").transform;anchor.SetParent(root,true);anchor.position=point;
            var portal=IslandPortalSetup.Build(anchor,true);portal.transform.SetParent(root,true);
            foreach(var marker in new[]{portal.arrival,portal.entrance,portal.inside})marker.position=Ground(marker.position.x,marker.position.z)-Vector3.up*.16f;
            var aim=new GameObject("Alvo do portal");aim.transform.SetParent(portal.transform,false);aim.transform.localPosition=Vector3.up*1.2f;var c=aim.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(2.4f,2.6f,.4f);aim.AddComponent<AimInteractionSurface>().target=portal;
            return portal;
        }
        private static void Finish(Transform root,IslandPortalSite portal,RaisingPuzzleStairs raising,string navName)
        {
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();player.transform.SetPositionAndRotation(portal.arrival.position,portal.arrival.rotation);
            var campaign=new GameObject("Campanha · Capítulo").AddComponent<CampaignScene>();CampaignAssets.Configure(campaign);campaign.arrival=portal.arrival;campaign.stage=CampaignSetup.Stage(campaign.transform,portal.arrival.position+Vector3.right*6);
            var island=Object.FindAnyObjectByType<VoidIsland>();var so=new SerializedObject(island);so.FindProperty("voidHeight").floatValue=-30;((Transform)so.FindProperty("spawn").objectReferenceValue).SetPositionAndRotation(portal.arrival.position,portal.arrival.rotation);
            var surfaces=root.GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger).ToArray();var list=so.FindProperty("surfaces");list.arraySize=surfaces.Length;for(int i=0;i<surfaces.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=surfaces[i];so.ApplyModifiedPropertiesWithoutUndo();
            CampaignSetup.SaveNavigation(navName);if(raising)raising.navigation=Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>().First(s=>s.name==navName);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.4f,.6f,.65f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.004f;
            PresentationEnvironment.Culling();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            string path=SceneManager.GetActiveScene().path;if(!EditorBuildSettings.scenes.Any(s=>s.path==path))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(path,true)).ToArray();AssetDatabase.SaveAssets();
        }
        [MenuItem("Ho & Grão/Campanha/4 - Livro inicial")]
        public static void MainMenu()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            foreach(var old in Object.FindObjectsByType<MainMenuController>())Object.DestroyImmediate(old.gameObject);
            var previous=GameObject.Find("Campanha · Livro inicial");if(previous)Object.DestroyImmediate(previous);
            var root=new GameObject("Campanha · Livro inicial").transform;var sceneConfig=root.gameObject.AddComponent<CampaignScene>();sceneConfig.menu=true;
            CampaignAssets.Primitive("Piso da oficina",PrimitiveType.Cube,root,new Vector3(0,-.2f,0),new Vector3(10,.4f,10),stone);
            Camera.main.cullingMask=-1;Camera.main.useOcclusionCulling=false;
            var sun=new GameObject("Luz quente da oficina").AddComponent<Light>();sun.transform.SetParent(root,false);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(50,-35,0);sun.intensity=1.3f;sun.color=new Color(1,.88f,.69f);
            CampaignAssets.Primitive("Parede da oficina",PrimitiveType.Cube,root,new Vector3(0,1.5f,3),new Vector3(8,3,.3f),CampaignAssets.Material("WorkshopWall",new Color(.28f,.2f,.15f)));
            if(!Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>())Camera.main.gameObject.AddComponent<Unity.Cinemachine.CinemachineBrain>();CampaignSetup.Book(root,Vector3.zero,true);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
