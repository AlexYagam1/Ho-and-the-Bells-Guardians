using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class MeasureCulling
{
    public static async Task<object> Run()
    {
        var camera=Camera.main;bool original=camera.useOcclusionCulling;float scale=Time.timeScale;
        var results=new List<object>();
        try
        {
            Time.timeScale=0;
            foreach(bool enabled in new[]{false,true})
            {
                camera.useOcclusionCulling=enabled;
                int frame=Time.frameCount;await Task.Delay(200);
                var calls=new List<int>();var cpu=new List<double>();var gpu=new List<double>();
                var timing=new FrameTiming[1];int offscreen=0;
                while(calls.Count<120)
                {
                    await Task.Delay(16);if(Time.frameCount==frame)continue;frame=Time.frameCount;
                    calls.Add(UnityStats.drawCalls);offscreen=Math.Max(offscreen,UnityStats.updatedOffscreenMeshes);
                    FrameTimingManager.CaptureFrameTimings();if(FrameTimingManager.GetLatestTimings(1,timing)>0)
                    {cpu.Add(timing[0].cpuFrameTime);gpu.Add(timing[0].gpuFrameTime);}
                }
                double Median(List<double> data)=>data.Count==0?0:data.OrderBy(x=>x).ElementAt(data.Count/2);
                results.Add(new{occlusion=enabled,frames=calls.Count,medianDrawCalls=calls.OrderBy(x=>x).ElementAt(calls.Count/2),cpuMedianMs=Median(cpu),gpuMedianMs=Median(gpu),maxUpdatedOffscreenMeshes=offscreen});
            }
            var json=Newtonsoft.Json.JsonConvert.SerializeObject(new{scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,width=Screen.width,height=Screen.height,editorOnly=true,samples=results},Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Temp/PresentationValidation/culling.json",json);return json;
        }
        finally{camera.useOcclusionCulling=original;Time.timeScale=scale;}
    }
}
