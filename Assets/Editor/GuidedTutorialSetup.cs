using System;
using System.IO;
using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using HoAndTheBells.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class GuidedTutorialSetup
    {
        private static Vector3 Floor(float x,float z)=>BaseIslandSetup.Ground(x,z);
        private static Transform Marker(string name,Transform parent,Vector3 p)
        {var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=p;return t;}
        [MenuItem("Ho & Grão/Campanha/Tutorial guiado e colisões reais")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==IslandTravel.BaseScene)EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Directory.CreateDirectory("Temp/GuidedTutorial");string backup="Temp/GuidedTutorial/BaseIsland-before.unity";if(!File.Exists(backup))File.Copy(IslandTravel.BaseScene,backup);
            var scene=EditorSceneManager.OpenScene(IslandTravel.BaseScene);var root=GameObject.Find("Campanha · Vila").transform;
            Build(root);CampaignPolishSetup.Apply();FixHouses(root);RenameResidents();CampaignSetup.ConfigureWorld(root);CampaignVillageRepair.RebuildNavigation();PresentationEnvironment.Culling();
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        public static void Build(Transform parent)
        {
            string[] oldNames={"Boneco de treino","Trilho de treino","Painel de escalada","Âncora de lã · Mire e carregue","Pouso seguro da âncora","Tutorial guiado · Parte baixa"};
            foreach(var child in parent.Cast<Transform>().Where(t=>oldNames.Contains(t.name) || t.name.StartsWith("TRILHA DOS IRMÃOS")).ToArray())Object.DestroyImmediate(child.gameObject);
            var root=new GameObject("Tutorial guiado · Parte baixa").transform;root.SetParent(parent,true);
            Vector2[] positions={new Vector2(14,48),new Vector2(24,40),new Vector2(35,32),new Vector2(42,23),new Vector2(34,16),new Vector2(23,10),new Vector2(18,0),new Vector2(24,4),new Vector2(43,3)};
            var starts=new Transform[10];var stops=new Transform[10];
            for(int i=0;i<9;i++)
            {
                var p=Floor(positions[i].x,positions[i].y);starts[i]=Marker("Início seguro "+i,root,p+Vector3.up*.03f);starts[i].rotation=Quaternion.Euler(0,180,0);
                stops[i]=Marker("Estação de Linho "+i,root,Floor(p.x-2.3f,p.z));
            }
            var book=Object.FindAnyObjectByType<CampaignBook>();starts[9]=Marker("Livro da vila",root,Floor(book.transform.position.x,book.transform.position.z-1.4f)+Vector3.up*.03f);
            stops[9]=Marker("Linho junto ao livro",root,Floor(book.transform.position.x-3,book.transform.position.z-1.4f));
            var material=CampaignAssets.Material("LinhoTrainingWood",new Color(.48f,.3f,.15f));
            var jump=CampaignAssets.Primitive("Tronco baixo de prática",PrimitiveType.Cube,root,Floor(35,30)+Vector3.up*.2f,new Vector3(2,.4f,.5f),material);
            var wall=CampaignAssets.Primitive("Painel de prática · Linho",PrimitiveType.Cube,root,Floor(34,11)+Vector3.up*1.5f,new Vector3(4,3,2.5f),CampaignAssets.Material("LinhoTrainingStone",new Color(.38f,.42f,.34f)));wall.AddComponent<ClimbableSurface>();
            var dummy=CampaignAssets.Primitive("Boneco de Linho",PrimitiveType.Capsule,root,Floor(18,-2.5f)+Vector3.up*.8f,new Vector3(.65f,.8f,.65f),material).AddComponent<TutorialDummy>();
            var rail=LevelOneActors.Puzzle(root,Floor(24,-2)+Vector3.up*.09f,"Trilho de Linho");rail.label.gameObject.SetActive(false);
            var anchorWall=CampaignAssets.Primitive("Patamar de impulso · Linho",PrimitiveType.Cube,root,Floor(43,-3)+Vector3.up*1.5f,new Vector3(4,3,2.5f),CampaignAssets.Material("LinhoTrainingStone",new Color(.38f,.42f,.34f)));anchorWall.AddComponent<ClimbableSurface>();
            var anchor=CampaignSetup.Anchor(root,anchorWall.transform.position+new Vector3(0,.5f,1.35f),anchorWall.transform.position+new Vector3(0,1.52f,0));
            var source=Object.FindObjectsByType<CatDialogueActor>().First(a=>a.GetComponent<RubyNpcReward>());
            var go=Object.Instantiate(source.gameObject,root);go.name="Mestre Linho";go.transform.position=stops[0].position;
            var reward=go.GetComponent<RubyNpcReward>();if(reward)Object.DestroyImmediate(reward);
            string path=CampaignAssets.Root+"/MestreLinho.asset";var personality=AssetDatabase.LoadAssetAtPath<CatPersonality>(path);
            if(!personality){personality=ScriptableObject.CreateInstance<CatPersonality>();AssetDatabase.CreateAsset(personality,path);}
            var data=new SerializedObject(personality);data.FindProperty("catId").stringValue="mestre-linho";data.FindProperty("displayName").stringValue="Mestre Linho";data.FindProperty("palette").objectReferenceValue=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/04_Branco.asset");data.FindProperty("instructions").arraySize=0;data.FindProperty("randomLines").arraySize=1;data.FindProperty("randomLines").GetArrayElementAtIndex(0).stringValue="Uma pata de cada vez, meus jovens.";data.ApplyModifiedPropertiesWithoutUndo();
            var actor=go.GetComponent<CatDialogueActor>();var fields=new SerializedObject(actor);fields.FindProperty("personality").objectReferenceValue=personality;fields.ApplyModifiedPropertiesWithoutUndo();
            var look=go.GetComponentInChildren<CatAppearance>();look.model=3;look.needle=false;look.personality=personality;look.Apply();
            var animator=look.GetComponent<Animator>();go.GetComponent<CatNpcWander>().Configure(animator,look.transform,stops,Array.Empty<CatStairRoute>(),8);go.GetComponent<CatNpcWander>().ConfigureParkour(Array.Empty<CatParkourRoute>());
            var agent=go.GetComponent<NavMeshAgent>();agent.speed=1.5f;agent.stoppingDistance=.5f;agent.autoBraking=true;
            var mentor=go.AddComponent<TutorialMentor>();mentor.stations=stops;mentor.playerStarts=starts;mentor.dummy=dummy;mentor.rail=rail;mentor.anchor=anchor;
            mentor.speech=CampaignAssets.Label("",go.transform,go.transform.position+Vector3.up*2,.035f);mentor.speech.gameObject.SetActive(false);
            var beard=CampaignAssets.Primitive("Barba de Linho",PrimitiveType.Sphere,go.transform,go.transform.position+new Vector3(0,.91f,.35f),new Vector3(.25f,.16f,.12f),CampaignAssets.Material("LinhoWhite",new Color(.86f,.84f,.73f)),false);
            var aim=go.GetComponentInChildren<AimInteractionSurface>();if(!aim){var target=new GameObject("Alvo de conversa de Linho");target.transform.SetParent(go.transform,false);target.transform.localPosition=Vector3.up*.8f;var collider=target.AddComponent<CapsuleCollider>();collider.isTrigger=true;collider.radius=.3f;collider.height=1.5f;aim=target.AddComponent<AimInteractionSurface>();}aim.target=actor;
            var sign=CampaignAssets.Label("CAMINHO DO APRENDIZ →\nConverse com Mestre Linho",root,Floor(9,53)+Vector3.up*1.6f,.045f);sign.transform.rotation=Quaternion.Euler(0,180,0);
            CampaignSetup.ConfigureWorld(root);
        }
        public static void FixHouses(Transform parent)
        {
            var village=GameObject.Find("Elevated Village").transform;
            foreach(var old in village.Cast<Transform>().Where(t=>t.name.StartsWith("House Collision")).ToArray())Object.DestroyImmediate(old.gameObject);
            var supports=parent.Find("Apoios das casas");if(supports)foreach(var old in supports.Cast<Transform>().Where(t=>t.name.StartsWith("Colisão da casa")).ToArray())Object.DestroyImmediate(old.gameObject);
            var houses=Enumerable.Range(1,6).Select(i=>village.Find("House0"+i)).Concat(Enumerable.Range(1,4).Select(i=>parent.Find("Casa adicional "+i)));
            foreach(var house in houses)
            {
                foreach(var box in house.GetComponentsInChildren<BoxCollider>())Object.DestroyImmediate(box);
                BaseIslandImport.MeshColliders(house.gameObject);foreach(var mesh in house.GetComponentsInChildren<MeshCollider>())mesh.convex=false;
            }
            CampaignSetup.ConfigureWorld(GameObject.Find("Base Island Environment").transform);CampaignSetup.ConfigureWorld(parent);
        }
        private static void RenameResidents()
        {
            string[] names={"Seu Bento","Amora","Tobias","Íris"};for(int i=0;i<4;i++)
            {
                var p=AssetDatabase.LoadAssetAtPath<CatPersonality>("Assets/Settings/CatPersonalities/Cat"+i+".asset");var so=new SerializedObject(p);so.FindProperty("displayName").stringValue=names[i];so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(p);
            }
        }
    }
}
