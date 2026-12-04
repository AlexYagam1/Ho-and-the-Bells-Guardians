using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using HoAndTheBells.World;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
 public static class CampaignPolishSetup
 {
  private static Transform Marker(string name,Transform parent,Vector3 point,Vector3 target)
  {var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=point;t.LookAt(target);return t;}
  public static void Install()
  {
   if(Application.isPlaying)throw new Exception("Saia do Play Mode");
   Directory.CreateDirectory("Temp/PolishBackup");
   foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene,"Assets/Scenes/MainMenu.unity"})
   {
    string backup="Temp/PolishBackup/"+Path.GetFileName(path);if(!File.Exists(backup))File.Copy(path,backup);
    var scene=EditorSceneManager.OpenScene(path);Apply();
    if(path==IslandTravel.BaseScene)CampaignVillageRepair.RebuildNavigation();
    else foreach(var surface in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>()){var previous=surface.navMeshData;string navPath=previous?AssetDatabase.GetAssetPath(previous):"";surface.BuildNavMesh();if(previous && !string.IsNullOrEmpty(navPath)){EditorUtility.CopySerialized(surface.navMeshData,previous);previous.name=Path.GetFileNameWithoutExtension(navPath);surface.navMeshData=previous;EditorUtility.SetDirty(previous);}}
    EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.BaseScene);
  }
  public static void Apply()
  {
   foreach(var safe in Object.FindObjectsByType<SafeRecruitmentZone>())Boundary(safe);
   var scene=SceneManager.GetActiveScene();var campaign=Object.FindAnyObjectByType<CampaignScene>();var book=Object.FindAnyObjectByType<CampaignBook>();
   if(book)ScaleBook(book);
   if(scene.path==IslandTravel.BaseScene)
   {
    if(book)Board(book);var mentor=Object.FindAnyObjectByType<TutorialMentor>();if(mentor)Tutorial(mentor);
   }
   if(campaign && !campaign.menu)Stage(campaign);
   if(scene.path==IslandTravel.BaseScene)BaltazarSetup.Village();
   foreach(var gem in Object.FindObjectsByType<GemPickup>())
   {
    foreach(var f in gem.GetComponentsInChildren<MeshFilter>())if(f.name=="Pedestal"){foreach(var old in f.GetComponents<Collider>())Object.DestroyImmediate(old);f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;}
    var hits=Physics.RaycastAll(gem.transform.position+Vector3.up*2,Vector3.down,30).Where(h=>!h.collider.transform.IsChildOf(gem.transform) && h.normal.y>.8f).OrderBy(h=>h.distance).ToArray();
    if(hits.Length>0)gem.transform.position=hits[0].point;
   }
   var environment=Object.FindObjectsByType<VoidIsland>().FirstOrDefault();
   if(environment)foreach(var root in scene.GetRootGameObjects())if(!root.GetComponent<PartyController>())CampaignSetup.ConfigureWorld(root.transform);
   VillageEconomySetup.ConfigurePrices();VillageEconomySetup.Apply();ImpactTraversalSetup.Apply();PresentationEnvironment.Culling();
  }
  private static void ScaleBook(CampaignBook book)
  {
   if(book.GetComponent<PolishMarker>())return;
   book.gameObject.AddComponent<PolishMarker>();book.transform.localScale*=.55f;
   // All interaction surfaces and the top camera belong to this root and scale together.
   foreach(var sign in book.GetComponentsInChildren<TextMesh>())sign.gameObject.SetActive(false);
  }
  private static void Boundary(SafeRecruitmentZone zone)
  {
   // The old console was a solid coloured placeholder, not a usable prop.
   if(zone.console && !zone.boardSurface){foreach(var r in zone.console.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var c in zone.console.GetComponentsInChildren<Collider>())c.enabled=false;}
   zone.bookOnly=true;
   var old=zone.transform.Find("Limite acolhedor");if(old)Object.DestroyImmediate(old.gameObject);
   var go=new GameObject("Limite acolhedor",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(zone.transform,false);
   var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();int n=96;
   // Rounded rectangular contour remains inside the healing bounds.
   for(int i=0;i<=n;i++)
   {
    float a=i*2*Mathf.PI/n;float x=Mathf.Sign(Mathf.Cos(a))*Mathf.Pow(Mathf.Abs(Mathf.Cos(a)),.35f)*zone.size.x*.49f;
    float z=Mathf.Sign(Mathf.Sin(a))*Mathf.Pow(Mathf.Abs(Mathf.Sin(a)),.35f)*zone.size.z*.49f;
    var p=zone.transform.TransformPoint(new Vector3(x,0,z));float y=-zone.size.y*.5f;
    var hits=Physics.RaycastAll(p+Vector3.up*30,Vector3.down,80,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.GetComponentInParent<Combat.CombatTarget>()).OrderBy(h=>h.distance).ToArray();
    if(hits.Length>0)y=zone.transform.InverseTransformPoint(hits[0].point).y+.02f;
    vertices.Add(new Vector3(x,y,z));vertices.Add(new Vector3(x,y+1.6f,z));uv.Add(new Vector2((float)i/n,0));uv.Add(new Vector2((float)i/n,1));
    if(i<n){int k=i*2;triangles.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}
   }
   var mesh=new Mesh{name="Limite seguro"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
   string path;
   // Stable path per scene/zone position.
   path=CampaignAssets.Root+"/Boundary_"+SceneManager.GetActiveScene().name+"_"+Mathf.RoundToInt(zone.transform.position.x)+"_"+Mathf.RoundToInt(zone.transform.position.z)+".asset";
   var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
   mesh.name=Path.GetFileNameWithoutExtension(path);EditorUtility.SetDirty(mesh);go.GetComponent<MeshFilter>().sharedMesh=mesh;
   string materialPath=CampaignAssets.Root+"/SafeBoundary.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);if(!mat){mat=new Material(Shader.Find("HoAndGrao/SafeBoundary"));AssetDatabase.CreateAsset(mat,materialPath);}mat.SetColor("_BaseColor",new Color(.25f,.82f,.7f,.48f));go.GetComponent<Renderer>().sharedMaterial=mat;
   var effect=zone.GetComponent<SafeBoundary>();if(!effect)effect=zone.gameObject.AddComponent<SafeBoundary>();effect.wall=go.GetComponent<Renderer>();zone.boundary=effect;
  }
  private static void Board(CampaignBook book)
  {
   var safe=book.recruitment?book.recruitment:Object.FindAnyObjectByType<SafeRecruitmentZone>();if(!safe)return;
   var parent=book.transform.parent;var previous=parent.Find("Quadro da equipe");if(previous)Object.DestroyImmediate(previous.gameObject);
   var root=new GameObject("Quadro da equipe").transform;root.SetParent(parent,true);root.position=BaseIslandSetup.Ground(book.transform.position.x+3.6f,book.transform.position.z);
   var model=(GameObject)PrefabUtility.InstantiatePrefab(CampaignAssets.Asset<GameObject>("PartyBoard.fbx"));model.transform.SetParent(root,false);
   var importer=(ModelImporter)AssetImporter.GetAtPath(CampaignAssets.Root+"/PartyBoard.fbx");importer.isReadable=true;
   foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
   {var renderer=filter.GetComponent<Renderer>();var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
   var surface=Marker("Cartazes no quadro",root,root.position+new Vector3(0,1.5f,-.14f),root.position+new Vector3(0,1.5f,-2));
   // Canvas forward points into the board; its visible front faces the viewer at -Z.
   surface.rotation=Quaternion.identity;
   safe.boardSurface=surface;safe.bookOnly=false;safe.console=root;
   var target=root.gameObject.AddComponent<BoxCollider>();target.isTrigger=true;target.center=new Vector3(0,1.2f,-.17f);target.size=new Vector3(2.8f,2.2f,.08f);root.gameObject.AddComponent<AimInteractionSurface>().target=safe;
   safe.camera.transform.SetPositionAndRotation(root.position+new Vector3(0,1.5f,-4.1f),Quaternion.identity);safe.camera.Lens.FieldOfView=42;
   // Rect bounds must include the accessible board and retain the existing healing centre.
   if(safe.previewRoots!=null)foreach(var t in safe.previewRoots)if(t)t.gameObject.SetActive(false);
  }
  private static void Masonry(Transform wall)
  {
   if(wall.Find("Acabamento de alvenaria"))return;var root=new GameObject("Acabamento de alvenaria").transform;root.SetParent(wall,false);
   var material=CampaignAssets.Material("WarmStone",new Color(.5f,.45f,.36f));
   // Thin raised joints make the full solid practice wall legible from either side.
   for(int side=-1;side<=1;side+=2)for(int row=0;row<5;row++)
   {
    var line=CampaignAssets.Primitive("Junta horizontal",PrimitiveType.Cube,root,Vector3.zero,Vector3.one,material,false);line.transform.localPosition=new Vector3(0,-.4f+row*.2f,side*.505f);line.transform.localScale=new Vector3(1.01f,.012f,.012f);
    for(int col=0;col<4;col++){var joint=CampaignAssets.Primitive("Junta vertical",PrimitiveType.Cube,root,Vector3.zero,Vector3.one,material,false);joint.transform.localPosition=new Vector3(-.375f+col*.25f+(row%2)*.1f,-.3f+row*.2f,side*.505f);joint.transform.localScale=new Vector3(.012f,.19f,.012f);}
   }
   wall.name="Parede de alvenaria · Linho";
  }
  private static void Tutorial(TutorialMentor mentor)
  {
   var parent=mentor.transform.parent;foreach(var t in parent.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Painel de prática") || t.name.StartsWith("Patamar de impulso")).ToArray())Masonry(t);
   if(!parent.Find("Patamar de pouso de Linho")){var floor=BaseIslandSetup.Ground(58,16);float top=.2f,bottom=floor.y-2.5f;var platform=CampaignAssets.Primitive("Patamar de pouso de Linho",PrimitiveType.Cylinder,parent,new Vector3(58,(top+bottom)*.5f,16),new Vector3(7,(top-bottom)*.5f,7),CampaignAssets.Material("WarmStone",new Color(.5f,.45f,.36f)));Object.DestroyImmediate(platform.GetComponent<Collider>());platform.AddComponent<MeshCollider>().sharedMesh=platform.GetComponent<MeshFilter>().sharedMesh;}
   if(mentor.trainingSlingshot)return;
   var capsule=Object.FindAnyObjectByType<AdventurePlayerMotor>().GetComponent<CharacterController>();
   // Launch east across clear lower terrain; both ends have an ordinary walking return.
   var p=BaseIslandSetup.Ground(48,16);mentor.trainingSlingshot=LevelOneActors.Sling(parent,p,Quaternion.Euler(0,90,0),capsule);mentor.trainingSlingshot.name="Estilingue de Linho";
   mentor.slingStart=Marker("Início da lição de estilingue",parent,mentor.trainingSlingshot.approach.position+Vector3.left*.7f,p+Vector3.right*20);
   mentor.slingStation=Marker("Linho junto ao estilingue",parent,BaseIslandSetup.Ground(45,19),p);
   var dest=BaseIslandSetup.Ground(64,16);CampaignAssets.Label("POUSO DE PRÁTICA",parent,dest+Vector3.up*.05f,.04f).transform.rotation=Quaternion.Euler(90,0,0);
  }
  private static void Stage(CampaignScene campaign)
  {
   var staging=campaign.GetComponent<NarrativeStaging>();if(staging)Object.DestroyImmediate(staging);staging=campaign.gameObject.AddComponent<NarrativeStaging>();
   foreach(Transform child in campaign.transform.Cast<Transform>().Where(t=>new[]{"Conversa na oficina","Partida dos irmãos","Celebração","Conversa na joia","Diante do templo","Panorâmica alta","Aproximação dos mecanismos"}.Contains(t.name)).ToArray())Object.DestroyImmediate(child.gameObject);
   var origin=campaign.stage?campaign.stage.position:campaign.arrival.position;
   if(campaign.stage && !campaign.stage.Find("Seu Bento")){var source=campaign.stage.GetComponentsInChildren<CatAppearance>(true).LastOrDefault();if(source){var copy=Object.Instantiate(source,campaign.stage);copy.name="Seu Bento";copy.transform.localScale=source.transform.localScale;}}
   var book=Object.FindAnyObjectByType<CampaignBook>();var workshop=book?BaseIslandSetup.Ground(book.transform.position.x-3,book.transform.position.z-1):origin;
   if(campaign.stage && !campaign.stage.Find("Desfiador"))
   {
    var boss=Object.FindAnyObjectByType<HoAndTheBells.Combat.DesfiadorBoss>();var source=boss?boss.appearance:campaign.stage.GetComponentsInChildren<CatAppearance>(true).FirstOrDefault();
    if(source){var giant=Object.Instantiate(source,campaign.stage);giant.name="Desfiador";if(!boss){giant.transform.localScale*=3.5f;giant.needle=true;giant.palette=CampaignAssets.Asset<PartyCharacter>("grao.asset").palette;giant.personality=null;giant.Apply();}
    for(int i=0;i<3;i++){var bell=CampaignAssets.Primitive("Guizo da história",PrimitiveType.Sphere,campaign.stage,origin+new Vector3((i-1)*.6f,3.7f,3.5f),Vector3.one*.35f,CampaignAssets.Material("GoldenThread",new Color(1,.65f,.08f),true),false);bell.transform.SetParent(giant.transform,true);}}
   }
   staging.workshop=Marker("Conversa na oficina",campaign.transform,workshop,workshop+Vector3.forward);
   staging.departureSite=Marker("Partida dos irmãos",campaign.transform,origin+Vector3.right*2,origin+Vector3.right*2+Vector3.forward);
   staging.celebration=Marker("Celebração",campaign.transform,origin,origin+Vector3.forward);
   var gem=Object.FindAnyObjectByType<GemPickup>();staging.gemSite=Marker("Conversa na joia",campaign.transform,gem?gem.transform.position+Vector3.back*2:origin,gem?gem.transform.position:origin+Vector3.forward);
   staging.templeSite=Marker("Diante do templo",campaign.transform,origin,origin+Vector3.forward);if(SceneManager.GetActiveScene().path==IslandTravel.TempleScene)staging.templeSite.rotation=Quaternion.Euler(0,180,0);
   var puzzle=Object.FindObjectsByType<RailPuzzle>().FirstOrDefault();var interest=puzzle?puzzle.transform.position:origin;
   staging.overview=Marker("Panorâmica alta",campaign.transform,origin+new Vector3(-18,32,-24),interest);
   staging.puzzleView=Marker("Aproximação dos mecanismos",campaign.transform,interest+new Vector3(10,9,-14),interest);
   if(campaign.stage)
   {
    var scarf=campaign.stage.Find("Cachecol dourado");if(scarf)Object.DestroyImmediate(scarf.gameObject);
    var table=campaign.stage.Find("Mesa de tricô");if(!table){var wood=CampaignAssets.Material("WorkshopWood",new Color(.33f,.18f,.09f));CampaignAssets.Primitive("Mesa de tricô",PrimitiveType.Cube,campaign.stage,origin+new Vector3(0,.6f,1.4f),new Vector3(1.8f,.08f,.85f),wood,false);for(int i=0;i<4;i++)CampaignAssets.Primitive("Pé da mesa",PrimitiveType.Cylinder,campaign.stage,origin+new Vector3(i%2==0?-.7f:.7f,.28f,i<2?1.1f:1.7f),new Vector3(.08f,.28f,.08f),wood,false);}
    var existingCloth=campaign.stage.Find("Tecido do cachecol");if(existingCloth)existingCloth.localPosition=new Vector3(0,.66f,1.4f);var yarn=campaign.stage.Find("Novelo de trabalho");if(yarn)yarn.localPosition=new Vector3(.6f,.78f,1.4f);
    var gold=campaign.stage.Find("Tecido do cachecol");if(!gold)
    {
     var cloth=CampaignAssets.Primitive("Tecido do cachecol",PrimitiveType.Cube,campaign.stage,origin+new Vector3(0,.66f,1.4f),new Vector3(.45f,.035f,.6f),CampaignAssets.Material("ScarfFabric",new Color(.55f,.27f,.3f)),false);
     for(int i=0;i<8;i++)CampaignAssets.Primitive("Franja de lã",PrimitiveType.Cylinder,cloth.transform,cloth.transform.position+new Vector3((i-3.5f)*.05f,0,-.36f),new Vector3(.018f,.07f,.018f),CampaignAssets.Material("ScarfFabric",new Color(.55f,.27f,.3f)),false).transform.rotation=Quaternion.Euler(90,0,0);
     CampaignAssets.Primitive("Novelo de trabalho",PrimitiveType.Sphere,campaign.stage,origin+new Vector3(.6f,.78f,1.4f),Vector3.one*.3f,CampaignAssets.Material("ScarfFabric",new Color(.55f,.27f,.3f)),false);
    }
   }
   BaltazarSetup.ConfigureStaging(campaign);
  }
 }
}
