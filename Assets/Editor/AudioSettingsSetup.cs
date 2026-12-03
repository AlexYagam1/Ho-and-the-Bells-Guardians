using System;
using System.Linq;
using System.Reflection;
using HoAndTheBells.Audio;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace HoAndTheBells.Editor
{
    public static class AudioSettingsSetup
    {
        private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        [MenuItem("Ho & Grão/Adicionar volumes às configurações")]
        public static void Install()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Saia do Play Mode.");
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/IslandAudio.mixer");Expose(mixer);
            foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                var menu=UnityEngine.Object.FindAnyObjectByType<SettingsMenu>();menu.Build();EditorUtility.SetDirty(menu);
                Attach(GameObject.Find("Island Soundscape"),mixer);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }
        public static void Attach(GameObject root,AudioMixer mixer)
        {
            var settings=root.GetComponent<AudioVolumeSettings>();if(!settings)settings=root.AddComponent<AudioVolumeSettings>();
            settings.mixer=mixer;EditorUtility.SetDirty(settings);
        }
        public static void Expose(AudioMixer mixer)
        {
            var type=mixer.GetType();var assembly=typeof(UnityEditor.Editor).Assembly;
            var pathType=assembly.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            foreach(string groupName in new[]{"SFX","Ambience"})
            {
                var group=mixer.FindMatchingGroups(groupName).Single();
                object guid=group.GetType().GetMethod("GetGUIDForVolume",Flags).Invoke(group,null);
                if(!(bool)type.GetMethod("ContainsExposedParameter",Flags).Invoke(mixer,new[]{guid}))
                {
                    var path=Activator.CreateInstance(pathType,Flags,null,new[]{(object)group,guid},null);
                    type.GetMethod("AddExposedParameter",Flags).Invoke(mixer,new[]{path});
                }
                var property=type.GetProperty("exposedParameters",Flags);var parameters=(Array)property.GetValue(mixer);
                for(int i=0;i<parameters.Length;i++)
                {
                    object parameter=parameters.GetValue(i);var parameterType=parameter.GetType();
                    if(!parameterType.GetField("guid",Flags).GetValue(parameter).Equals(guid))continue;
                    parameterType.GetField("name",Flags).SetValue(parameter,groupName=="SFX"?"GameplayVolume":"AmbienceVolume");
                    parameters.SetValue(parameter,i);
                }
                property.SetValue(mixer,parameters);
            }
            EditorUtility.SetDirty(mixer);
        }
    }
}
