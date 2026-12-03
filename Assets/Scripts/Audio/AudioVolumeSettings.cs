using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.Audio;

namespace HoAndTheBells.Audio
{
    public sealed class AudioVolumeSettings : MonoBehaviour
    {
        public AudioMixer mixer;
        private bool started;
        private void OnEnable() { started=false;GamePreferences.Changed+=Apply; }
        private void Start() { started=true;Apply(); }
        private void LateUpdate() { if(!started){started=true;Apply();} }
        private void OnDisable()=>GamePreferences.Changed-=Apply;
        public static float Decibels(float value,float baseline)
        {return value<=0?-80:Mathf.Max(-80,baseline+40*Mathf.Log10(Mathf.Clamp01(value)));}
        public void Apply()
        {
            // Unity requires SetFloat after Awake/OnEnable. Events apply once Start has run.
            if(!started || !mixer)return;
            mixer.SetFloat("AmbienceVolume",Decibels(GamePreferences.AmbienceVolume,-9));
            mixer.SetFloat("GameplayVolume",Decibels(GamePreferences.GameplayVolume,-4));
        }
    }
}
