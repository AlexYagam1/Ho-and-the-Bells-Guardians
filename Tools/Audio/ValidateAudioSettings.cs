using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Audio;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class ValidateAudioSettings
{
    public static object Scenes()
    {
        var checks=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
        {
            EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var menu=Object.FindAnyObjectByType<SettingsMenu>();var fields=new SerializedObject(menu);
            var ambience=(Slider)fields.FindProperty("ambienceVolume").objectReferenceValue;
            var gameplay=(Slider)fields.FindProperty("gameplayVolume").objectReferenceValue;
            Check(ambience && gameplay,name+": dois controles persistidos");
            Check(ambience.minValue==0 && ambience.maxValue==1 && gameplay.minValue==0 && gameplay.maxValue==1,name+": limites de zero a cem por cento");
            Check(menu.GetComponentsInChildren<Slider>(true).Length==4,name+": nenhum slider duplicado");menu.Build();
            Check(menu.GetComponentsInChildren<Slider>(true).Length==4,name+": atualização idempotente");
            var volumes=Object.FindAnyObjectByType<AudioVolumeSettings>();
            Check(volumes && volumes.mixer,name+": mixer ligado às preferências");
            Check(((RectTransform)gameplay.transform).anchorMin.y>.09f && ((RectTransform)ambience.transform).anchorMax.y<.43f,name+": controles separados de títulos e botões");
        }
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");return Save("volume-scenes",checks);
    }
    public static object Runtime()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var checks=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        float a=GamePreferences.AmbienceVolume,g=GamePreferences.GameplayVolume,intensity=GamePreferences.Intensity;
        bool bob=GamePreferences.Bobbing,lines=GamePreferences.SpeedLines,distortion=GamePreferences.AimDistortion;Color color=GamePreferences.Crosshair;
        const string prefix="HoGrao.Presentation.v1.";
        bool hadA=PlayerPrefs.HasKey(prefix+"ambienceVolume"),hadG=PlayerPrefs.HasKey(prefix+"gameplayVolume");
        var menu=Object.FindAnyObjectByType<SettingsMenu>();var fields=new SerializedObject(menu);
        var ambience=(Slider)fields.FindProperty("ambienceVolume").objectReferenceValue;
        var gameplay=(Slider)fields.FindProperty("gameplayVolume").objectReferenceValue;
        var mixer=Object.FindAnyObjectByType<AudioVolumeSettings>().mixer;
        var pause=Object.FindAnyObjectByType<PauseMenuController>();
        void Gain(string parameter,float expected,string message)
        {Check(mixer.GetFloat(parameter,out float db) && Mathf.Abs(db-expected)<.01f,message);}
        try
        {
            pause.Pause();menu.Open();
            ambience.value=.25f;gameplay.value=.5f;
            Gain("AmbienceVolume",AudioVolumeSettings.Decibels(.25f,-9),"ambiente aplica ganho imediatamente durante pausa");
            Gain("GameplayVolume",AudioVolumeSettings.Decibels(.5f,-4),"gameplay aplica ganho independente");
            gameplay.value=0;Gain("GameplayVolume",-80,"gameplay pode ficar mudo");
            Gain("AmbienceVolume",AudioVolumeSettings.Decibels(.25f,-9),"mutar gameplay preserva ambiente");
            ambience.value=0;Gain("AmbienceVolume",-80,"ambiente pode ficar mudo");
            gameplay.value=.71f;ambience.value=.23f;
            Check(((Text)fields.FindProperty("ambienceValue").objectReferenceValue).text.Contains("23%"),"porcentagem ambiente acompanha slider");
            Check(((Text)fields.FindProperty("gameplayValue").objectReferenceValue).text.Contains("71%"),"porcentagem gameplay acompanha slider");
            menu.Close();Check(pause.IsPaused && Time.timeScale==0,"voltar mantém jogo pausado");
            Check(Mathf.Abs(PlayerPrefs.GetFloat(prefix+"ambienceVolume")-.23f)<.001f && Mathf.Abs(PlayerPrefs.GetFloat(prefix+"gameplayVolume")-.71f)<.001f,"dois volumes persistidos");
            menu.Open();Check(Mathf.Abs(ambience.value-.23f)<.001f && Mathf.Abs(gameplay.value-.71f)<.001f,"reabrir restaura os controles");
            ((Button)fields.FindProperty("defaults").objectReferenceValue).onClick.Invoke();
            Check(ambience.value==1 && gameplay.value==1,"padrões restauram ambos para cem por cento");
            Gain("GameplayVolume",-4,"cem por cento preserva mix original de gameplay");Gain("AmbienceVolume",-9,"cem por cento preserva mix original do ambiente");
            Check(Object.FindObjectsByType<MovementAudio>().All(m=>m.sounds.output.name=="SFX"),"efeitos presentes e futuros usam o grupo de gameplay");
            return Save("volume-runtime",checks);
        }
        finally
        {
            GamePreferences.SetAmbienceVolume(a);GamePreferences.SetGameplayVolume(g);GamePreferences.SetBobbing(bob);GamePreferences.SetLines(lines);GamePreferences.SetAimDistortion(distortion);GamePreferences.SetIntensity(intensity);GamePreferences.SetColor(color);
            if(SettingsMenu.IsOpen)menu.Close();else GamePreferences.Save();if(pause.IsPaused)pause.Resume();
            if(!hadA)PlayerPrefs.DeleteKey(prefix+"ambienceVolume");if(!hadG)PlayerPrefs.DeleteKey(prefix+"gameplayVolume");PlayerPrefs.Save();
        }
    }
    private static object Save(string name,List<string> checks)
    {
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        Directory.CreateDirectory("Temp/AudioValidation");File.WriteAllText("Temp/AudioValidation/"+name+".json",json);return json;
    }
}
