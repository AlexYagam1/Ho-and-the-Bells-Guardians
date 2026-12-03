using System;
using System.Collections.Generic;
using System.IO;
using HoAndTheBells.Combat;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ValidateCombatCore
{
    public static object Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Run in Play Mode.");
        var checks=new List<string>();var temporary=new List<GameObject>();
        void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
        var source=Object.FindAnyObjectByType<PlayerCombatController>();
        if(!source || !source.fighter)throw new Exception("Player combat not installed.");
        var origin=new Vector3(2000,0,2000);
        BreakableBarrel Barrel(Vector3 position)
        {
            var obj=new GameObject("Combat validation target");temporary.Add(obj);obj.transform.position=position;
            var collider=obj.AddComponent<BoxCollider>();collider.size=new Vector3(.8f,1.6f,.6f);collider.center=Vector3.up*.8f;
            return obj.AddComponent<BreakableBarrel>();
        }
        try
        {
            var target=Barrel(origin+Vector3.forward*1.2f);
            Check(target.ReceiveHit(new AttackImpact(100001,1.5f,null,target.AimPoint)) && target.Hits==1,"barril conta primeiro golpe");
            Check(!target.ReceiveHit(new AttackImpact(100001,1.5f,null,target.AimPoint)) && target.Hits==1,"mesmo golpe não conta duas vezes");
            Check(target.ReceiveHit(new AttackImpact(100002,999,null,target.AimPoint)) && target.Hits==2 && target.IsAlive,"dano alto não pula contagem do barril");
            Check(target.ReceiveHit(new AttackImpact(100003,1,null,target.AimPoint)) && !target.IsAlive,"terceiro golpe quebra barril");
            Check(!target.ReceiveHit(new AttackImpact(100004,1,null,target.AimPoint)),"barril quebrado rejeita impactos");
            var victim=Barrel(origin+Vector3.right*3+Vector3.forward*1.2f);
            var ray=new Ray(origin+Vector3.right*3+Vector3.up*1.1f,Vector3.forward);
            Physics.SyncTransforms();
            Check(CombatQueries.First(ray,1.6f,.22f,null,CombatFaction.Party)==victim,"ataque encontra alvo no alcance");
            Check(!CombatQueries.First(ray,.5f,.22f,null,CombatFaction.Party),"fora do alcance não acerta");
            Check(!CombatQueries.First(ray,1.6f,.22f,null,CombatFaction.Neutral),"mesma facção não é atingida");
            var wall=new GameObject("Combat validation wall");temporary.Add(wall);wall.transform.position=ray.origin+Vector3.forward*.5f;
            wall.AddComponent<BoxCollider>().size=new Vector3(2,2,.15f);Physics.SyncTransforms();
            Check(!CombatQueries.First(ray,2,.22f,null,CombatFaction.Party),"parede bloqueia ataque");
            wall.SetActive(false);
            var actor=new GameObject("Combat validation attacker");temporary.Add(actor);actor.transform.position=origin+Vector3.right*3;
            var visual=Object.Instantiate(source.fighter.appearance.gameObject,actor.transform);visual.SetActive(true);
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;
            var fighter=actor.AddComponent<CatFighter>();fighter.settings=source.fighter.settings;fighter.appearance=visual.GetComponent<HoAndTheBells.NPC.CatAppearance>();
            fighter.appearance.needle=false;fighter.appearance.Apply();fighter.Animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;fighter.Animator.Rebind();fighter.Animator.Update(0);
            Check(Mathf.Abs(fighter.Damage-1.5f)<.001f && Mathf.Abs(fighter.Reach-1.6f)<.001f,"atributos da bolsa configurados");
            Check(fighter.TryAttack(ray),"clique inicia ataque Hit");
            Check(!fighter.TryAttack(new Ray(ray.origin,Vector3.back)),"spam não reinicia nem redireciona ataque");
            fighter.Simulate(.2f);Check(victim.Hits==0,"impacto não ocorre antes da janela");
            fighter.Simulate(.4f);Check(victim.Hits==1,"impacto ocorre uma vez na janela");
            fighter.Simulate(1);Check(victim.Hits==1 && !fighter.Busy,"fim do ataque não repete dano");
            fighter.appearance.needle=true;fighter.appearance.Apply();
            Check(Mathf.Abs(fighter.Damage-1)<.001f && Mathf.Abs(fighter.Reach-2.8f)<.001f,"agulha ganha alcance e mantém dano um");
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
            Directory.CreateDirectory("Temp/CombatValidation");File.WriteAllText("Temp/CombatValidation/core.json",json);return json;
        }
        finally{foreach(var obj in temporary)if(obj)Object.Destroy(obj);}
    }
}
