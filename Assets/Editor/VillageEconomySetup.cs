using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HoAndTheBells.World;
using HoAndTheBells.Player;
using HoAndTheBells.Party;
using HoAndTheBells.NPC;
using HoAndTheBells.Combat;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
 public static class VillageEconomySetup
 {
  public static void Install()
  {
   if(Application.isPlaying)throw new Exception("Saia do Play Mode");Directory.CreateDirectory("Temp/EconomyBackup");ConfigurePrices();
   foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene})
   {
    string backup="Temp/EconomyBackup/"+Path.GetFileName(path);if(!File.Exists(backup))File.Copy(path,backup);
    var scene=EditorSceneManager.OpenScene(path);Apply();CampaignVillageRepair.RebuildNavigation();PresentationEnvironment.Culling();EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.BaseScene);
  }
  public static void ConfigurePrices()
  {
   var ids=new[]{"nimbo","mare","faisca","neve","cosmo","lotus"};var prices=new[]{3,3,4,4,5,6};
   foreach(var character in CampaignAssets.Roster()){int index=Array.IndexOf(ids,character.id);character.contractPrice=index<0?0:prices[index];EditorUtility.SetDirty(character);}
  }
  public static void Apply()
  {
   if(SceneManager.GetActiveScene().path==IslandTravel.BaseScene)Merchant();else if(SceneManager.GetActiveScene().path!=IslandTravel.TestScene && SceneManager.GetActiveScene().path!="Assets/Scenes/MainMenu.unity")Barrels();
  }
  private static void Merchant()
  {
   var actor=Object.FindObjectsByType<CatDialogueActor>().First(a=>a.Personality.CatId=="cat-2");
   var merchant=actor.GetComponent<VillageMerchant>();if(merchant)return;
   var house=GameObject.Find("Elevated Village").transform.Find("House02");var bounds=VillagePlacement.HouseBounds(house.gameObject);var dir=Vector3.ProjectOnPlane(VillagePlacement.Square-bounds.center,Vector3.up).normalized;
   var point=BaseIslandSetup.Ground(bounds.center.x+dir.x*(Mathf.Max(bounds.extents.x,bounds.extents.z)+2),bounds.center.z+dir.z*(Mathf.Max(bounds.extents.x,bounds.extents.z)+2));
   var agent=actor.GetComponent<NavMeshAgent>();if(NavMesh.SamplePosition(point,out var nav,3,new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=NavMesh.AllAreas}))point=nav.position;
   actor.transform.SetPositionAndRotation(point,Quaternion.LookRotation(dir));merchant=actor.gameObject.AddComponent<VillageMerchant>();merchant.displayName=actor.Personality.DisplayName;
   foreach(var aim in actor.GetComponentsInChildren<AimInteractionSurface>())aim.target=merchant;
   var right=Vector3.Cross(Vector3.up,dir);var root=new GameObject("Banca de contratos").transform;root.SetParent(actor.transform.parent,true);root.position=point+dir*.7f+right*1.65f;root.rotation=Quaternion.LookRotation(-dir);
   merchant.surface=new GameObject("Pergaminho de contratos").transform;merchant.surface.SetParent(root,false);merchant.surface.localPosition=new Vector3(0,1.45f,-.06f);
   var wood=CampaignAssets.Material("ContractWood",new Color(.34f,.19f,.08f));var board=CampaignAssets.Primitive("Expositor de contratos",PrimitiveType.Cube,root,Vector3.zero,Vector3.one,wood,false);board.transform.localPosition=new Vector3(0,1.45f,0);board.transform.localRotation=Quaternion.identity;board.transform.localScale=new Vector3(2.3f,1.55f,.09f);
   for(int side=-1;side<=1;side+=2){var leg=CampaignAssets.Primitive("Suporte da banca",PrimitiveType.Cube,root,Vector3.zero,Vector3.one,wood,false);leg.transform.localPosition=new Vector3(side, .45f,0);leg.transform.localRotation=Quaternion.identity;leg.transform.localScale=new Vector3(.1f,.9f,.1f);}
   var target=board.AddComponent<BoxCollider>();target.isTrigger=true;board.AddComponent<AimInteractionSurface>().target=merchant;
   merchant.view=new GameObject("Vista dos contratos").transform;merchant.view.SetParent(root,false);merchant.view.localPosition=new Vector3(0,1.45f,-3.15f);merchant.view.rotation=root.rotation;
   var blue=CampaignAssets.Material("MerchantBlue",new Color(.06f,.5f,1),true);var indicator=CampaignAssets.Primitive("Indicador azul do mercador",PrimitiveType.Cube,actor.transform,actor.transform.position+Vector3.up*2.3f,new Vector3(.19f,.28f,.19f),blue,false);indicator.transform.rotation=Quaternion.Euler(0,45,35);merchant.indicator=indicator.transform;
   var light=indicator.AddComponent<Light>();light.color=new Color(.1f,.5f,1);light.intensity=.5f;light.range=2;light.shadows=LightShadows.None;
   var sign=CampaignAssets.Label("CONTRATOS · E",root,root.position+Vector3.up*2.5f,.035f);sign.color=new Color(.35f,.7f,1);sign.transform.rotation=root.rotation;
  }
  private static void Barrels()
  {
   string scene=SceneManager.GetActiveScene().name;var old=GameObject.Find("Barris da campanha");if(old)Object.DestroyImmediate(old);
   var root=new GameObject("Barris da campanha").transform;var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/BreakableBarrel.prefab");if(!prefab)throw new Exception("Barril ausente");
   var ground=Object.FindObjectsByType<MeshCollider>().Where(c=>{string p=AssetDatabase.GetAssetPath(c.sharedMesh);return p.EndsWith("IslandOne.fbx") || p.EndsWith("BonusIsland.fbx") || (p.EndsWith("Coliseum.fbx") && c.GetComponent<Renderer>() && c.GetComponent<Renderer>().sharedMaterial.name.Contains("ArenaSand"));}).ToArray();
   int count=scene=="Temple"?8:16;var random=new System.Random(8831+scene.Length);var points=new List<Vector3>();Physics.SyncTransforms();
   for(int attempt=0;attempt<6000 && points.Count<count;attempt++)
   {
    var surface=ground[random.Next(ground.Length)];var bounds=surface.bounds;var origin=new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,(float)random.NextDouble()),bounds.max.y+5,Mathf.Lerp(bounds.min.z,bounds.max.z,(float)random.NextDouble()));
    if(!surface.Raycast(new Ray(origin,Vector3.down),out var hit,100) || hit.normal.y<.96f)continue;var point=hit.point;
    if(points.Any(p=>Vector3.Distance(p,point)<3) || Object.FindObjectsByType<SafeRecruitmentZone>().Any(s=>s.Contains(point)))continue;
    if(Object.FindObjectsByType<RailPuzzle>().Any(p=>Vector3.Distance(p.transform.position,point)<5) || Object.FindObjectsByType<SlingshotSite>().Any(s=>Vector3.Distance(s.transform.position,point)<5))continue;
    if(Object.FindObjectsByType<YarnAnchor>().Any(a=>Vector3.ProjectOnPlane(point-(a.activationCircle?a.activationCircle.position:a.transform.position+Vector3.ProjectOnPlane(a.transform.position-a.landing.position,Vector3.up).normalized*2.2f),Vector3.up).magnitude<2.3f))continue;
    if(Object.FindObjectsByType<IslandPortalSite>().Any(p=>Vector3.Distance(p.arrival.position,point)<6) || Object.FindObjectsByType<GemPickup>().Any(g=>Vector3.Distance(g.transform.position,point)<3))continue;
    if(scene=="Temple" && (Vector3.ProjectOnPlane(point,Vector3.up).magnitude<21 || Object.FindObjectsByType<BossPullLever>().Any(l=>Vector3.Distance(l.transform.position,point)<3)))continue;
    if(Physics.OverlapBox(point+Vector3.up*.5f,new Vector3(.65f,.4f,.65f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c!=surface && !c.GetComponentInParent<AdventurePlayerMotor>() && !c.GetComponentInParent<CatNpcWander>()))continue;
    var barrel=(GameObject)PrefabUtility.InstantiatePrefab(prefab);barrel.transform.SetParent(root,true);barrel.transform.SetPositionAndRotation(point+Vector3.up*.02f,Quaternion.Euler(0,random.Next(360),0));barrel.GetComponent<BreakableBarrel>().persistentId="campaign-"+scene+"-barrel-"+points.Count.ToString("00");points.Add(point);Physics.SyncTransforms();
   }
   if(points.Count!=count)throw new Exception("Barris posicionados: "+points.Count+"/"+count+" em "+scene);
   CampaignSetup.ConfigureWorld(root);
  }
 }
}
