using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoAndTheBells.Combat
{
    // One mesh for the entire dashed perimeter; each dash follows the ground beneath it.
    [RequireComponent(typeof(YarnAbility))]
    public sealed class YarnRangeIndicator : MonoBehaviour
    {
        public float Radius {get;private set;}
        public bool Visible=>visual && visual.activeSelf;
        private YarnAbility ability;
        private GameObject visual;
        private Mesh mesh;
        private Material material;
        private float nextUpdate;
        private readonly RaycastHit[] hits=new RaycastHit[32];
        private readonly List<Vector3> vertices=new List<Vector3>(384);
        private readonly List<int> triangles=new List<int>(576);
        private void Awake()
        {
            ability=GetComponent<YarnAbility>();
            visual=new GameObject("Alcance tracejado da lã");visual.layer=2;
            mesh=new Mesh {name="Perímetro do grab"};mesh.MarkDynamic();
            visual.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=visual.AddComponent<MeshRenderer>();
            material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetFloat("_Cull",0);material.renderQueue=2450;renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            visual.SetActive(false);
        }
        private void LateUpdate()
        {
            bool show=ability && ability.Charging && ability.isActiveAndEnabled;
            visual.SetActive(show);if(!show)return;
            material.SetColor("_BaseColor",ability.Target?(ability.Ready?new Color(.3f,1,.95f):new Color(1,.28f,.12f)):new Color(1,.82f,.18f));
            if(Time.unscaledTime<nextUpdate)return;nextUpdate=Time.unscaledTime+.04f;
            Radius=ability.AvailableRange;vertices.Clear();triangles.Clear();
            int dashes=Mathf.Clamp(Mathf.CeilToInt(2*Mathf.PI*Radius/1.4f),24,112);
            float width=Mathf.Lerp(.075f,.16f,ability.Charge);
            for(int i=0;i<dashes;i++)
            {
                float a=2*Mathf.PI*i/dashes,b=2*Mathf.PI*(i+.55f)/dashes;
                var da=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var db=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                if(!Ground(transform.position+da*Radius,out var pa) || !Ground(transform.position+db*Radius,out var pb))continue;
                // Reject a dash that would bridge different ledges or a vertical wall.
                if(Mathf.Abs(pa.y-pb.y)>1)continue;
                int v=vertices.Count;
                vertices.Add(pa-da*width);vertices.Add(pa+da*width);vertices.Add(pb-db*width);vertices.Add(pb+db*width);
                triangles.Add(v);triangles.Add(v+2);triangles.Add(v+1);
                triangles.Add(v+1);triangles.Add(v+2);triangles.Add(v+3);
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
        }
        private bool Ground(Vector3 point,out Vector3 ground)
        {
            point.y=transform.position.y+5;float nearest=float.PositiveInfinity;ground=default;
            int count=Physics.RaycastNonAlloc(point,Vector3.down,hits,16,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if(hit.distance>=nearest || hit.normal.y<.5f || hit.collider.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<CombatTarget>() || hit.collider.attachedRigidbody)continue;
                nearest=hit.distance;ground=hit.point+Vector3.up*.045f;
            }
            return nearest<float.PositiveInfinity;
        }
        private void OnDisable(){if(visual)visual.SetActive(false);}
        private void OnDestroy(){if(visual)Destroy(visual);if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}
