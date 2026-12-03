using System.Linq;
using HoAndTheBells.Movement;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class ShowcaseSetup
    {
        public static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material,bool collider=true)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
            obj.transform.localScale=size;obj.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider)Object.DestroyImmediate(obj.GetComponent<Collider>());return obj;
        }
        private static void Ramp(string name,Transform root,Vector3 a,Vector3 b,float width,Material mat)
        {
            var delta=b-a;var ramp=Box(name,root,(a+b)*.5f-Vector3.up*.15f,new Vector3(width,.3f,delta.magnitude),mat);
            ramp.transform.localRotation=Quaternion.LookRotation(delta.normalized)*Quaternion.Euler(0,0,0);
        }
        public static void Build()
        {
            var previous=GameObject.Find("Cat Showcase Booth");if(previous)Object.DestroyImmediate(previous);
            var root=new GameObject("Cat Showcase Booth").transform;root.position=new Vector3(32,0,2);
            var ground=PresentationAssets.Material("BoothFloor",new Color(.28f,.42f,.43f));
            var path=PresentationAssets.Material("BoothTrack",new Color(.75f,.65f,.44f));
            var trim=PresentationAssets.Material("BoothTrim",new Color(.17f,.31f,.35f));
            Box("Cabine — piso",root,new Vector3(0,-.25f,0),new Vector3(26,.5f,24),ground);
            Box("Acesso à cabine",root,new Vector3(-16,-.25f,-5),new Vector3(13,.5f,4),ground);
            var east=GameObject.Find("East Wall");if(!east)east=GameObject.Find("East Wall — norte");if(east)
            {
                var mat=east.GetComponent<Renderer>().sharedMaterial;var parent=east.transform.parent;Object.DestroyImmediate(east);
                var south=GameObject.Find("East Wall — sul");if(south)Object.DestroyImmediate(south);
                Box("East Wall — norte",parent,new Vector3(12,1.5f,5.5f),new Vector3(.5f,3,13),mat);
                Box("East Wall — sul",parent,new Vector3(12,1.5f,-8.5f),new Vector3(.5f,3,7),mat);
            }
            Box("Partida salto",root,new Vector3(7,1.8f,1),new Vector3(4,3.6f,3),path);
            Box("Chegada salto",root,new Vector3(1,.4f,1),new Vector3(3.2f,.8f,3),path);
            Ramp("Rampa salto",root,new Vector3(8,0,-5),new Vector3(8,3.6f,-.5f),2,path);
            Ramp("Descida salto",root,new Vector3(0,.8f,1),new Vector3(-4,0,1),2,path);
            Box("Partida salto duplo",root,new Vector3(-7,1.8f,6),new Vector3(4,3.6f,3),path);
            Box("Chegada salto duplo",root,new Vector3(2.5f,.2f,6),new Vector3(4,.4f,3),path);
            Ramp("Rampa salto duplo",root,new Vector3(-8,0,-.5f),new Vector3(-8,3.6f,4.5f),2,path);
            Ramp("Descida salto duplo",root,new Vector3(4,.4f,6),new Vector3(7,0,6),2,path);
            foreach(float x in new[]{-12.5f,12.5f})
            {Box("Pilar da cabine",root,new Vector3(x,3,10.5f),new Vector3(.18f,6,.18f),trim);}
            Box("Moldura superior",root,new Vector3(0,6,10.5f),new Vector3(25,.18f,.18f),trim);
            foreach(float x in new[]{-12.5f,12.5f})Box("Guarda lateral",root,new Vector3(x,.25f,0),new Vector3(.14f,.5f,21),trim);
            var protection=new GameObject("Proteção frontal da cabine",typeof(BoxCollider));protection.transform.SetParent(root,false);
            protection.transform.localPosition=new Vector3(0,3,-10);protection.GetComponent<BoxCollider>().size=new Vector3(25,6,.1f);
            var label=new GameObject("Cabine dos gatos",typeof(TextMesh));label.transform.SetParent(root,false);label.transform.localPosition=new Vector3(0,5.8f,-11);
            var text=label.GetComponent<TextMesh>();text.text="CABINE DOS GATOS";text.fontSize=64;text.characterSize=.09f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(.9f,.85f,.65f);
            var cat=new GameObject("Gato demonstrador");cat.transform.SetParent(root,false);cat.transform.localPosition=new Vector3(-8,.03f,-7);
            var visual=new GameObject("Visual");visual.transform.SetParent(cat.transform,false);visual.transform.localScale=Vector3.one*.25f;
            PresentationSetup.ReplaceVisual(visual,0,null);
            var capsule=cat.AddComponent<CharacterController>();capsule.height=1.35f;capsule.radius=.25f;capsule.center=Vector3.up*.675f;capsule.stepOffset=.3f;capsule.skinWidth=.015f;
            var circuit=cat.AddComponent<ShowcaseCircuit>();circuit.routeRoot=root;circuit.animator=visual.GetComponent<Animator>();
            circuit.impulses=AssetDatabase.LoadAssetAtPath<AirImpulseSettings>("Assets/Settings/AirImpulse.asset");
            circuit.points=new[]{new Vector3(-2,0,-7),new Vector3(8,0,-7),new Vector3(8,0,-5),new Vector3(8,3.6f,-.5f),new Vector3(6,3.6f,1),new Vector3(2,.8f,1),new Vector3(0,.8f,1),new Vector3(-4,0,1),new Vector3(-8,0,-.5f),new Vector3(-8,3.6f,4.5f),new Vector3(-6,3.6f,6),new Vector3(1,.4f,6),new Vector3(4,.4f,6),new Vector3(7,0,6),new Vector3(10,0,6),new Vector3(10,0,-7),new Vector3(-8,0,-7)};
            circuit.modes=new[]{0,1,0,0,0,2,0,0,0,0,0,3,0,0,0,1,0};
            var console=Box("Console de aparências",root,new Vector3(0,.65f,-11),new Vector3(1.8f,1.3f,.6f),trim);
            var camera=new GameObject("Showcase Cinemachine").AddComponent<CinemachineCamera>();camera.transform.SetParent(root,false);
            camera.transform.localPosition=new Vector3(1,8,-23);camera.transform.LookAt(root.position+new Vector3(0,1.8f,1));
            camera.Priority=0;camera.Lens.FieldOfView=58;camera.Lens.NearClipPlane=.05f;camera.Lens.FarClipPlane=300;
            camera.gameObject.AddComponent<ShowcaseCameraFollow>().target=cat.transform;
            camera.enabled=false;
            var showcase=root.gameObject.AddComponent<CatShowcase>();showcase.console=console.transform;showcase.observationCamera=camera;
            showcase.appearance=visual.GetComponent<CatAppearance>();showcase.circuit=circuit;showcase.palettes=PresentationSetup.Palettes;showcase.Build();
            var island=Object.FindAnyObjectByType<VoidIsland>();var fields=new SerializedObject(island);var surfaces=fields.FindProperty("surfaces");
            var all=Object.FindObjectsByType<Collider>().Where(c=>!c.isTrigger && !c.GetComponent<CharacterController>()).ToArray();
            surfaces.arraySize=all.Length;for(int i=0;i<all.Length;i++)surfaces.GetArrayElementAtIndex(i).objectReferenceValue=all[i];fields.ApplyModifiedPropertiesWithoutUndo();
            Physics.SyncTransforms();
        }
    }
}
