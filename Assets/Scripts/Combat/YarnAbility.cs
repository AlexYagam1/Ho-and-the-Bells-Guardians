using HoAndTheBells.Party;
using HoAndTheBells.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HoAndTheBells.Combat
{
    public sealed class YarnAbility : MonoBehaviour
    {
        public CombatSettings settings;
        public CatFighter fighter;
        public CinemachineCamera firstPerson;
        public LineRenderer line;
        public Text aimLabel;
        public bool Charging {get;private set;}
        public bool Pulling {get;private set;}
        public bool Busy=>Charging || Pulling;
        public CombatTarget Target {get;private set;}
        public float Charge=>settings?Mathf.Clamp01(chargeTime/settings.yarnChargeSeconds):0;
        public float AvailableRange=>settings?Mathf.Lerp(settings.yarnMinRange,settings.yarnMaxRange,Charge):0;
        public bool Ready=>Target && Target.IsAlive && Target.CanStartPull(transform) && Vector3.Distance(transform.position,Target.AimPoint)<=AvailableRange;
        private float chargeTime,heldTime,pullTime,pullDuration,cooldownUntil,baseFov;
        private Volume effects;
        private VolumeProfile profile;
        private LensDistortion distortion;
        private Vignette vignette;
        private void Awake()
        {
            if(!fighter)fighter=GetComponent<CatFighter>();
            if(firstPerson)baseFov=firstPerson.Lens.FieldOfView;
            var root=new GameObject("Yarn focus effects");root.transform.SetParent(transform,false);
            effects=root.AddComponent<Volume>();effects.isGlobal=true;effects.priority=100;effects.weight=0;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();effects.sharedProfile=profile;
            distortion=profile.Add<LensDistortion>(true);distortion.intensity.Override(0);
            vignette=profile.Add<Vignette>(true);vignette.intensity.Override(0);
            if(line){line.positionCount=18;line.enabled=false;line.useWorldSpace=true;}
            if(aimLabel)aimLabel.gameObject.SetActive(false);
            if(!GetComponent<YarnRangeIndicator>())gameObject.AddComponent<YarnRangeIndicator>();
        }
        public void Tick(bool held,bool released,float dt)
        {
            if(!settings || !fighter || fighter.IsNeedle || dt<=0){Cancel();return;}
            if(Pulling){AdvancePull(dt);return;}
            if(Time.time<cooldownUntil || fighter.Busy){CancelCharge();return;}
            if(held)
            {
                if(!Charging){Charging=true;heldTime=chargeTime=0;}
                heldTime+=dt;
                var camera=Camera.main;
                if(!camera){Cancel();return;}
                var origin=camera.transform.position;
                var candidate=CombatQueries.First(camera.ViewportPointToRay(new Vector3(.5f,.5f)),settings.yarnMaxRange,.16f,transform,CombatFaction.Party,true);
                // Small hysteresis keeps a mark from flickering at the edge of the reticle.
                if(!candidate && Target && Target.IsAlive && Vector3.Distance(origin,Target.AimPoint)<=settings.yarnMaxRange &&
                    Vector3.Angle(camera.transform.forward,Target.AimPoint-origin)<=6 && CombatQueries.Visible(transform,Target,origin))candidate=Target;
                if(candidate && (!candidate.CanStartPull(transform) || PartyController.SafeAt(candidate.transform.position)))candidate=null;
                Target=candidate;chargeTime=heldTime;
                var flight=GetComponent<HoAndTheBells.Player.YarnAnchorFlight>();
                if(Target is HoAndTheBells.World.YarnAnchor previewAnchor)flight?.PreviewAnchor(previewAnchor,Ready);else flight?.HidePreview();
                Focus(Mathf.Clamp01(heldTime/settings.yarnChargeSeconds));ShowAim();
            }
            if(released)
            {
                if(Charging && Ready && CombatQueries.Visible(transform,Target,Camera.main.transform.position))
                {
                    if(Target is HoAndTheBells.World.YarnAnchor anchor)
                    {
                        GetComponent<HoAndTheBells.Player.YarnAnchorFlight>()?.Launch(anchor);cooldownUntil=Time.time+1;CancelCharge();return;
                    }
                    Pulling=true;Charging=false;pullTime=0;
                    pullDuration=Mathf.Max(1.5f,Vector3.Distance(transform.position,Target.transform.position)/12+.5f);
                    Target.BeginPull();fighter.Sound(settings.yarnClip,.7f);if(line)line.enabled=true;
                }
                else CancelCharge();
                Focus(0);if(aimLabel)aimLabel.gameObject.SetActive(false);
            }
            else if(!held && Charging)CancelCharge();
        }
        private void AdvancePull(float dt)
        {
            pullTime+=dt;
            if(!Target || !Target.IsAlive || pullTime>pullDuration){EndPull();return;}
            Vector3 hand=transform.position+transform.right*.25f+Vector3.up*.85f;
            if(line)
            {
                float travel=Mathf.Clamp01(pullTime/.12f);var end=Vector3.Lerp(hand,Target.AimPoint,travel);
                for(int i=0;i<line.positionCount;i++)
                {float t=(float)i/(line.positionCount-1);line.SetPosition(i,Vector3.Lerp(hand,end,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*-.13f));}
            }
            if(pullTime<.12f)return;
            var destination=transform.position+transform.forward*1.5f;
            if(PartyController.SafeAt(destination) || !CombatQueries.Visible(transform,Target,hand)){EndPull();return;}
            Target.PullTowards(destination,dt);
            if(Vector3.Distance(Target.transform.position,destination)<.18f)EndPull();
        }
        private void Focus(float value)
        {
            if(firstPerson && baseFov<=0)baseFov=firstPerson.Lens.FieldOfView;
            if(firstPerson)firstPerson.Lens.FieldOfView=Mathf.Lerp(baseFov,baseFov*.75f,value);
            bool visual=GamePreferences.AimDistortion;
            if(effects)effects.weight=visual?value:0;
            if(distortion!=null)distortion.intensity.value=-.12f;
            if(vignette!=null)vignette.intensity.value=.15f;
        }
        private void ShowAim()
        {
            if(!aimLabel)return;aimLabel.gameObject.SetActive(true);
            aimLabel.color=Ready?new Color(.5f,1,.65f):new Color(1,.85f,.4f);
            string range="Alcance: "+AvailableRange.ToString("0.0")+" / "+settings.yarnMaxRange.ToString("0")+" m";
            aimLabel.text=Target?(Ready?(Target is HoAndTheBells.World.YarnAnchor?"Solte para subir pelo brilho":"Solte para puxar"):"Alvo fora do alcance carregado")+" · "+range:
                range+" · Mire em inimigo ou prendedor; para o brilho, entre no círculo amarelo";
        }
        private void CancelCharge()
        {GetComponent<HoAndTheBells.Player.YarnAnchorFlight>()?.HidePreview();Charging=false;heldTime=chargeTime=0;if(!Pulling)Target=null;Focus(0);if(aimLabel)aimLabel.gameObject.SetActive(false);}
        private void EndPull()
        {
            if(Target)Target.EndPull();Pulling=false;Target=null;cooldownUntil=Time.time+(settings?settings.yarnCooldown:1);
            if(line)line.enabled=false;CancelCharge();
        }
        public void Cancel()
        {if(Pulling)EndPull();else CancelCharge();}
        private void OnDisable()=>Cancel();
        private void OnDestroy(){if(effects)Destroy(effects.gameObject);if(profile)Destroy(profile);}
    }
}
