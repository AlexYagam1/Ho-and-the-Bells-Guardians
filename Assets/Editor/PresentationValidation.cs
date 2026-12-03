using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public sealed class PresentationValidation
    {
        public static string Result {get;private set;}="Not started";
        private readonly List<string> checks=new List<string>();
        private readonly HashSet<string> phases=new HashSet<string>();
        private ShowcaseCircuit circuit;
        private float started,oldTime;
        private int initialLoop;
        public static void Begin()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required.");
            var runner=new PresentationValidation();
            runner.circuit=Object.FindAnyObjectByType<ShowcaseCircuit>();runner.oldTime=Time.timeScale;
            runner.StaticChecks();runner.started=Time.realtimeSinceStartup;runner.initialLoop=runner.circuit.Loops;
            Time.timeScale=3;Result="Running";EditorApplication.update+=runner.Update;
        }
        private void Check(bool value,string name)
        {if(!value)throw new Exception("FAIL: "+name);checks.Add(name);}
        private void StaticChecks()
        {
            var showcase=Object.FindAnyObjectByType<CatShowcase>();Check(showcase,"cabine instalada");
            var appearance=showcase.appearance;var palette=appearance.palette;int shape=appearance.model;bool needle=appearance.needle;
            foreach(var chosen in showcase.palettes)for(int model=0;model<4;model++)foreach(bool equipment in new[]{false,true})
            {
                appearance.palette=chosen;appearance.model=model;appearance.needle=equipment;appearance.Apply();
                var renderers=appearance.GetComponentsInChildren<SkinnedMeshRenderer>();
                Check(renderers.Count(r=>r.name.StartsWith("G.Calda"))==1,"corpo único "+chosen.paletteId+"/"+model+"/"+equipment);
                Check(renderers.Length==(equipment?2:3),"equipamento correto "+chosen.paletteId+"/"+model+"/"+equipment);
                Check(renderers.All(r=>r.sharedMaterial && r.sharedMaterial.GetTexture("_BaseMap") && !r.updateWhenOffscreen),"texturas e descarte "+chosen.paletteId+"/"+model+"/"+equipment);
            }
            appearance.palette=palette;appearance.model=shape;appearance.needle=needle;appearance.Apply();
            var clips=AssetDatabase.LoadAllAssetsAtPath(CatNpcAssets.ModelPath).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
            Check(new[]{"01_Idle","02_Walk","03_Run","04.0_Jump","04.1_FallJump","05.0_DoubleJump","05.1_FallDoubleJump"}.All(n=>clips.Any(c=>c.name==n)),"sete clipes importados");
            var input=Object.FindAnyObjectByType<AdventurePlayerInput>();showcase.Open();
            Check(showcase.IsOpen && input.ShowcaseActive && !input.HasControl,"cabine bloqueia controle");showcase.Close();
            Check(!input.ShowcaseActive,"cabine devolve controle");
            var pause=Object.FindAnyObjectByType<PauseMenuController>();var settings=Object.FindAnyObjectByType<SettingsMenu>();
            bool oldBob=GamePreferences.Bobbing,oldLines=GamePreferences.SpeedLines;float oldIntensity=GamePreferences.Intensity;Color oldColor=GamePreferences.Crosshair;
            try
            {
                pause.Pause();settings.Open();Check(SettingsMenu.IsOpen && pause.IsPaused && Time.timeScale==0,"configurações preservam pausa");
                GamePreferences.SetBobbing(false);GamePreferences.SetLines(false);GamePreferences.SetIntensity(.4f);
                settings.ParseHex("3399CC");ColorUtility.TryParseHtmlString("#3399CC",out var expected);
                Check(GamePreferences.Crosshair==expected,"hexadecimal aplica cor");
                Check(Object.FindAnyObjectByType<PlayerCrosshair>().color==expected,"mira recebe a cor");settings.ParseHex("nao-e-cor");
                Check(GamePreferences.Crosshair==expected,"hexadecimal inválido preserva cor");settings.Close();
                Check(!SettingsMenu.IsOpen && pause.IsPaused && Time.timeScale==0,"voltar das configurações mantém pausa");
                Check(PlayerPrefs.GetString("HoGrao.Presentation.v1.crosshair")=="#3399CC","cor salva localmente");
            }
            finally
            {
                GamePreferences.SetBobbing(oldBob);GamePreferences.SetLines(oldLines);GamePreferences.SetIntensity(oldIntensity);GamePreferences.SetColor(oldColor);GamePreferences.Save();
                if(SettingsMenu.IsOpen)settings.Close();if(pause.IsPaused)pause.Resume();
            }
            Check(Object.FindObjectsByType<CatDialogueActor>().All(a=>a.Personality && a.Personality.Palette),"NPCs mantêm personalidade e recebem paleta");
            Check(Object.FindObjectsByType<ParticleSystem>().Any(p=>p.name=="Portal Particles"),"partículas do portal instaladas");
            Check(RenderSettings.skybox && RenderSettings.skybox.GetTexture("_Tex"),"skybox instalada");
        }
        private void Update()
        {
            if(Result!="Running")return;phases.Add(circuit.Phase);
            if(circuit.Loops>initialLoop && new[]{"Idle","Walk","Run","Jump","FallJump","DoubleJump","FallDoubleJump"}.All(phases.Contains))
            {
                try
                {
                    Check(new[]{"Idle","Walk","Run","Jump","FallJump","DoubleJump","FallDoubleJump"}.All(phases.Contains),"circuito apresenta as sete fases");
                    Check(circuit.SingleLandings>0 && circuit.DoubleLandings>0,"pousos simples e duplos com colisão");
                    Finish("Passed");
                }
                catch(Exception e){Finish(e.Message);}
            }
            else if(Time.realtimeSinceStartup-started>70)Finish("FAIL: circuito não completou uma volta; fase="+circuit.Phase+" posição="+circuit.transform.position);
        }
        private void Finish(string result)
        {
            Result=result;Time.timeScale=oldTime;Directory.CreateDirectory("Temp/PresentationValidation");
            var timings=new FrameTiming[1];uint timingCount=FrameTimingManager.GetLatestTimings(1,timings);
            File.WriteAllText("Temp/PresentationValidation/runtime.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{
                result,checks,phases=phases.ToArray(),single=circuit.SingleLandings,doubleJump=circuit.DoubleLandings,
                frame=Time.frameCount,drawCalls=UnityStats.drawCalls,triangles=UnityStats.triangles,
                timingAvailable=timingCount>0,cpuFrameMs=timings[0].cpuFrameTime,gpuFrameMs=timings[0].gpuFrameTime},Newtonsoft.Json.Formatting.Indented));
            if(result!="Passed")Debug.LogError(result);else Debug.Log("Presentation validation passed: "+checks.Count+" checks.");
            EditorApplication.update-=Update;
        }
    }
}
