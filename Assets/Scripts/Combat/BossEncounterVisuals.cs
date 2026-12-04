using UnityEngine;
namespace HoAndTheBells.Combat
{
    public static class BossEncounterVisuals
    {
        public static LineRenderer Line(string name,Transform parent,Material material,float width)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.startWidth=line.endWidth=width;
            line.useWorldSpace=true;line.numCapVertices=3;line.enabled=false;return line;
        }
        public static void Circle(LineRenderer line,Vector3 center,float radius)
        {
            line.enabled=true;line.loop=true;line.positionCount=96;
            for(int i=0;i<96;i++){float a=i*Mathf.PI*2/96;line.SetPosition(i,center+new Vector3(Mathf.Cos(a)*radius,.055f,Mathf.Sin(a)*radius));}
        }
        public static void Burst(Vector3 point,Color color,Material material,int count,float speed)
        {
            var go=new GameObject("Fios do coliseu");go.transform.position=point;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.duration=.4f;main.startLifetime=.7f;main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.3f,speed);main.startSize=new ParticleSystem.MinMaxCurve(.08f,.28f);main.startColor=color;main.gravityModifier=.3f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.stopAction=ParticleSystemStopAction.Destroy;
            var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.4f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;ps.Play();
        }
    }
}
