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
            var root=Start(IslandTravel.LevelTwoScene);Island(root,Vector3.zero,3);Island(root,new Vector3(0,13,46),1.5f);Island(root,new Vector3(0,20,69),1);
            Physics.SyncTransforms();var puzzles=new[]{LevelOneActors.Puzzle(root,Ground(-12,1)+Vector3.up*.09f,"Contrapeso do fio A"),LevelOneActors.Puzzle(root,Ground(-12,10)+Vector3.up*.09f,"Contrapeso do fio B")};
            foreach(var puzzle in puzzles){puzzle.transform.rotation=Quaternion.Euler(0,90,0);ImpactTraversalSetup.SupportPuzzle(puzzle);}
            ImpactTraversalSetup.RuinsLift(root,0,30,0,13,new Vector3(0,0,26.5f),Ground(0,33)+Vector3.up*.03f,puzzles);
            ImpactTraversalSetup.RuinsLift(root,0,59,13,20,new Vector3(0,13,55.5f),Ground(0,62)+Vector3.up*.03f,System.Array.Empty<RailPuzzle>());
            Enemy(root,Ground(-16,17),true,"Atirador isolado");
            Enemy(root,Ground(6,13),false,"Obscurus do contrapeso");Enemy(root,Ground(-5,45),false,"Obscurus das ruínas A");Enemy(root,Ground(6,46),true,"Atirador das ruínas");Enemy(root,Ground(2,51),false,"Obscurus das ruínas B");
            LevelOneActors.Gem(root,Ground(0,69));var pickup=Object.FindAnyObjectByType<GemPickup>();pickup.gem=LevelOneAssets.Gem("Emerald");Object.DestroyImmediate(pickup.visual.gameObject);
            var model=Object.Instantiate(pickup.gem.model,pickup.transform);model.transform.localPosition=Vector3.up*1.25f;pickup.visual=model.transform;pickup.collectedLabel.text="ESMERALDA JÁ COLETADA";
            CampaignAssets.Label("RUÍNAS DOS FIOS\nOs contrapesos despertam o brilho.\nPontos brilhantes respondem à bolsa.",root,new Vector3(0,3,-8),.055f);
            for(int i=0;i<10;i++)
            {
                float x=i%2==0?-20:20,z=-7+(i/2)*5;var p=Ground(x,z);CampaignAssets.Primitive("Coluna quebrada",PrimitiveType.Cylinder,root,p+Vector3.up*1.5f,new Vector3(1.2f,1.5f,1.2f),stone);
            }
            var portal=Portal(root,new Vector3(0,0,-24));Finish(root,portal,null,"RuinsNavigation");
        }
        private static EnemyBrain Enemy(Transform root,Vector3 p,bool ranged,string name)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(root,true);go.transform.position=p+Vector3.up*.02f;go.name=name;
            var brain=go.GetComponent<EnemyBrain>();brain.home=p;brain.arena=new Bounds(new Vector3(0,12,35),new Vector3(65,50,110));brain.ranged=ranged;brain.respawnEnabled=false;brain.projectileMaterial=CampaignAssets.Material("DarkYarn",new Color(.18f,.06f,.25f),true);return brain;
        }
        [MenuItem("Ho & Grão/Campanha/3 - Templo")]
        public static void Temple()
        {
            var root=Start(IslandTravel.TempleScene);
            var boss=BossColiseumSetup.Build(root);Physics.SyncTransforms();
            var safe=Object.FindAnyObjectByType<SafeRecruitmentZone>();safe.transform.position=new Vector3(0,0,-30);safe.size=new Vector3(12,6,7);
            var portal=Portal(root,new Vector3(0,0,-28));
            Finish(root,portal,null,"TempleNavigation");BossColiseumSetup.Complete(boss);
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
            CampaignPolishSetup.Apply();PresentationEnvironment.Culling();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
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
