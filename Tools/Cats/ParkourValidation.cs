using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using HoAndTheBells.NPC;
using HoAndTheBells.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class ParkourValidation
{
    public static object Inspect()
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(CatNpcAssets.ModelPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        if (clips.Length != 7) throw new Exception("Expected seven animation clips.");
        foreach (var clip in clips)
        {
            bool oneShot = clip.name.EndsWith("_Jump") || clip.name.EndsWith("_DoubleJump");
            if (clip.isLooping == oneShot) throw new Exception("Incorrect loop setting: " + clip.name);
        }
        var routes = UnityEngine.Object.FindObjectsByType<CatParkourRoute>();
        if (routes.Length != 2) throw new Exception("Expected two circuits.");
        int type = UnityEngine.Object.FindAnyObjectByType<NavMeshAgent>().agentTypeID;
        var filter = new NavMeshQueryFilter {agentTypeID=type,areaMask=NavMesh.AllAreas};
        foreach (var route in routes)
        {
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(new Vector3(0,0,42),route.takeoff.position,filter,path)
                || path.status != NavMeshPathStatus.PathComplete) throw new Exception("Cannot reach entry ramp: " + route.name);
            if (!NavMesh.CalculatePath(route.landing.position,new Vector3(0,0,42),filter,path)
                || path.status != NavMeshPathStatus.PathComplete) throw new Exception("Cannot leave landing: " + route.name);
        }
        return new {passed=true, clips=clips.Select(c=>new {c.name,c.length,c.isLooping}).ToArray(),routes=routes.Select(r=>r.name).ToArray(),
            animatorGuid=AssetDatabase.AssetPathToGUID("Assets/Animations/Cats/CatLocomotion.controller")};
    }

    public static async Task<object> Run()
    {
        if (!Application.isPlaying || Time.timeScale != 1) throw new Exception("Play Mode at normal speed required.");
        var originals = UnityEngine.Object.FindObjectsByType<CatNpcWander>();
        var routes = UnityEngine.Object.FindObjectsByType<CatParkourRoute>().OrderBy(r=>r.doubleJump).ToArray();
        var results = new List<object>();
        var frames = Time.frameCount;
        foreach(var cat in originals) {cat.enabled=false;cat.GetComponent<NavMeshAgent>().enabled=false;}
        GameObject fixture = null;
        try
        {
            foreach (var model in CatNpcAssets.Models)
            foreach (var route in routes)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cats/"+model+".prefab");
                fixture=UnityEngine.Object.Instantiate(prefab,route.takeoff.position,Quaternion.identity);
                fixture.name="Temporary parkour validation "+model;
                fixture.GetComponent<CatNpcWander>().enabled=false;
                var air=fixture.GetComponent<CatNpcAirTraversal>();
                var animator=fixture.GetComponentInChildren<Animator>();
                var phases=new HashSet<string>(); var played=new HashSet<string>();
                if(!air.Begin(route)) throw new Exception("Could not launch "+model);
                var watch=System.Diagnostics.Stopwatch.StartNew();
                float peak=fixture.transform.position.y; bool captured=false;
                float fallSeconds=0, previousTime=Time.time;
                while(air.Active && watch.Elapsed.TotalSeconds<10)
                {
                    await Task.Delay(20);
                    phases.Add(air.Phase);
                    if(air.Phase=="FallJump" || air.Phase=="FallDoubleJump") fallSeconds+=Time.time-previousTime;
                    previousTime=Time.time;
                    foreach(var info in animator.GetCurrentAnimatorClipInfo(0)) played.Add(info.clip.name);
                    peak=Mathf.Max(peak,fixture.transform.position.y);
                    if(!captured && fixture.transform.position.y<route.takeoff.position.y-0.6f
                        && air.Phase==(route.doubleJump ? "FallDoubleJump" : "FallJump"))
                    {Capture(fixture.transform.position,model+(route.doubleJump ? "-double" : "-jump"));captured=true;}
                }
                var result=new {model,route=route.name,success=air.LastSucceeded,phases=phases.ToArray(),clips=played.ToArray(),
                    peak,fallSeconds,fallDrop=peak-fixture.transform.position.y,
                    endpoint=fixture.transform.position.ToString(),air.FailedTraversals,frame=Time.frameCount};
                results.Add(result);
                UnityEngine.Object.Destroy(fixture); fixture=null;
                if(!result.success) throw new Exception("Traversal failed: "+Newtonsoft.Json.JsonConvert.SerializeObject(result));
                if(fallSeconds<0.5f || result.fallDrop<3.5f) throw new Exception("Descent is too short to observe: "+model);
            }
            var report=new {passed=true,scale=Time.timeScale,firstFrame=frames,lastFrame=Time.frameCount,results};
            Save("parkour",report);
            return report;
        }
        finally
        {
            if(fixture) UnityEngine.Object.Destroy(fixture);
            foreach(var cat in originals) {cat.GetComponent<NavMeshAgent>().enabled=true;cat.enabled=true;}
            Save("parkour-attempt",results);
        }
    }

    public static object Player()
    {
        string report=AdventurePlayerValidation.Run();
        Save("player-impulse",report);
        return report;
    }

    public static object Traversal()
    {
        string report=AdventureTraversalValidation.Run();
        Save("player-traversal",report);
        return report;
    }

    public static async Task<object> Failures()
    {
        var routes=UnityEngine.Object.FindObjectsByType<CatParkourRoute>();
        var normal=routes.Single(r=>!r.doubleJump); var dual=routes.Single(r=>r.doubleJump);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cats/G.Calda Fina.prefab");
        var results=new List<object>();
        foreach(string kind in new[]{"ceiling","wall","slide-wall","disable"})
        {
            var route=kind=="slide-wall" ? dual : normal;
            var cat=UnityEngine.Object.Instantiate(prefab,route.takeoff.position,Quaternion.identity);
            cat.GetComponent<CatNpcWander>().enabled=false;
            var air=cat.GetComponent<CatNpcAirTraversal>();
            GameObject blocker=null;
            try
            {
                if(kind!="disable")
                {
                    blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    blocker.name="Temporary "+kind;
                    blocker.transform.position=kind=="ceiling" ? route.takeoff.position+new Vector3(0,1.6f,0.15f)
                        : kind=="wall" ? route.takeoff.position+new Vector3(0,1.2f,0.6f)
                        : route.landing.position+new Vector3(0,0.1f,0.5f);
                    blocker.transform.localScale=kind=="ceiling" ? new Vector3(4,0.2f,3)
                        : kind=="wall" ? new Vector3(4,6,0.2f) : new Vector3(4,0.2f,0.1f);
                    Physics.SyncTransforms();
                }
                air.Begin(route);
                if(kind=="disable") {await Task.Delay(100);air.enabled=false;}
                var watch=System.Diagnostics.Stopwatch.StartNew();
                while(air.Active && watch.Elapsed.TotalSeconds<10) await Task.Delay(20);
                bool expected=kind=="slide-wall" ? air.LastSucceeded && cat.transform.position.z<route.landing.position.z+0.4f
                    : !air.LastSucceeded && air.FailedTraversals==1;
                var agent=cat.GetComponent<NavMeshAgent>();
                expected &= agent.enabled && agent.isOnNavMesh && !cat.GetComponent<CharacterController>().enabled;
                var result=new {kind,passed=expected,air.LastSucceeded,air.FailedTraversals,air.Phase,
                    position=cat.transform.position.ToString(),agent.enabled,agent.isOnNavMesh};
                results.Add(result);
                if(!expected) throw new Exception("Failure handling: "+Newtonsoft.Json.JsonConvert.SerializeObject(result));
            }
            finally {if(blocker) UnityEngine.Object.Destroy(blocker); UnityEngine.Object.Destroy(cat);}
        }
        Save("failure-cases",results);
        return results;
    }

    private static void Save(string name,object data)
    {
        System.IO.Directory.CreateDirectory("Temp/CatValidation");
        System.IO.File.WriteAllText("Temp/CatValidation/"+name+".json",Newtonsoft.Json.JsonConvert.SerializeObject(data,Newtonsoft.Json.Formatting.Indented));
    }

    public static void Capture(Vector3 point,string name)
    {
        var obj=new GameObject("Validation camera");
        var target=new RenderTexture(1280,720,24);
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            var camera=obj.AddComponent<Camera>();
            camera.transform.position=point+new Vector3(3.5f,1.8f,-4);
            camera.transform.LookAt(point+Vector3.up*0.6f);
            camera.fieldOfView=50;camera.targetTexture=target;camera.Render();
            RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
            System.IO.Directory.CreateDirectory("Temp/CatValidation");
            System.IO.File.WriteAllBytes("Temp/CatValidation/"+name+".png",texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            UnityEngine.Object.DestroyImmediate(obj);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
