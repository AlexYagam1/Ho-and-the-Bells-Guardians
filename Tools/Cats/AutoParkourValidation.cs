using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using HoAndTheBells.NPC;
using HoAndTheBells.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class AutoParkourValidation
{
    private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    public static async Task<object> Stairs()
    {
        var originals=UnityEngine.Object.FindObjectsByType<CatNpcWander>();
        var stairs=(CatStairRoute[])typeof(CatNpcWander).GetField("stairs",Private).GetValue(originals[0]);
        var results=new List<object>();
        foreach(var cat in originals) {cat.enabled=false;cat.GetComponent<NavMeshAgent>().enabled=false;}
        var fixtures=new List<GameObject>();
        try
        {
            foreach(string model in CatNpcAssets.Models)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cats/"+model+".prefab");
                for(int circuit=0;circuit<2;circuit++)
                {
                    var cat=UnityEngine.Object.Instantiate(prefab,stairs[circuit].bottom.position-Vector3.forward*0.2f,Quaternion.identity);
                    var wander=cat.GetComponent<CatNpcWander>();
                    var animator=cat.GetComponentInChildren<Animator>();
                    wander.Configure(animator,animator.transform,new[]{stairs[circuit].bottom},stairs,0);
                    fixtures.Add(cat);
                }
                await Task.Delay(30);
                for(int i=0;i<fixtures.Count;i++)
                {
                    var c=fixtures[i].GetComponent<CatNpcWander>();
                    Set(c,"ordinaryTrips",3);Set(c,"nextActivity",0);Set(c,"nextStair",i);Set(c,"waitUntil",0f);
                }
                var watch=System.Diagnostics.Stopwatch.StartNew();
                while(fixtures.Select((c,i)=>c.GetComponent<CatNpcWander>().Descents[i]>0).Any(done=>!done)
                    && watch.Elapsed.TotalSeconds<12) await Task.Delay(50);
                for(int i=0;i<fixtures.Count;i++)
                {
                    var c=fixtures[i].GetComponent<CatNpcWander>();
                    bool passed=c.Ascents[i]>0 && c.Descents[i]>0;
                    results.Add(new {model,stairs=i+1,passed,c.FailedPaths});
                    if(!passed) throw new Exception("Stair regression: "+Newtonsoft.Json.JsonConvert.SerializeObject(results.Last()));
                }
                foreach(var fixture in fixtures) UnityEngine.Object.Destroy(fixture);
                fixtures.Clear();
            }
            return new {passed=true,scale=Time.timeScale,results};
        }
        finally
        {
            foreach(var fixture in fixtures) if(fixture) UnityEngine.Object.Destroy(fixture);
            foreach(var cat in originals) {cat.GetComponent<NavMeshAgent>().enabled=true;cat.enabled=true;}
            System.IO.File.WriteAllText("Temp/CatValidation/stairs-regression.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
        }
    }

    public static async Task<object> Run()
    {
        var originals=UnityEngine.Object.FindObjectsByType<CatNpcWander>();
        var stairs=(CatStairRoute[])typeof(CatNpcWander).GetField("stairs",Private).GetValue(originals[0]);
        var routes=UnityEngine.Object.FindObjectsByType<CatParkourRoute>().OrderBy(r=>r.doubleJump).ToArray();
        var results=new List<object>();
        foreach(var cat in originals) {cat.enabled=false;cat.GetComponent<NavMeshAgent>().enabled=false;}
        GameObject fixture=null;
        try
        {
            foreach(string model in CatNpcAssets.Models)
            for(int circuit=0;circuit<routes.Length;circuit++)
            {
                var route=routes[circuit];
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cats/"+model+".prefab");
                var start=route.takeoff.position-Vector3.forward*1.5f;
                fixture=UnityEngine.Object.Instantiate(prefab,start,Quaternion.identity);
                fixture.name="Temporary automatic visit "+model;
                var wander=fixture.GetComponent<CatNpcWander>();
                var animator=fixture.GetComponentInChildren<Animator>();
                wander.Configure(animator,animator.transform,new[]{route.takeoff},stairs,0);
                wander.ConfigureParkour(routes);
                await Task.Delay(30);
                Set(wander,"ordinaryTrips",3);Set(wander,"nextActivity",circuit*2+1);Set(wander,"waitUntil",0f);
                var air=fixture.GetComponent<CatNpcAirTraversal>();
                var watch=System.Diagnostics.Stopwatch.StartNew();
                while(air.CompletedJumps+air.CompletedDoubleJumps==0 && air.FailedTraversals==0 && watch.Elapsed.TotalSeconds<7)
                    await Task.Delay(20);
                bool passed=air.CompletedJumps+air.CompletedDoubleJumps==1 && air.FailedTraversals==0;
                results.Add(new {model,circuit=route.name,passed,wander.FailedPaths,air.FailedTraversals,air.Phase,
                    position=fixture.transform.position.ToString()});
                UnityEngine.Object.Destroy(fixture);fixture=null;
                if(!passed) throw new Exception("Automatic visit failed: "+Newtonsoft.Json.JsonConvert.SerializeObject(results.Last()));
            }
            return new {passed=true,scale=Time.timeScale,results};
        }
        finally
        {
            if(fixture) UnityEngine.Object.Destroy(fixture);
            foreach(var cat in originals) {cat.GetComponent<NavMeshAgent>().enabled=true;cat.enabled=true;}
            System.IO.File.WriteAllText("Temp/CatValidation/automatic-visits.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
        }
    }

    private static void Set(CatNpcWander cat,string name,object value)
        =>typeof(CatNpcWander).GetField(name,Private).SetValue(cat,value);
}
