using UnityEngine;
namespace HoAndTheBells.Combat
{
    [RequireComponent(typeof(DesfiadorBoss))]
    public sealed class BossWarningFill:MonoBehaviour
    {
        public Material material;
        private DesfiadorBoss boss;
        private Mesh mesh;
        private GameObject visual;
        private MeshRenderer display;
        private void Start()
        {
            boss=GetComponent<DesfiadorBoss>();visual=new GameObject("Área vermelha do golpe");
            mesh=new Mesh{name="Área de perigo"};visual.AddComponent<MeshFilter>().sharedMesh=mesh;display=visual.AddComponent<MeshRenderer>();display.sharedMaterial=material;display.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;display.receiveShadows=false;
        }
        private void LateUpdate()
        {
            if(!boss || !display)return;var line=boss.telegraph;display.enabled=line && line.enabled && line.positionCount>=3;
            if(!display.enabled)return;int count=line.positionCount;var vertices=new Vector3[count+1];var indices=new int[count*3];
            for(int i=0;i<count;i++){vertices[i+1]=line.GetPosition(i)-Vector3.up*.02f;vertices[0]+=vertices[i+1]/count;indices[i*3]=0;indices[i*3+1]=i+1;indices[i*3+2]=(i+1)%count+1;}
            mesh.Clear();mesh.vertices=vertices;mesh.triangles=indices;mesh.RecalculateBounds();
        }
        private void OnDestroy(){if(visual)Destroy(visual);if(mesh)Destroy(mesh);}
    }
}
