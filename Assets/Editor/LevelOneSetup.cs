using System;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class LevelOneSetup
    {
        [MenuItem("Ho & Grão/Montar fase 1 e joias")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            LevelOneAssets.Import();ConfigureCatalog();
            foreach(string name in new[]{"BaseIsland","SampleScene"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");RegroundRocks();
                if(name=="BaseIsland")
                {
                    var personality=AssetDatabase.LoadAssetAtPath<CatPersonality>("Assets/Settings/CatPersonalities/Cat0.asset");
                    var npc=Object.FindObjectsByType<CatDialogueActor>().First(c=>c.Personality==personality);
                    var reward=npc.GetComponent<RubyNpcReward>();if(!reward)reward=npc.gameObject.AddComponent<RubyNpcReward>();reward.ruby=LevelOneAssets.Gem("Ruby");EditorUtility.SetDirty(reward);
                }
                UpdateRelics(Object.FindAnyObjectByType<IslandPortalSite>());
                EditorSceneManager.SaveScene(scene);
            }
            BuildScene();AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.LevelOneScene);
        }
        private static void ConfigureCatalog()
        {
            var catalog=IslandPortalSetup.Catalog();var first=catalog.destinations.First(d=>d.id=="island1");
            first.displayName="Fase 1 · Ilha dos mecanismos";first.scenePath=IslandTravel.LevelOneScene;first.requiredGem="ruby";first.relicColor=LevelOneAssets.Gem("Ruby").color;first.lockedMessage="Converse com o morador que guarda o rubi na vila";
            var second=catalog.destinations.First(d=>d.id=="island2");second.requiredGem="sapphire";second.relicColor=LevelOneAssets.Gem("Sapphire").color;second.lockedMessage="Encontre a safira na ilha vizinha da fase 1";
            EditorUtility.SetDirty(catalog);
        }
        private static void BuildScene()
        {
            var sample=EditorSceneManager.OpenScene(IslandTravel.TestScene);EditorSceneManager.SaveScene(sample,IslandTravel.LevelOneScene,true);
            var scene=EditorSceneManager.OpenScene(IslandTravel.LevelOneScene);
            var recruit=Object.Instantiate(Object.FindAnyObjectByType<SafeRecruitmentZone>().gameObject);recruit.name="Recrutamento seguro da fase 1";
            string[] keep={"Main Camera","Directional Light","Global Volume","Adventure Player","Pause Menu Canvas","Gameplay EventSystem","Cat Dialogue","Void and Life System","Settings Canvas","Speed Lines Canvas","Island Soundscape",recruit.name};
            foreach(var root in scene.GetRootGameObjects())if(!keep.Contains(root.name))Object.DestroyImmediate(root);
            var environment=new GameObject("Fase 1 · Ambiente").transform;
            var ground=LevelOneAssets.Model("IslandOne",environment);LevelOneAssets.MeshColliders(ground);LevelOneTerrain.GroundCollider=ground.GetComponentInChildren<MeshCollider>();Physics.SyncTransforms();
            var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();var capsule=player.GetComponent<CharacterController>();
            var puzzles=new[]{LevelOneActors.Puzzle(environment,LevelOneTerrain.Ground(-7,3)+Vector3.up*.09f,"Mecanismo A"),LevelOneActors.Puzzle(environment,LevelOneTerrain.Ground(8,3)+Vector3.up*.09f,"Mecanismo B")};
            var stairs=LevelOneTerrain.Stairs(environment,puzzles);
            var high=LevelOneTerrain.High(-57,-5);
            var bonus=LevelOneAssets.Model("BonusIsland",environment);bonus.transform.position=new Vector3(-98,high.y,-5);LevelOneAssets.MeshColliders(bonus);Physics.SyncTransforms();
            LevelOneActors.Sling(environment,high,Quaternion.Euler(0,-90,0),capsule);
            LevelOneActors.Sling(environment,new Vector3(-89,high.y,-5),Quaternion.Euler(0,90,0),capsule);
            var plateau=bonus.GetComponentsInChildren<MeshFilter>().First(f=>f.name.Contains("Plateau")).GetComponent<Renderer>().bounds;
            LevelOneActors.Gem(environment,new Vector3(plateau.center.x,plateau.max.y,plateau.center.z));
            var center=LevelOneTerrain.Ground(25,35);recruit.transform.position=center;recruit.GetComponent<SafeRecruitmentZone>().size=new Vector3(20,8,14);
            var anchor=new GameObject("Portal de retorno à vila").transform;anchor.position=LevelOneTerrain.Ground(12,50);
            var portal=IslandPortalSetup.Build(anchor,true);
            UpdateRelics(portal);
            foreach(var marker in new[]{portal.entrance,portal.inside,portal.arrival}){var p=LevelOneTerrain.Ground(marker.position.x,marker.position.z);marker.position=p-Vector3.up*(capsule.center.y-capsule.height/2)+Vector3.up*.03f;}
            var aim=new GameObject("Alvo da mira do portal");aim.transform.SetParent(portal.transform,false);aim.transform.position=portal.transform.Find("Portal Surface").GetComponent<Renderer>().bounds.center;
            var trigger=aim.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(2.4f,2.6f,.5f);aim.AddComponent<AimInteractionSurface>().target=portal;
            player.transform.SetPositionAndRotation(portal.arrival.position,portal.arrival.rotation);
            var island=Object.FindAnyObjectByType<VoidIsland>();island.name="Void da fase 1";var fields=new SerializedObject(island);fields.FindProperty("voidHeight").floatValue=-30;
            var spawn=(Transform)fields.FindProperty("spawn").objectReferenceValue;spawn.SetPositionAndRotation(portal.arrival.position,portal.arrival.rotation);
            LevelOneTerrain.Enemies(environment);LevelOneTerrain.Decorate(environment);
            var surfaces=environment.GetComponentsInChildren<Collider>(true).Where(c=>!c.isTrigger).ToArray();var list=fields.FindProperty("surfaces");list.arraySize=surfaces.Length;for(int i=0;i<surfaces.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=surfaces[i];fields.ApplyModifiedPropertiesWithoutUndo();
            stairs.navigation=LevelOneTerrain.Navigation(environment,player);
            CampaignPolishSetup.Apply();PresentationEnvironment.Culling();EditorSceneManager.SaveScene(scene);
            if(!EditorBuildSettings.scenes.Any(s=>s.path==IslandTravel.LevelOneScene))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(IslandTravel.LevelOneScene,true)).ToArray();
        }
        private static void RegroundRocks()
        {
            var island=Object.FindAnyObjectByType<VoidIsland>();int layer=LayerMask.NameToLayer("AmbientRocks");
            foreach(var root in Object.FindObjectsByType<LODGroup>().Where(l=>l.gameObject.layer==layer))
            {
                var point=root.transform.position;var hits=Physics.RaycastAll(new Vector3(point.x,120,point.z),Vector3.down,240,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Where(h=>h.collider.gameObject.layer!=layer && island.Supports(h.collider) && h.normal.y>.6f).OrderBy(h=>h.distance).ToArray();
                if(hits.Length>0)root.transform.position=hits[0].point+Vector3.up*.01f;
            }
        }
        private static void UpdateRelics(IslandPortalSite site)
        {
            var catalog=IslandPortalSetup.Catalog();
            for(int i=0;i<catalog.destinations.Length;i++)
            {
                string id=catalog.destinations[i].requiredGem;if(string.IsNullOrEmpty(id))continue;
                var root=site.relics[i];foreach(Transform child in root.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                var model=Object.Instantiate(LevelOneAssets.Gem(id=="ruby"?"Ruby":"Sapphire").model,root.transform);model.transform.localPosition=Vector3.zero;model.transform.localScale=Vector3.one*.85f;
                var relic=model.AddComponent<GemPortalRelic>();relic.gemId=id;
            }
        }
    }
}
