using System;
using UnityEngine;

namespace HoAndTheBells.UI
{
    public static class GamePreferences
    {
        private const string Prefix = "HoGrao.Presentation.v1.";
        public static event Action Changed;
        public static bool Bobbing { get; private set; } = PlayerPrefs.GetInt(Prefix+"bobbing",1) != 0;
        public static bool SpeedLines { get; private set; } = PlayerPrefs.GetInt(Prefix+"lines",1) != 0;
        public static bool AimDistortion {get;private set;}=PlayerPrefs.GetInt(Prefix+"aimDistortion",1)!=0;
        public static float Intensity { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"intensity",1));
        public static float AmbienceVolume { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"ambienceVolume",1));
        public static float GameplayVolume { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"gameplayVolume",1));
        public static Color Crosshair { get; private set; } = ReadColor();
        private static Color ReadColor() => ColorUtility.TryParseHtmlString(PlayerPrefs.GetString(Prefix+"crosshair","#FFFFFF"),out var color) ? new Color(color.r,color.g,color.b,1) : Color.white;
        public static void SetBobbing(bool value) { Bobbing=value; Changed?.Invoke(); }
        public static void SetLines(bool value) { SpeedLines=value; Changed?.Invoke(); }
        public static void SetAimDistortion(bool value) { AimDistortion=value;Changed?.Invoke(); }
        public static void SetIntensity(float value) { Intensity=Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void SetColor(Color value) { Crosshair=new Color(value.r,value.g,value.b,1); Changed?.Invoke(); }
        public static void SetAmbienceVolume(float value) { AmbienceVolume=Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void SetGameplayVolume(float value) { GameplayVolume=Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void ResetDefaults() { Bobbing=SpeedLines=AimDistortion=true; Intensity=AmbienceVolume=GameplayVolume=1; Crosshair=Color.white; Changed?.Invoke(); }
        public static void Save()
        {
            PlayerPrefs.SetInt(Prefix+"bobbing",Bobbing?1:0); PlayerPrefs.SetInt(Prefix+"lines",SpeedLines?1:0);
            PlayerPrefs.SetInt(Prefix+"aimDistortion",AimDistortion?1:0);
            PlayerPrefs.SetFloat(Prefix+"intensity",Intensity);
            PlayerPrefs.SetFloat(Prefix+"ambienceVolume",AmbienceVolume);PlayerPrefs.SetFloat(Prefix+"gameplayVolume",GameplayVolume);
            PlayerPrefs.SetString(Prefix+"crosshair","#"+ColorUtility.ToHtmlStringRGB(Crosshair));
            PlayerPrefs.Save();
        }
    }
}
