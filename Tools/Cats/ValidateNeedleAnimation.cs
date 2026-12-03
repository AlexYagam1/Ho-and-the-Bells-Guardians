using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Editor;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ValidateNeedleAnimation
{
    public static object Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Run in Play Mode.");
        var checks=new List<string>();float maxError=0,maxWeaponTravel=0;
        void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
        var booth=Object.FindAnyObjectByType<CatShowcase>();
        var clone=Object.Instantiate(booth.appearance.gameObject);clone.name="Needle validation";
        clone.transform.position=new Vector3(200,0,0);
        var appearance=clone.GetComponent<CatAppearance>();var animator=clone.GetComponent<Animator>();
        var originalAnimator=animator;var originalController=animator.runtimeAnimatorController;
        var reference=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(NeedleCatAssets.Model));
        reference.transform.SetPositionAndRotation(clone.transform.position,clone.transform.rotation);reference.transform.localScale=clone.transform.lossyScale;
        var refAnimator=reference.GetComponent<Animator>();refAnimator.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NeedleCatAssets.Controller);
        animator.cullingMode=refAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        refAnimator.applyRootMotion=false;refAnimator.Rebind();
        var importedClips=AssetDatabase.LoadAllAssetsAtPath(NeedleCatAssets.Model).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
        Check(importedClips.Length==9 && importedClips.Any(c=>c.name=="Die"),"nove clipes importados incluindo Hit e Die");
        Check(refAnimator.runtimeAnimatorController.animationClips.Any(c=>c.name=="Hit"),"Hit integrado ao controlador");
        try
        {
            string[] states={"Idle","Walk","Run","Jump","FallJump","DoubleJump","FallDoubleJump","Hit","Die"};
            appearance.needle=true;appearance.Apply();
            Check(animator==originalAnimator,"referência do Animator preservada");
            Check(clone.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Agulha_"))==3,"três ossos da agulha preservados");
            foreach(int model in Enumerable.Range(0,4))
            {
                appearance.model=model;appearance.Apply();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                Check(clone.GetComponentsInChildren<SkinnedMeshRenderer>().Count(r=>r.name.StartsWith("G.Calda"))==1,"um corpo ativo "+model);
                foreach(string state in states)
                {
                    var needle=clone.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Agulha");
                    var expected=reference.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Agulha");
                    Check(needle.bones.Any(b=>b.name=="Agulha_Base"),"skinning da arma "+model+"/"+state);
                    Vector3 first=Vector3.zero;
                    foreach(float time in new[]{.1f,.5f,.9f})
                    {
                        foreach(var anim in new[]{animator,refAnimator})
                        {
                            anim.SetBool("Airborne",state.Contains("Jump"));anim.SetFloat("Speed",state=="Walk"?1.2f:state=="Run"?2.8f:0);
                            anim.Play(state,0,time);anim.Update(0);
                        }
                        var actualMesh=new Mesh();var expectedMesh=new Mesh();needle.BakeMesh(actualMesh);expected.BakeMesh(expectedMesh);
                        var actual=actualMesh.vertices;var wanted=expectedMesh.vertices;
                        Check(actual.Length==wanted.Length,"geometria de referência "+model+"/"+state+"/"+time);
                        for(int i=0;i<actual.Length;i++)maxError=Mathf.Max(maxError,Vector3.Distance(needle.transform.TransformPoint(actual[i]),expected.transform.TransformPoint(wanted[i])));
                        Vector3 grip=needle.bones.First(b=>b.name=="Agulha_Base").position;
                        if(time==.1f)first=grip;else maxWeaponTravel=Mathf.Max(maxWeaponTravel,Vector3.Distance(first,grip));
                        Object.Destroy(actualMesh);Object.Destroy(expectedMesh);
                    }
                }
            }
            Check(maxError<.005f,"arma corresponde ao rig original em todas as fases: erro="+maxError+", escala="+clone.transform.lossyScale+"/"+reference.transform.lossyScale);
            Check(maxWeaponTravel>.005f,"controle da agulha animado");
            animator.Play("Run",0,.4f);animator.Update(0);float before=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            appearance.needle=false;appearance.Apply();
            Check(animator.runtimeAnimatorController==originalController,"controlador de mochila restaurado");
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Run") && Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).normalizedTime-before)<.01f,"fase preservada na troca");
            Check(clone.GetComponentsInChildren<SkinnedMeshRenderer>().All(r=>r.name!="Agulha"),"agulha escondida ao voltar à mochila");
            appearance.needle=true;appearance.Apply();
            Check(clone.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.name=="Agulha"),"segunda troca para agulha funciona");
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,maxError,maxWeaponTravel,checks},Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Temp/PresentationValidation/needle-animation.json",json);return json;
        }
        finally{Object.Destroy(clone);Object.Destroy(reference);}
    }
}
