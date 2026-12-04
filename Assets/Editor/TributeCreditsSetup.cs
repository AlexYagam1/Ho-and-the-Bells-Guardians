using System.Linq;
using HoAndTheBells.UI;
using HoAndTheBells.World;
using UnityEngine;
using UnityEngine.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace HoAndTheBells.Editor
{
 public static class TributeCreditsSetup
 {
  public const string Root="Assets/Art/Tribute";
  public static TributeCreditsDefinition Definition=>AssetDatabase.LoadAssetAtPath<TributeCreditsDefinition>(Root+"/Homenagem.asset");
  [MenuItem("Ho & Grão/Créditos/Instalar homenagem")]
  public static void Install()
  {
   if(Application.isPlaying)throw new System.InvalidOperationException("Saia do Play Mode");
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   string[] names={"Granulado_01","Granulado_02","Ho_01","Ho_02","Ho_03","Ho_Granulado"};
   foreach(var name in names)
   {
    var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/"+name+".png");importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.mipmapEnabled=false;importer.sRGBTexture=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
   }
   var audio=(AudioImporter)AssetImporter.GetAtPath(Root+"/MelodiaDosPequenos.wav");var settings=audio.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.85f;settings.loadType=AudioClipLoadType.CompressedInMemory;audio.defaultSampleSettings=settings;audio.forceToMono=true;audio.SaveAndReimport();
   var definition=Definition;if(!definition){definition=ScriptableObject.CreateInstance<TributeCreditsDefinition>();AssetDatabase.CreateAsset(definition,Root+"/Homenagem.asset");}
   definition.testimony=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"/Depoimento.txt");
   definition.photos=names.Take(5).Select((name,i)=>new TributeCreditsDefinition.Photo{image=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/"+name+".png"),caption=i<2?"Granulado":"Ho"}).ToArray();
   definition.together=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Ho_Granulado.png");definition.music=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/MelodiaDosPequenos.wav");
   definition.ambience=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/IslandAudio.mixer").FindMatchingGroups("Ambience").First();EditorUtility.SetDirty(definition);
   var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");foreach(var book in Object.FindObjectsByType<CampaignBook>())if(book.titleScreen){book.creditsDefinition=definition;EditorUtility.SetDirty(book);}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  }
 }
}
