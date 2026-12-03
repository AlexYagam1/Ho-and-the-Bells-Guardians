using System;
using System.Collections.Generic;
using System.IO;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEngine;

public static class ValidateCameraMotion
{
    public static object Run()
    {
        var motion=UnityEngine.Object.FindAnyObjectByType<PlayerCameraMotion>();
        bool enabled=motion.enabled,bob=GamePreferences.Bobbing;float intensity=GamePreferences.Intensity;
        var checks=new List<string>();var samples=new List<Vector3>();
        void Check(bool condition,string name){if(!condition)throw new Exception(name);checks.Add(name);}
        try
        {
            motion.enabled=false;GamePreferences.SetBobbing(true);GamePreferences.SetIntensity(1);
            foreach(int fps in new[]{30,60,120})
            {
                motion.ResetMotion();float peak=0;
                for(int i=0;i<fps;i++){motion.Simulate(1f/fps,4,true,true,false);peak=Mathf.Max(peak,motion.CurrentOffset.magnitude);}
                Check(peak>.004f && peak<.018f,"balanço suave a "+fps+" Hz");samples.Add(motion.CurrentOffset);
            }
            Check(Vector3.Distance(samples[0],samples[2])<.004f,"resultado consistente entre 30 e 120 Hz");
            motion.Simulate(.016f,6.5f,true,true,true);Check(motion.Sprinting,"corrida real ativa efeito");
            motion.Simulate(.016f,0,true,true,true);Check(!motion.Sprinting,"Shift parado não ativa efeito");
            motion.Simulate(.016f,6.5f,true,false,true);Check(!motion.Sprinting,"salto não mantém efeito de corrida no chão");
            motion.Simulate(.016f,6.5f,false,true,true);Check(!motion.Sprinting && motion.CurrentOffset==Vector3.zero,"menus e câmeras especiais neutralizam efeito");
            GamePreferences.SetBobbing(false);for(int i=0;i<120;i++)motion.Simulate(1f/60,6.5f,true,true,true);
            Check(motion.CurrentOffset.magnitude<.0001f && motion.Sprinting,"balanço desligado mantém sinal de corrida independente");
            motion.ResetMotion();Check(motion.CurrentOffset==Vector3.zero && !motion.Sprinting,"teleporte e desativação restauram origem");
            File.WriteAllText("Temp/PresentationValidation/camera.txt",string.Join("\n",checks));return string.Join("\n",checks);
        }
        finally{GamePreferences.SetBobbing(bob);GamePreferences.SetIntensity(intensity);motion.ResetMotion();motion.enabled=enabled;}
    }
}
