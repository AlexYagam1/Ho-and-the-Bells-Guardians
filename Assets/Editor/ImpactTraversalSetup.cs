using System;
using System.IO;
using System.Linq;
using HoAndTheBells.World;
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
 public static class ImpactTraversalSetup
 {
  public static void Install()
  {
   if(Application.isPlaying)throw new Exception("Saia do Play Mode");Directory.CreateDirectory("Temp/ImpactBackup");
   foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene}){var dest="Temp/ImpactBackup/"+Path.GetFileName(path);if(!File.Exists(dest))File.Copy(path,dest);}
   CampaignAssets.Sequence("emerald","O último fio",18,new[]{"Ho|A esmeralda… O último fio do caminho.","Grão|Então chegamos juntos até aqui. Vamos terminar juntos.","Ho|O templo dos guizos está esperando."});
   CampaignLevels.Ruins();
   foreach(var path in new[]{IslandTravel.BaseScene,IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene})
   {var scene=EditorSceneManager.OpenScene(path);Apply();CampaignVillageRepair.RebuildNavigation();PresentationEnvironment.Culling();EditorSceneManager.SaveScene(scene);}
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.BaseScene);
  }
  private static Transform Marker(string name,Transform parent,Vector3 point)
  {var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=point;return t;}
  public static void Apply()
  {
   foreach(var text in Object.FindObjectsByType<TextMesh>())text.text=text.text.Replace("GATO COM AGULHA","GATO TRICOTEIRO");
   var campaign=Object.FindAnyObjectByType<CampaignScene>();if(campaign)campaign.emerald=CampaignAssets.Asset<NarrativeSequence>("emerald.asset");
   if(SceneManager.GetActiveScene().path==IslandTravel.BaseScene)Village();
   foreach(var anchor in Object.FindObjectsByType<YarnAnchor>())
   {
    if(SceneManager.GetActiveScene().path==IslandTravel.LevelTwoScene && anchor.activationCircle)continue;
    var p=anchor.transform.position;var direction=Vector3.ProjectOnPlane(p-anchor.landing.position,Vector3.up).normalized;if(direction.sqrMagnitude<.1f)direction=Vector3.forward;Vector3 location;
    if(SceneManager.GetActiveScene().path==IslandTravel.BaseScene)location=BaseIslandSetup.Ground(p.x+direction.x*2.2f,p.z+direction.z*2.2f);
    else if(SlingshotTrajectory.Ground(p+direction*2.2f+Vector3.up*10,60,anchor.transform,out var hit))location=hit.point;else continue;
    if(!anchor.activationCircle)anchor.activationCircle=Marker("Círculo amarelo · Utilitário",anchor.transform.parent,location);else anchor.activationCircle.position=location;
    var mentor=Object.FindAnyObjectByType<TutorialMentor>();if(mentor && mentor.anchor==anchor){mentor.playerStarts[8].position=location+Vector3.up*.03f;mentor.stations[8].position=BaseIslandSetup.Ground(location.x-2.3f,location.z);}

   }
  }
  private static void Village()
  {
   var book=Object.FindAnyObjectByType<CampaignBook>();if(book){book.transform.rotation=Quaternion.Euler(0,180,0);var mentor=Object.FindAnyObjectByType<TutorialMentor>();if(mentor){mentor.playerStarts[9].position=BaseIslandSetup.Ground(book.transform.position.x,book.transform.position.z+1.4f)+Vector3.up*.03f;mentor.playerStarts[9].rotation=Quaternion.Euler(0,180,0);mentor.stations[9].position=BaseIslandSetup.Ground(book.transform.position.x-3,book.transform.position.z+1.4f);}}
   var safe=Object.FindAnyObjectByType<SafeRecruitmentZone>();if(safe && safe.boardSurface){var board=safe.console;board.rotation=Quaternion.Euler(0,180,0);safe.camera.transform.position=safe.boardSurface.position+Vector3.forward*4.1f;safe.camera.transform.LookAt(safe.boardSurface.position);}
   var staging=Object.FindAnyObjectByType<NarrativeStaging>();if(staging && staging.celebration){staging.celebration.position=BaseIslandSetup.Ground(8,-72);staging.celebration.rotation=Quaternion.identity;}
  }
  public static void SupportPuzzle(RailPuzzle puzzle)
  {
   var material=CampaignAssets.Material("MechanismFoundation",new Color(.43f,.39f,.3f));var root=puzzle.transform;var slab=CampaignAssets.Primitive("Fundação do mecanismo",PrimitiveType.Cube,root,root.position+root.forward*puzzle.travel*.5f-Vector3.up*.13f,new Vector3(1.8f,.2f,puzzle.travel+2),material);slab.transform.rotation=root.rotation;
   var end=root.Find("Encaixe final");if(end)end.localPosition=new Vector3(0,.03f,puzzle.travel);
  }
  public static YarnAnchor RuinsLift(Transform parent,float x,float z,float bottom,float top,Vector3 circle,Vector3 destination,RailPuzzle[] puzzles)
  {
   var stone=CampaignAssets.Material("RuinsStone",new Color(.32f,.4f,.39f));
   CampaignAssets.Primitive("Maciço da subida vertical",PrimitiveType.Cube,parent,new Vector3(x,(bottom-1+top)*.5f,z),new Vector3(8,top-bottom+1,2),stone);
   CampaignAssets.Primitive("Borda saliente do patamar",PrimitiveType.Cube,parent,new Vector3(x,top-.2f,z),new Vector3(10,.4f,3.4f),stone);
   var anchor=CampaignSetup.Anchor(parent,new Vector3(x,bottom+2.3f,z-1.15f),destination);anchor.requiredPuzzles=puzzles;anchor.activationCircle=Marker("Círculo amarelo · Utilitário",parent,circle);
   CampaignAssets.Label(puzzles.Length>0?"Dois contrapesos despertam este brilho":"Subida do utilitário",parent,new Vector3(x,bottom+3,z-1.3f),.035f);
   return anchor;
  }
 }
}
