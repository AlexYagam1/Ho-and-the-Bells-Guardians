using System;
using System.Linq;
using HoAndTheBells.Editor;
using HoAndTheBells.World;
using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
public static class FinishCampaign
{
    public static object Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene})
        {
            var scene=EditorSceneManager.OpenScene(path);var chapter=Object.FindAnyObjectByType<CampaignScene>();CampaignAssets.Configure(chapter);
            foreach(var portal in Object.FindObjectsByType<IslandPortalSite>())
            {
                if(!portal.GetComponentInChildren<ParticleSystem>())CampaignAssets.Sparks(portal.transform,new Vector3(0,1.3f,.1f),new Color(.2f,.85f,1));
                var catalog=IslandPortalSetup.Catalog();for(int i=0;i<catalog.destinations.Length;i++)
                {
                    string id=catalog.destinations[i].requiredGem;if(string.IsNullOrEmpty(id))continue;var relic=portal.relics[i];
                    if(relic.GetComponentsInChildren<GemPortalRelic>(true).Any(g=>g.gemId==id))continue;
                    foreach(Transform child in relic.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                    var gem=LevelOneAssets.Gem(id=="ruby"?"Ruby":id=="sapphire"?"Sapphire":"Emerald");var model=Object.Instantiate(gem.model,relic.transform);model.transform.localPosition=Vector3.zero;model.transform.localScale=Vector3.one*.85f;model.AddComponent<GemPortalRelic>().gemId=id;
                }
            }
            if(path==IslandTravel.BaseScene)
            {
                var additions=GameObject.Find("Campanha · Vila").transform.Cast<Transform>().Where(t=>t.name.StartsWith("Casa adicional")).ToArray();
                var originals=GameObject.Find("Elevated Village").GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("House")).Select(f=>f.transform.position).ToArray();
                Vector2[] backups={new Vector2(-25,-100),new Vector2(25,-100),new Vector2(-38,-91),new Vector2(39,-80)};
                foreach(var house in additions)
                {
                    if(!originals.Any(p=>Vector3.ProjectOnPlane(p-house.position,Vector3.up).magnitude<11))continue;
                    foreach(var p in backups)if(BaseIslandSetup.Ray(p.x,p.y,out var hit) && hit.normal.y>.85f && originals.All(o=>Vector3.ProjectOnPlane(o-hit.point,Vector3.up).magnitude>11)){house.position=hit.point;break;}
                }
                if(additions.Length!=4)throw new Exception("Four village houses required");
                var duplicates=Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>().Where(s=>s.name=="VillageCampaignNavigation").ToArray();foreach(var old in duplicates.Skip(1))Object.DestroyImmediate(old.gameObject);
            }
            if(path==IslandTravel.TempleScene)
            {
                var boss=Object.FindAnyObjectByType<DesfiadorBoss>();boss.navigation=Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>().First(s=>s.agentTypeID==0);
                if(!boss.templeDoor.GetComponent<CampaignPropMotion>()){var marker=boss.templeDoor.gameObject.AddComponent<CampaignPropMotion>();marker.enabled=false;}
                var yarn=GameObject.Find("Novelo dourado lendário");if(yarn){if(!yarn.GetComponent<CampaignPropMotion>())yarn.AddComponent<CampaignPropMotion>();if(!yarn.GetComponentInChildren<ParticleSystem>())CampaignAssets.Sparks(yarn.transform,Vector3.zero,new Color(1,.75f,.2f));}
            }
            PresentationEnvironment.Culling();EditorSceneManager.SaveScene(scene);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");Camera.main.cullingMask=-1;Camera.main.useOcclusionCulling=false;EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();return "Final presentation applied";
    }
}
