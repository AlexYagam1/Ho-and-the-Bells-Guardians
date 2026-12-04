using System;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Combat;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
 public static class BaltazarSetup
 {
  public static CatPersonality Identity=>CampaignAssets.Asset<CatPersonality>("Baltazar.asset");
  public static void Definitions()
  {
   var identity=Identity;bool created=!identity;
   if(created){identity=ScriptableObject.CreateInstance<CatPersonality>();AssetDatabase.CreateAsset(identity,CampaignAssets.Root+"/Baltazar.asset");}
   var data=new SerializedObject(identity);data.FindProperty("catId").stringValue="baltazar";
   if(created || string.IsNullOrWhiteSpace(identity.DisplayName))data.FindProperty("displayName").stringValue="Baltazar";
   data.FindProperty("palette").objectReferenceValue=CampaignAssets.Asset<HoAndTheBells.Party.PartyCharacter>("grao.asset").palette;
   var blocks=data.FindProperty("instructions");blocks.arraySize=1;var welcome=blocks.GetArrayElementAtIndex(0);welcome.FindPropertyRelative("id").stringValue="welcome";welcome.FindPropertyRelative("initiallyAvailable").boolValue=true;
   var lines=welcome.FindPropertyRelative("lines");string[] intro={"Eu sou Baltazar. Ainda estou me acostumando a ouvir meu nome sem medo na voz dos outros.","Fazia guizos para reunir os gatos. Quando tentei guardar tudo só para mim, esqueci de cuidar de quem estava por perto.","Obrigado por me trazerem de volta. Estas patas grandes ainda podem fazer coisas delicadas."};lines.arraySize=intro.Length;for(int i=0;i<intro.Length;i++)lines.GetArrayElementAtIndex(i).stringValue=intro[i];
   var random=data.FindProperty("randomLines");string[] repeat={"Estou consertando os guizos da vila. Agora eles vão chamar para a festa, não para a luta.","Ho me mostrou como deixar o ponto mais leve. Não é força que mantém um fio inteiro.","Grão disse que posso ajudar com o cachecol… desde que eu não use a agulha do tamanho da casa.","Ainda tenho muito a reparar. Mas hoje eu já consegui descansar e ouvir meus vizinhos."};random.arraySize=repeat.Length;for(int i=0;i<repeat.Length;i++)random.GetArrayElementAtIndex(i).stringValue=repeat[i];data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(identity);
   CampaignAssets.Sequence("ending","O cachecol perfeito",60,new[]{"Ho|Você ainda não nos disse seu nome.","Baltazar|Baltazar. Eu fazia guizos para reunir os gatos… Depois esqueci por que eles precisavam tocar.","Grão|Então chegou na hora certa. Estamos precisando de mais um par de patas.","Baltazar|Posso ajudar com o cachecol? Quero voltar a fazer coisas que aproximem os outros.","Ho|Pensei que o fio perfeito faria o presente perfeito.","Lia|Você voltou com uma história. E trouxe todo mundo com você.","Grão|Ótimo. Agora alguém me ensina a tricotar sem furar o sofá?","Ho|Este cachecol tem um pedaço de cada um de nós.","Todos|Ho & Grão e os Guardiões dos Guizos · Obrigado por jogar!"});
   var ending=CampaignAssets.Asset<NarrativeSequence>("ending.asset");for(int i=0;i<ending.lines.Length;i++)if(ending.lines[i].speaker=="Baltazar")ending.lines[i].actorId="Desfiador";EditorUtility.SetDirty(ending);
  }
  [MenuItem("Ho & Grão/Campanha/Baltazar e encenação da arena")]
  public static void Install()
  {
   if(Application.isPlaying)throw new Exception("Saia do Play Mode");Definitions();
   foreach(var path in new[]{IslandTravel.TempleScene,IslandTravel.BaseScene})
   {
    var scene=EditorSceneManager.OpenScene(path);var c=Object.FindAnyObjectByType<CampaignScene>();ConfigureStaging(c);
    if(path==IslandTravel.BaseScene)Village();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }
   AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(IslandTravel.TempleScene);
  }
  public static void ConfigureStaging(CampaignScene campaign)
  {
   if(!campaign)return;campaign.redeemedBoss=Identity;var staging=campaign.GetComponent<NarrativeStaging>();if(!staging)return;
   if(SceneManager.GetActiveScene().path!=IslandTravel.TempleScene)return;
   var root=campaign.transform.Find("Encenação · piso da arena");if(!root){root=new GameObject("Encenação · piso da arena").transform;root.SetParent(campaign.transform,false);}root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   string[] ids={"Ho","Grão","Desfiador"};Vector3[] points={new Vector3(-2,.02f,-4),new Vector3(2,.02f,-4),new Vector3(0,.02f,3)};
   staging.templeActors=new NarrativeActorMark[3];
   for(int i=0;i<3;i++)
   {
    var marker=root.Find(ids[i]);if(!marker){marker=new GameObject(ids[i]).transform;marker.SetParent(root,false);}marker.position=points[i];marker.rotation=Quaternion.LookRotation(i==2?Vector3.back:Vector3.forward);
    var mark=marker.GetComponent<NarrativeActorMark>();if(!mark)mark=marker.gameObject.AddComponent<NarrativeActorMark>();mark.actorId=ids[i];staging.templeActors[i]=mark;
   }
   staging.templeSite.SetPositionAndRotation(new Vector3(0,0,-.5f),Quaternion.identity);EditorUtility.SetDirty(staging);
  }
  public static void Village()
  {
   if(SceneManager.GetActiveScene().path!=IslandTravel.BaseScene || !Identity)return;
   var campaign=Object.FindAnyObjectByType<CampaignScene>();campaign.redeemedBoss=Identity;
   var existing=Object.FindObjectsByType<BaltazarResident>(FindObjectsInactive.Include).FirstOrDefault();if(existing)return;
   Vector3 floor=BaseIslandSetup.Ground(-8,-86);var holder=new GameObject("Baltazar · morador redimido");
   var gate=holder.AddComponent<BaltazarResident>();var go=new GameObject("Baltazar");go.transform.SetParent(holder.transform,false);go.transform.position=floor;go.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(VillagePlacement.Square-floor,Vector3.up));
   gate.resident=go;var agent=go.AddComponent<NavMeshAgent>();agent.agentTypeID=0;agent.radius=1.15f;agent.height=4.5f;agent.speed=0;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
   var actor=go.AddComponent<CatDialogueActor>();var data=new SerializedObject(actor);data.FindProperty("personality").objectReferenceValue=Identity;data.FindProperty("headOffset").vector3Value=Vector3.up*3.5f;data.ApplyModifiedPropertiesWithoutUndo();
   var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab").GetComponent<CatFighter>().appearance;
   var look=Object.Instantiate(source,go.transform);look.transform.localPosition=Vector3.zero;look.transform.localRotation=Quaternion.identity;look.transform.localScale*=3.5f;look.model=0;look.needle=true;look.personality=Identity;look.Apply();gate.appearance=look;
   foreach(var r in look.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Agulha")r.gameObject.SetActive(false);
   var body=go.AddComponent<CapsuleCollider>();body.radius=1.15f;body.height=4.5f;body.center=Vector3.up*2.25f;
   go.GetComponent<CatNpcWander>().Configure(look.GetComponent<Animator>(),look.transform,Array.Empty<Transform>(),Array.Empty<CatStairRoute>(),12);
   var modifier=go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();modifier.ignoreFromBuild=true;
   var aim=new GameObject("Conversa com Baltazar");aim.transform.SetParent(go.transform,false);aim.transform.localPosition=Vector3.up*1.8f;var trigger=aim.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(2.4f,2.8f,2.4f);aim.AddComponent<AimInteractionSurface>().target=actor;
   go.SetActive(false);EditorUtility.SetDirty(campaign);
  }
 }
}
