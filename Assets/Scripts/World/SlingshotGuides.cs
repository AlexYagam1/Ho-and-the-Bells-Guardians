using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoAndTheBells.World
{
    public sealed class SlingshotGuides : MonoBehaviour
    {
        private sealed class Drawing
        {
            public GameObject node;
            public Mesh mesh;
            public Material material;
            public readonly List<Vector3> vertices=new List<Vector3>();
            public readonly List<int> indices=new List<int>();
            public Drawing(string name,Transform parent,Color color)
            {
                node=new GameObject(name);node.layer=2;node.transform.SetParent(parent,false);
                mesh=new Mesh {name=name};mesh.MarkDynamic();node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetFloat("_Cull",0);material.SetColor("_BaseColor",color);renderer.sharedMaterial=material;
            }
            public void Begin(){vertices.Clear();indices.Clear();}
            public void Dash(Vector3 a,Vector3 b,float width,bool ground)
            {
                var direction=b-a;if(direction.sqrMagnitude<.00001f)return;
                var side=Vector3.Cross(direction,ground?Vector3.up:Camera.main.transform.forward).normalized*width;
                int n=vertices.Count;vertices.Add(a-side);vertices.Add(a+side);vertices.Add(b-side);vertices.Add(b+side);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);
            }
            public void End(){mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();}
            public void Dispose(){if(mesh)Destroy(mesh);if(material)Destroy(material);}
        }
        private Drawing sector,aim;
        private SlingshotSite site;
        private Transform owner;
        public int SectorVertices=>sector?.mesh.vertexCount??0;
        public void Show(SlingshotSite value,Transform player)
        {
            site=value;owner=player;
            if(sector==null)
            {
                sector=new Drawing("Setor tracejado do estilingue",transform,new Color(1,.82f,.2f));
                aim=new Drawing("Destino e arco tracejados",transform,Color.cyan);
            }
            gameObject.SetActive(true);sector.Begin();
            foreach(float radius in new[]{site.settings.minRange,site.settings.maxRange})
            {
                int dashes=Mathf.Max(12,Mathf.CeilToInt(radius*site.settings.coneAngle*Mathf.Deg2Rad/1.3f));
                for(int i=0;i<dashes;i++)
                {
                    float a=Mathf.Lerp(-site.settings.coneAngle*.5f,site.settings.coneAngle*.5f,(float)i/dashes);
                    float b=Mathf.Lerp(-site.settings.coneAngle*.5f,site.settings.coneAngle*.5f,(i+.56f)/dashes);
                    GroundDash(sector,site.launch.position+Direction(a)*radius,site.launch.position+Direction(b)*radius,.09f);
                }
            }
            foreach(float angle in new[]{-site.settings.coneAngle*.5f,site.settings.coneAngle*.5f})
            {
                var direction=Direction(angle);
                for(float radius=site.settings.minRange;radius<site.settings.maxRange;radius+=1.3f)
                    GroundDash(sector,site.launch.position+direction*radius,site.launch.position+direction*Mathf.Min(radius+.75f,site.settings.maxRange),.09f);
            }
            sector.End();aim.Begin();aim.End();
        }
        private Vector3 Direction(float angle)=>Quaternion.AngleAxis(angle,Vector3.up)*site.transform.forward;
        private bool Terrain(Vector3 point,out Vector3 result)
        {
            point.y=site.launch.position.y+40;result=default;
            if(!SlingshotTrajectory.Ground(point,110,owner,out var hit) || hit.normal.y<.5f)return false;
            result=hit.point+Vector3.up*.05f;return true;
        }
        private void GroundDash(Drawing drawing,Vector3 a,Vector3 b,float width)
        {if(Terrain(a,out var from) && Terrain(b,out var to) && Mathf.Abs(from.y-to.y)<1)drawing.Dash(from,to,width,true);}
        public void Aim(Vector3 point,SlingshotArc arc,bool valid,bool hasPoint)
        {
            if(aim==null)return;aim.Begin();aim.material.SetColor("_BaseColor",valid?new Color(.2f,1,.95f):new Color(1,.24f,.15f));
            if(hasPoint)
            {
                for(int i=0;i<24;i++)
                {
                    float a=i*Mathf.PI*2/24,b=(i+.58f)*Mathf.PI*2/24;
                    GroundDash(aim,point+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*site.settings.landingRadius,
                        point+new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*site.settings.landingRadius,.065f);
                }
                if(arc.duration>0)
                {
                    int count=Mathf.Max(24,Mathf.CeilToInt((point-arc.origin).magnitude/.8f));
                    for(int i=0;i<count;i++)aim.Dash(arc.Point(arc.duration*i/count)+Vector3.up*.675f,
                        arc.Point(arc.duration*(i+.55f)/count)+Vector3.up*.675f,.055f,false);
                }
            }
            aim.End();
        }
        public void Hide(){gameObject.SetActive(false);}
        private void OnDestroy(){sector?.Dispose();aim?.Dispose();}
    }
}
