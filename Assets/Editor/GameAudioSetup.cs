using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HoAndTheBells.Audio;
using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using HoAndTheBells.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class GameAudioSetup
    {
        public const string LibraryPath="Assets/Audio/MovementSounds.asset";
        private const string MixerPath="Assets/Audio/IslandAudio.mixer";
        private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        private static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav");
        private static AudioClip[] Clips(string folder,string prefix)=>Directory.GetFiles("Assets/Audio/"+folder,prefix+"_*.wav").OrderBy(p=>p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

        [MenuItem("Ho & Grão/Instalar sons e ambientação")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            AssetDatabase.Refresh();
            foreach(string path in Directory.GetFiles("Assets/Audio","*.wav",SearchOption.AllDirectories))
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);
                bool ambience=path.Contains("Ambience") && !path.Contains("Bird_");
                var sample=importer.defaultSampleSettings;
                sample.loadType=ambience?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
                sample.compressionFormat=ambience?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;sample.quality=.8f;
                sample.preloadAudioData=!ambience;
                importer.defaultSampleSettings=sample;importer.forceToMono=!path.Contains("IslandWind");
                importer.SaveAndReimport();
            }
            var mixer=Mixer();
            var library=AssetDatabase.LoadAssetAtPath<MovementSounds>(LibraryPath);
            if(!library){library=ScriptableObject.CreateInstance<MovementSounds>();AssetDatabase.CreateAsset(library,LibraryPath);}
            library.jump=Clips("SFX","Jump");library.doubleJump=Clips("SFX","DoubleJump");library.dash=Clips("SFX","Dash");
            library.output=mixer.FindMatchingGroups("SFX").Single();EditorUtility.SetDirty(library);
            foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/Cats","Assets/Prefabs/Player"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root=PrefabUtility.LoadPrefabContents(path);ConfigureActor(root,library);
                PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            }
            foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                foreach(var motor in Object.FindObjectsByType<AdventurePlayerMotor>())ConfigureActor(motor.gameObject,library);
                foreach(var npc in Object.FindObjectsByType<CatNpcAirTraversal>())ConfigureActor(npc.gameObject,library);
                foreach(var circuit in Object.FindObjectsByType<ShowcaseCircuit>())ConfigureActor(circuit.gameObject,library);
                Ambience(mixer,name);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }
        private static AudioMixer Mixer()
        {
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
            if(!mixer)mixer=(AudioMixer)type.GetMethod("CreateMixerControllerAtPath",Flags).Invoke(null,new object[]{MixerPath});
            var master=type.GetProperty("masterGroup",Flags).GetValue(mixer);
            var snapshot=type.GetProperty("TargetSnapshot",Flags).GetValue(mixer);
            void Volume(object group,float db)=>group.GetType().GetMethod("SetValueForVolume",Flags).Invoke(group,new[]{(object)mixer,snapshot,db});
            Volume(master,-3);
            foreach(string name in new[]{"SFX","Ambience"})
            {
                object group=mixer.FindMatchingGroups(name).FirstOrDefault();
                if(group==null)
                {
                    group=type.GetMethod("CreateNewGroup",Flags).Invoke(mixer,new object[]{name,false});
                    var add=type.GetMethod("AddChildToParent",Flags);add.Invoke(add.IsStatic?null:mixer,new[]{group,master});
                }
                Volume(group,name=="SFX"?-4:-9);
            }
            AudioSettingsSetup.Expose(mixer);EditorUtility.SetDirty(mixer);return mixer;
        }
        private static AudioSource Source(string name,Transform parent,AudioMixerGroup group,float spatial,float min,float max)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);var source=obj.AddComponent<AudioSource>();
            source.playOnAwake=false;source.outputAudioMixerGroup=group;source.spatialBlend=spatial;source.dopplerLevel=0;
            source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=min;source.maxDistance=max;
            return source;
        }
        public static void ConfigureActor(GameObject actor,MovementSounds library)
        {
            var component=actor.GetComponent<MovementAudio>();if(!component)component=actor.AddComponent<MovementAudio>();
            component.sounds=library;component.localPlayer=actor.GetComponent<AdventurePlayerMotor>();
            if(component.voices==null || component.voices.Length!=4 || component.voices.Any(v=>!v))
            {
                var previous=actor.transform.Find("Movement Audio Voices");if(previous)Object.DestroyImmediate(previous.gameObject);
                var root=new GameObject("Movement Audio Voices").transform;root.SetParent(actor.transform,false);root.localPosition=Vector3.up*.7f;
                component.voices=Enumerable.Range(0,4).Select(i=>Source("Voice "+i,root,library.output,component.localPlayer?0:1,2,28)).ToArray();
            }
            foreach(var source in component.voices)source.priority=component.localPlayer?32:100;
            EditorUtility.SetDirty(component);
        }
        private static void Ambience(AudioMixer mixer,string scene)
        {
            var old=GameObject.Find("Island Soundscape");if(old)Object.DestroyImmediate(old);
            var root=new GameObject("Island Soundscape");var soundscape=root.AddComponent<IslandAmbience>();
            soundscape.menu=scene=="MainMenu";AudioSettingsSetup.Attach(root,mixer);
            var group=mixer.FindMatchingGroups("Ambience").Single();
            var wind=Source("Vento nas ilhas",root.transform,group,0,1,1);wind.clip=Clip("Ambience/IslandWind");wind.priority=180;
            var tree=Source("Folhas da árvore",root.transform,group,1,10,75);tree.clip=Clip("Ambience/TreeLeaves");tree.priority=170;
            tree.transform.position=GameObject.Find("GreatTree")?GameObject.Find("GreatTree").transform.position+Vector3.up*6:new Vector3(-6,3,8);
            var portal=Source("Ressonância do portal",root.transform,group,1,2,18);portal.clip=Clip("Ambience/PortalHum");portal.priority=160;
            var site=Object.FindAnyObjectByType<IslandPortalSite>();
            if(site)portal.transform.position=site.entrance.position;
            else portal.gameObject.SetActive(false);
            soundscape.layers=new[]{wind,tree,portal};soundscape.levels=new[]{soundscape.menu?.22f:.5f,.45f,.3f};
            soundscape.birdSource=Source("Pássaros distantes",root.transform,group,1,5,40);soundscape.birdSource.priority=150;
            soundscape.birds=Clips("Ambience","Bird");
            if(Object.FindObjectsByType<AudioListener>().Length==0 && Camera.main)Camera.main.gameObject.AddComponent<AudioListener>();
        }
    }
}
