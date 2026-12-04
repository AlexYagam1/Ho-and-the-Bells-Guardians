using System;
using System.IO;
using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
 public static class BossColiseumSetup
 {
  public const string Art="Assets/Art/BossColiseum";
  static readonly string[] Models={"Coliseum","Cage","Hatch","LeverBase","LeverHandle","BombBarrel"};
  static Material Stone=>CampaignAssets.Material("ColiseumStone",new Color(.34f,.39f,.38f));
  static Material Gold=>CampaignAssets.Material("ColiseumWarningGold",new Color(.92f,.58f,.08f),true);
  static GameObject Model(string name,Transform parent,Vector3 point,bool collision=false)
  {
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/"+name+".fbx");if(!prefab)throw new Exception("Modelo ausente: "+name);
   var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=point;var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.transform.SetParent(go.transform,false);
   if(collision)foreach(var f in go.GetComponentsInChildren<MeshFilter>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
   return go;
  }
  static Color Palette(string name)
  {
   if(name.Contains("ArenaTrim"))return new Color(.56f,.51f,.39f);if(name.Contains("ArenaSand"))return new Color(.55f,.43f,.27f);
   if(name.Contains("IslandEarth"))return new Color(.27f,.13f,.075f);if(name.Contains("IslandGrass"))return new Color(.26f,.43f,.27f);
   if(name.Contains("CageIron"))return new Color(.13f,.19f,.22f);if(name.Contains("BarrelWood"))return new Color(.36f,.16f,.07f);
   if(name.Contains("WarningGold"))return new Color(.92f,.58f,.08f);return new Color(.34f,.39f,.38f);
  }
  static void Import()
  {
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   foreach(var name in Models)
   {
    string path=Art+"/"+name+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
    foreach(var mat in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
     importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),mat.name),CampaignAssets.Material("Coliseum_"+mat.name,Palette(mat.name),mat.name.Contains("WarningGold")));
    importer.SaveAndReimport();
   }
  }
  public static DesfiadorBoss Build(Transform root)
  {
   Import();CampaignAssets.Sequence("boss-intro","O Desfiador",32,new[]{"Desfiador|Três guizos. Nenhum rival. Tudo preso ao meu fio.","Grão|Olha a gaiola no teto… Tem um barril lá dentro!","Ho|As alavancas têm prendedores. Posso puxá-las com a lã!","Grão|Então atraímos ele para o centro. Cuidado com as marcas vermelhas!"});Model("Coliseum",root,Vector3.zero,true);
   var settings=AssetDatabase.LoadAssetAtPath<BossEncounterSettings>(Art+"/Encounter.asset");if(!settings){settings=ScriptableObject.CreateInstance<BossEncounterSettings>();AssetDatabase.CreateAsset(settings,Art+"/Encounter.asset");}
   var go=new GameObject("O Desfiador · três guizos");go.transform.SetParent(root,false);go.transform.position=new Vector3(0,.02f,5);go.transform.rotation=Quaternion.Euler(0,180,0);
   var boss=go.AddComponent<DesfiadorBoss>();boss.settings=settings;boss.arenaCenter=Vector3.zero;boss.enemyPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab");
   var capsule=go.AddComponent<CapsuleCollider>();capsule.center=Vector3.up*2.2f;capsule.height=4.4f;capsule.radius=1.15f;
   var modifier=go.AddComponent<NavMeshModifier>();modifier.ignoreFromBuild=true;
   var agent=go.AddComponent<NavMeshAgent>();agent.agentTypeID=BossAgent();agent.radius=1.3f;agent.height=4.6f;agent.baseOffset=0;agent.speed=settings.speed;agent.angularSpeed=220;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
   var source=boss.enemyPrefab.GetComponent<CatFighter>().appearance;boss.appearance=Object.Instantiate(source,go.transform);boss.appearance.transform.localPosition=Vector3.zero;boss.appearance.transform.localRotation=Quaternion.identity;boss.appearance.transform.localScale*=3.5f;boss.appearance.needle=true;boss.appearance.Apply();
   boss.status=CampaignAssets.Label("O DESFIADOR · 3 GUIZOS",go.transform,go.transform.position+Vector3.up*6,.055f);
   boss.darkMaterial=CampaignAssets.Material("DarkYarn",new Color(.18f,.06f,.25f),true);boss.warningMaterial=CampaignAssets.Material("ColiseumWarningLine",new Color(1,.055f,.02f),true);
   boss.effectMaterial=CampaignAssets.Material("ColiseumThread",new Color(1,.68f,.16f),true);
   boss.telegraph=BossEncounterVisuals.Line("Previsão da agulha e do grito",root,boss.warningMaterial,.14f);
   var fill=go.AddComponent<BossWarningFill>();string fillPath=Art+"/WarningFill.mat";fill.material=AssetDatabase.LoadAssetAtPath<Material>(fillPath);if(!fill.material){fill.material=new Material(Shader.Find("HoAndGrao/BossWarning"));AssetDatabase.CreateAsset(fill.material,fillPath);}fill.material.SetColor("_BaseColor",new Color(1,.035f,.01f,.2f));EditorUtility.SetDirty(fill.material);
   var combat=AssetDatabase.LoadAssetAtPath<CombatSettings>("Assets/Settings/CombatSettings.asset");if(!combat)combat=AssetDatabase.FindAssets("t:CombatSettings").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<CombatSettings>).First();
   boss.gameplay=combat.audioOutput;boss.needleClip=Clip("needle");boss.roarClip=Clip("roar");boss.summonClip=Clip("summon");boss.impactClip=Clip("impact");
   var bells=new GameObject("Três guizos dourados").transform;bells.SetParent(go.transform,false);boss.bells=bells;
   for(int i=0;i<3;i++)
   {
    var bell=CampaignAssets.Primitive("Guizo "+(i+1),PrimitiveType.Sphere,bells,go.transform.position+new Vector3((i-1)*.8f,4.3f,0),Vector3.one*.65f,Gold,false);
    CampaignAssets.Primitive("Fenda do guizo",PrimitiveType.Cube,bell.transform,bell.transform.position+new Vector3(0,-.18f,-.3f),new Vector3(.12f,.04f,.2f),Stone,false);
   }
   var rig=new GameObject("Gaiola e barril central").transform;rig.SetParent(root,false);var dispenser=rig.gameObject.AddComponent<BossBombDispenser>();dispenser.boss=boss;boss.dispenser=dispenser;dispenser.effectMaterial=boss.effectMaterial;dispenser.gameplay=combat.audioOutput;
   Model("Cage",rig,new Vector3(0,10,0));dispenser.hatch=Model("Hatch",rig,new Vector3(0,10,0)).transform;dispenser.barrel=Model("BombBarrel",rig,new Vector3(0,10.3f,0)).transform;
   dispenser.releaseClip=Clip("release");dispenser.fuseClip=Clip("fuse");dispenser.explosionClip=Clip("explosion");dispenser.readyClip=Clip("ready");
   for(int i=0;i<4;i++)
   {
    float a=(45+i*90)*Mathf.Deg2Rad;var p=new Vector3(Mathf.Sin(a)*20,0,Mathf.Cos(a)*20);
    var leverRoot=new GameObject("Alavanca de lã "+(i+1)).transform;leverRoot.SetParent(root,false);leverRoot.position=p;leverRoot.rotation=Quaternion.LookRotation(p.normalized);
    Model("LeverBase",leverRoot,Vector3.zero,true);
    var lever=leverRoot.gameObject.AddComponent<BossPullLever>();lever.dispenser=dispenser;var pivot=new GameObject("Eixo da alavanca").transform;pivot.SetParent(leverRoot,false);pivot.localPosition=new Vector3(0,1.3f,-.95f);Model("LeverHandle",pivot,Vector3.zero);lever.handle=pivot;
    var target=new GameObject("Prendedor · alvo de lã");target.transform.SetParent(pivot,false);target.transform.localPosition=new Vector3(0,.7f,-.1f);target.AddComponent<SphereCollider>().radius=.3f;
    var indicator=CampaignAssets.Primitive("Recarga da gaiola",PrimitiveType.Sphere,leverRoot,p+Vector3.up*3.8f,Vector3.one*.3f,Gold,false);lever.indicator=indicator.GetComponent<Renderer>();
   }
   var exit=new GameObject("Entrada do novelo").transform;exit.SetParent(root,false);exit.position=new Vector3(0,0,24.8f);
   boss.templeDoor=CampaignAssets.Primitive("Porta dos três guizos",PrimitiveType.Cube,exit,exit.position+Vector3.up*3.5f,new Vector3(8,7,.5f),CampaignAssets.Material("Coliseum_CageIron",new Color(.13f,.19f,.22f))).transform;
   for(int i=0;i<3;i++){var seal=CampaignAssets.Primitive("Selo de guizo "+i,PrimitiveType.Sphere,boss.templeDoor,boss.templeDoor.position+new Vector3((i-1)*2,0,-.35f),new Vector3(.8f,.8f,.2f),Gold,false);seal.transform.localScale=new Vector3(.1f,.8f/7,.4f);}
   CampaignAssets.Primitive("Arco do templo",PrimitiveType.Cube,exit,exit.position+Vector3.up*7.5f,new Vector3(10,1,2),Stone);
   var yarn=CampaignAssets.Primitive("Novelo dourado lendário",PrimitiveType.Sphere,exit,exit.position+new Vector3(0,2,4),Vector3.one*1.4f,Gold,false);var light=yarn.AddComponent<Light>();light.color=new Color(1,.7f,.2f);light.intensity=3;light.range=10;
   boss.entranceGate=CampaignAssets.Primitive("Portão do coliseu",PrimitiveType.Cube,root,new Vector3(0,3.5f,-24.8f),new Vector3(8,7,.5f),Stone).transform;boss.entranceGate.gameObject.SetActive(false);
   foreach(var gate in new[]{boss.entranceGate,boss.templeDoor}){gate.gameObject.AddComponent<BossMovingPart>();gate.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;}
   return boss;
  }
  static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"/"+name+".wav");
  static int BossAgent()
  {
   for(int i=0;i<NavMesh.GetSettingsCount();i++){var s=NavMesh.GetSettingsByIndex(i);if(NavMesh.GetSettingsNameFromID(s.agentTypeID)=="Desfiador")return s.agentTypeID;}
   var settings=NavMesh.CreateSettings();settings.agentRadius=1.3f;settings.agentHeight=4.6f;settings.agentClimb=.35f;settings.agentSlope=35;var asset=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
   var list=asset.FindProperty("m_Settings");var names=asset.FindProperty("m_SettingNames");
   for(int i=0;i<list.arraySize;i++){var item=list.GetArrayElementAtIndex(i);if(item.FindPropertyRelative("agentTypeID").intValue!=settings.agentTypeID)continue;item.FindPropertyRelative("agentRadius").floatValue=1.3f;item.FindPropertyRelative("agentHeight").floatValue=4.6f;item.FindPropertyRelative("agentClimb").floatValue=.35f;item.FindPropertyRelative("agentSlope").floatValue=35;names.GetArrayElementAtIndex(i).stringValue="Desfiador";}
   asset.ApplyModifiedPropertiesWithoutUndo();return settings.agentTypeID;
  }
  public static void Complete(DesfiadorBoss boss)
  {
   var chapter=Object.FindAnyObjectByType<CampaignScene>();chapter.stage.position=new Vector3(0,0,2);
   var staging=chapter.GetComponent<NarrativeStaging>();if(staging){staging.templeSite.SetPositionAndRotation(new Vector3(0,0,-4),Quaternion.identity);staging.overview.position=new Vector3(-20,22,-20);staging.overview.LookAt(new Vector3(0,5,0));}BaltazarSetup.ConfigureStaging(chapter);
   var safety=Object.FindAnyObjectByType<SafeRecruitmentZone>();safety.bookOnly=true;
   // No moving character or door can carve an accidental permanent hole into either bake.
   boss.gameObject.SetActive(false);var door=boss.templeDoor.GetComponent<Collider>();door.enabled=false;
   foreach(var s in Object.FindObjectsByType<NavMeshSurface>())if(s.name=="TempleNavigation")
   {
    var previous=s.navMeshData;s.BuildNavMesh();EditorUtility.CopySerialized(s.navMeshData,previous);s.navMeshData=previous;EditorUtility.SetDirty(previous);
   }
   var surface=new GameObject("DesfiadorNavigation").AddComponent<NavMeshSurface>();surface.agentTypeID=BossAgent();surface.collectObjects=CollectObjects.All;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.15f;
   var player=Object.FindAnyObjectByType<AdventurePlayerMotor>();player.gameObject.SetActive(false);surface.BuildNavMesh();player.gameObject.SetActive(true);
   var nav=AssetDatabase.LoadAssetAtPath<NavMeshData>(Art+"/BossNavigation.asset");if(nav){EditorUtility.CopySerialized(surface.navMeshData,nav);surface.navMeshData=nav;EditorUtility.SetDirty(nav);}else AssetDatabase.CreateAsset(surface.navMeshData,Art+"/BossNavigation.asset");boss.navigation=surface;
   boss.gameObject.SetActive(true);door.enabled=true;
   // Generated moving parts must never enter baked occluder data.
   foreach(var r in Object.FindObjectsByType<MeshRenderer>())if(r.GetComponentInParent<BossBombDispenser>() || r.GetComponentInParent<BossPullLever>() || r.transform==boss.templeDoor || r.transform==boss.entranceGate)
    GameObjectUtility.SetStaticEditorFlags(r.gameObject,0);
   EditorUtility.SetDirty(boss);EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
 }
}
