using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;

public sealed class ValidateBodyRendering
{
    public static string Result {get;private set;}="Not started";
    private CatAppearance appearance;
    private FirstPersonBody body;
    private int model,index,frame;
    private bool needle;
    private readonly List<string> errors=new List<string>(),checks=new List<string>();
    public static void Begin()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required.");
        var test=new ValidateBodyRendering();test.body=PartyController.Instance.GetComponent<FirstPersonBody>();
        test.appearance=test.body.appearance;test.model=test.appearance.model;test.needle=test.appearance.needle;
        Application.logMessageReceived+=test.Log;EditorApplication.update+=test.Tick;Result="Running";test.Next();
    }
    private void Log(string message,string stack,LogType type)
    {if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(message);}
    private void Next()
    {
        appearance.model=index%4;appearance.needle=index>=4;appearance.Apply();frame=Time.frameCount;
    }
    private void Tick()
    {
        if(Time.frameCount<frame+5)return;
        try
        {
            if(errors.Count>0)throw new Exception(string.Join("\n",errors));
            if(!body.ShowingFirstPerson || body.VisibleCopies!=(appearance.needle?2:3))throw new Exception("Body or equipment hidden");
            var mesh=(appearance.needle?body.needleMeshes:body.backpackMeshes)[appearance.model];
            if(mesh.vertexBufferCount!=3)throw new Exception("Unexpected skinned vertex streams");
            if(mesh.boneWeights.Any(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f))throw new Exception("Invalid skin weights");
            checks.Add((appearance.needle?"Agulha":"Bolsa")+"/"+appearance.model+": cinco frames renderizados, corpo/equipamento, streams e pesos válidos");
            if(++index<8){Next();return;}Finish("Passed");
        }
        catch(Exception e){Finish("FAIL: "+e.Message);}
    }
    private void Finish(string result)
    {
        Application.logMessageReceived-=Log;EditorApplication.update-=Tick;
        appearance.model=model;appearance.needle=needle;appearance.Apply();Result=result;
        Directory.CreateDirectory("Temp/CombatValidation");
        File.WriteAllText("Temp/CombatValidation/body-rendering.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{result,count=checks.Count,checks,errors},Newtonsoft.Json.Formatting.Indented));
        if(result!="Passed")Debug.LogError(result);
    }
}
