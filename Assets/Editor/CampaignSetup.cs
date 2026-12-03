using System;
using System.IO;
using System.Linq;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class CampaignSetup
    {
        public static void Backup()
        {
            Directory.CreateDirectory("Temp/CampaignBackup");
            foreach(string path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,"Assets/Scenes/MainMenu.unity"})
            {string target="Temp/CampaignBackup/"+Path.GetFileName(path);if(!File.Exists(target))File.Copy(path,target);}
        }
        [MenuItem("Ho & Grão/Campanha/1 - Conteúdo e vila")]
        public static void Village()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode");Backup();CampaignAssets.Import();
            var scene=EditorSceneManager.OpenScene(IslandTravel.BaseScene);
            var previous=GameObject.Find("Campanha · Vila");if(previous)Object.DestroyImmediate(previous);
            var root=new GameObject("Campanha · Vila").transform;
            var zone=Object.FindAnyObjectByType<SafeRecruitmentZone>();ConfigureParty(zone);
            var point=zone.console.position;point=BaseIslandSetup.Ground(point.x,point.z);
            var book=Book(root,point+new Vector3(0,0,1),false);book.recruitment=zone;
            var campaign=root.gameObject.AddComponent<CampaignScene>();CampaignAssets.Configure(campaign);campaign.arrival=Object.FindAnyObjectByType<IslandPortalSite>().arrival;
            campaign.stage=Stage(root,point+Vector3.right*5);
            Tutorial(root,point+Vector3.left*7);
            Houses(root);
            // A named resident with editable personality, cloned from an existing villager.
            var source=Object.FindObjectsByType<CatDialogueActor>().First();var lia=Object.Instantiate(source.gameObject,root);lia.name="Lia";lia.transform.position=BaseIslandSetup.Ground(point.x+5,point.z-5);
            var personality=ScriptableObject.CreateInstance<CatPersonality>();string path=CampaignAssets.Root+"/Lia.asset";var existing=AssetDatabase.LoadAssetAtPath<CatPersonality>(path);if(existing){Object.DestroyImmediate(personality);personality=existing;}else AssetDatabase.CreateAsset(personality,path);
            var p=new SerializedObject(personality);p.FindProperty("catId").stringValue="lia";p.FindProperty("displayName").stringValue="Lia";p.FindProperty("palette").objectReferenceValue=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/04_Branco.asset");p.FindProperty("instructions").arraySize=0;p.FindProperty("randomLines").arraySize=1;p.FindProperty("randomLines").GetArrayElementAtIndex(0).stringValue="Ho sempre inventa alguma coisa bonita. Espero que vocês voltem logo!";p.ApplyModifiedPropertiesWithoutUndo();
            var actorData=new SerializedObject(lia.GetComponent<CatDialogueActor>());var personalityField=actorData.FindProperty("personality");if(personalityField!=null){personalityField.objectReferenceValue=personality;actorData.ApplyModifiedPropertiesWithoutUndo();}
            var reward=lia.GetComponent<RubyNpcReward>();if(reward)Object.DestroyImmediate(reward);
            var appearance=lia.GetComponentInChildren<CatAppearance>();if(appearance){appearance.personality=personality;appearance.Apply();}
            ConfigureWorld(root);SaveNavigation("VillageCampaignNavigation");CampaignVillageRepair.RebuildNavigation();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            ConfigureFirstIsland();ConfigureCatalog();
        }
        public static void ConfigureParty(SafeRecruitmentZone zone=null)
        {
            var party=Object.FindAnyObjectByType<PartyController>();if(party){party.roster=CampaignAssets.Roster();if(!party.GetComponent<YarnAnchorFlight>())party.gameObject.AddComponent<YarnAnchorFlight>();EditorUtility.SetDirty(party);}
            foreach(var safe in Object.FindObjectsByType<SafeRecruitmentZone>())safe.bookOnly=true;
            if(!zone || zone.previewRoots==null || zone.previewRoots.Length==0)return;
            var originals=zone.previewRoots;var roster=CampaignAssets.Roster();var center=originals.Aggregate(Vector3.zero,(sum,t)=>sum+t.position)/originals.Length;var rotation=originals[0].rotation;
            var previews=new Transform[roster.Length];
            for(int i=0;i<roster.Length;i++)
            {
                previews[i]=i<originals.Length?originals[i]:Object.Instantiate(originals[0],originals[0].parent);
                previews[i].position=center+Vector3.right*((i-(roster.Length-1)*.5f)*1.6f);previews[i].rotation=rotation;
                var look=previews[i].GetComponentInChildren<CatAppearance>(true);if(look)roster[i].Apply(look);previews[i].name="Retrato vivo · "+roster[i].displayName;
            }
            zone.previewRoots=previews;EditorUtility.SetDirty(zone);
        }
        public static CampaignBook Book(Transform parent,Vector3 point,bool menu)
        {
            var root=new GameObject("Livro de aventuras").transform;root.SetParent(parent,true);root.position=point;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(CampaignAssets.Asset<GameObject>("Workbench.fbx"));model.transform.SetParent(root,false);
            var bounds=model.GetComponentsInChildren<Renderer>().Aggregate(new Bounds(point,Vector3.zero),(b,r)=>{b.Encapsulate(r.bounds);return b;});
            float scale=2.8f/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;
            bounds=model.GetComponentsInChildren<Renderer>().Aggregate(new Bounds(point,Vector3.zero),(b,r)=>{b.Encapsulate(r.bounds);return b;});
            var blocker=root.gameObject.AddComponent<BoxCollider>();blocker.center=new Vector3(0,bounds.size.y*.5f,0);blocker.size=new Vector3(2.8f,bounds.size.y,1.1f);
            var book=root.gameObject.AddComponent<CampaignBook>();book.titleScreen=menu;
            book.pages=new GameObject("Superfície do livro").transform;book.pages.SetParent(root,false);book.pages.localPosition=new Vector3(0,bounds.size.y+.035f,0);book.pages.localRotation=Quaternion.Euler(90,0,0);
            book.view=new GameObject("Vista superior").transform;book.view.SetParent(root,false);book.view.position=book.pages.position+Vector3.up*2.75f;book.view.rotation=Quaternion.Euler(90,0,0);
            var aim=book.pages.gameObject.AddComponent<BoxCollider>();aim.isTrigger=true;aim.size=new Vector3(1.55f,1,.12f);book.pages.gameObject.AddComponent<AimInteractionSurface>().target=book;
            CampaignAssets.Label("LIVRO DE AVENTURAS · E",root,point+new Vector3(0,bounds.size.y+.8f,0),.04f);
            return book;
        }
        public static Transform Stage(Transform parent,Vector3 point)
        {
            var root=new GameObject("Palco da história").transform;root.SetParent(parent,true);root.position=point;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab").GetComponent<CatFighter>().appearance;
            for(int i=0;i<3;i++)
            {
                var visual=Object.Instantiate(prefab,root);visual.name=i==0?"Ho":i==1?"Grão":"Lia";visual.transform.localPosition=new Vector3((i-1)*1.4f,0,0);visual.transform.localRotation=Quaternion.Euler(0,180,0);
                if(i<2)CampaignAssets.Asset<PartyCharacter>(i==0?"ho.asset":"grao.asset").Apply(visual);else {visual.personality=null;visual.needle=false;visual.palette=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/04_Branco.asset");visual.Apply();}
            }
            var scarf=CampaignAssets.Primitive("Cachecol dourado",PrimitiveType.Cube,root,point+new Vector3(0,.65f,-.5f),new Vector3(1.8f,.06f,.35f),CampaignAssets.Material("GoldenThread",new Color(1,.65f,.08f),true),false);
            root.gameObject.SetActive(false);return root;
        }
        private static void Tutorial(Transform parent,Vector3 origin)
        {
            origin=BaseIslandSetup.Ground(origin.x,origin.z);
            CampaignAssets.Label("TRILHA DOS IRMÃOS\nTreine antes de falar com o guardião do rubi",parent,origin+Vector3.up*2.5f,.045f);
            var dummy=CampaignAssets.Primitive("Boneco de treino",PrimitiveType.Capsule,parent,origin+new Vector3(0,.8f,-3),new Vector3(.65f,.8f,.65f),CampaignAssets.Material("TrainingDummy",new Color(.65f,.38f,.19f)));dummy.AddComponent<TutorialDummy>();
            LevelOneActors.Puzzle(parent,BaseIslandSetup.Ground(origin.x+4,origin.z-4)+Vector3.up*.09f,"Trilho de treino");
            var wall=CampaignAssets.Primitive("Painel de escalada",PrimitiveType.Cube,parent,origin+new Vector3(-4,1.5f,-3),new Vector3(4,3,2.5f),CampaignAssets.Material("TrainingWall",new Color(.35f,.43f,.4f)));wall.AddComponent<ClimbableSurface>();
            Anchor(parent,wall.transform.position+new Vector3(0,.5f,-1.35f),wall.transform.position+new Vector3(0,1.52f,0));
        }
        public static YarnAnchor Anchor(Transform parent,Vector3 point,Vector3 destination)
        {
            var go=CampaignAssets.Primitive("Âncora de lã · Mire e carregue",PrimitiveType.Sphere,parent,point,Vector3.one*.42f,CampaignAssets.Material("AnchorGlow",new Color(.1f,1,.7f),true));
            var anchor=go.AddComponent<YarnAnchor>();anchor.glow=go.GetComponent<Renderer>();var landing=new GameObject("Pouso seguro da âncora").transform;landing.SetParent(parent,true);landing.position=destination;anchor.landing=landing;
            var light=go.AddComponent<Light>();light.color=new Color(.2f,1,.7f);light.range=3;light.intensity=1.2f;return anchor;
        }
        private static void Houses(Transform root)
        {
            for(int i=0;i<4;i++){var house=BaseIslandImport.Model("House0"+(i+1),root);house.name="Casa adicional "+(i+1);}
            CampaignVillageRepair.Place(root);
        }
        private static void ConfigureFirstIsland()
        {
            var scene=EditorSceneManager.OpenScene(IslandTravel.LevelOneScene);ConfigureParty();
            var campaign=Object.FindAnyObjectByType<CampaignScene>();if(!campaign)campaign=new GameObject("Campanha · Ilha dos mecanismos").AddComponent<CampaignScene>();CampaignAssets.Configure(campaign);campaign.arrival=Object.FindAnyObjectByType<IslandPortalSite>().arrival;if(campaign.stage)Object.DestroyImmediate(campaign.stage.gameObject);campaign.stage=Stage(campaign.transform,campaign.arrival.position+Vector3.right*6);
            var enemies=Object.FindObjectsByType<EnemyBrain>().OrderBy(e=>e.name).ToArray();for(int i=0;i<enemies.Length;i++){enemies[i].ranged=i==0 || i==4;enemies[i].projectileMaterial=CampaignAssets.Material("DarkYarn",new Color(.18f,.06f,.25f),true);EditorUtility.SetDirty(enemies[i]);}
            EditorSceneManager.SaveScene(scene);
        }
        public static void ConfigureCatalog()
        {
            var c=IslandPortalSetup.Catalog();
            var two=c.destinations.First(d=>d.id=="island2");two.displayName="Ruínas dos fios";two.scenePath=IslandTravel.LevelTwoScene;two.requiredGem="sapphire";
            var final=c.destinations.First(d=>d.id=="final");final.displayName="Templo dos três guizos";final.requiredGem="emerald";final.scenePath=IslandTravel.TempleScene;final.lockedMessage="Recupere a esmeralda nas Ruínas dos fios";
            // Preserve array indices used by authored portal relics; hide development/unused entries at runtime.
            EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();
        }
        public static void ConfigureWorld(Transform added)
        {
            var island=Object.FindAnyObjectByType<VoidIsland>();if(!island)return;var so=new SerializedObject(island);
            var old=so.FindProperty("surfaces");var list=Enumerable.Range(0,old.arraySize).Select(i=>old.GetArrayElementAtIndex(i).objectReferenceValue as Collider).Where(c=>c).Concat(added.GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger)).Distinct().ToArray();old.arraySize=list.Length;for(int i=0;i<list.Length;i++)old.GetArrayElementAtIndex(i).objectReferenceValue=list[i];so.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void SaveNavigation(string name)
        {
            var surface=new GameObject(name).AddComponent<Unity.AI.Navigation.NavMeshSurface>();surface.collectObjects=Unity.AI.Navigation.CollectObjects.All;surface.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.15f;
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();bool active=player && player.gameObject.activeSelf;if(player)player.gameObject.SetActive(false);surface.BuildNavMesh();if(player)player.gameObject.SetActive(active);
            string path=CampaignAssets.Root+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(path);if(existing){EditorUtility.CopySerialized(surface.navMeshData,existing);surface.navMeshData=existing;EditorUtility.SetDirty(existing);}else AssetDatabase.CreateAsset(surface.navMeshData,path);
        }
    }
}
