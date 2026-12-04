using System.Linq;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.Player;
using HoAndTheBells.World;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class LevelOneActors
    {
        public static RailPuzzle Puzzle(Transform parent,Vector3 position,string name)
        {
            var root=new GameObject(name);root.transform.SetParent(parent,false);root.transform.position=position;
            var model=LevelOneAssets.Model("PullPuzzle",root.transform);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var puzzle=root.AddComponent<RailPuzzle>();puzzle.movingBone=model.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Vertical");
            var renderer=model.GetComponentInChildren<SkinnedMeshRenderer>();renderer.updateWhenOffscreen=true;puzzle.visual=renderer;
            var fixedCollider=new GameObject("Trilho fixo").AddComponent<BoxCollider>();fixedCollider.transform.SetParent(root.transform,false);
            fixedCollider.center=new Vector3(0,.035f,1.85f);fixedCollider.size=new Vector3(1.15f,.14f,4.85f);
            var mover=new GameObject("Peça móvel");mover.transform.SetParent(puzzle.movingBone,false);
            var boneScale=puzzle.movingBone.lossyScale;mover.transform.localScale=new Vector3(1/boneScale.x,1/boneScale.y,1/boneScale.z);
            mover.transform.rotation=Quaternion.identity;mover.transform.position=position;
            puzzle.movingCollider=mover.AddComponent<BoxCollider>();puzzle.movingCollider.center=new Vector3(0,1.65f,0);puzzle.movingCollider.size=new Vector3(1.12f,3.5f,1.05f);
            var grip=new GameObject("Prendedor da lã");grip.transform.SetParent(mover.transform,false);grip.transform.localPosition=new Vector3(0,.65f,.48f);
            var gripCollider=grip.AddComponent<SphereCollider>();gripCollider.radius=.29f;puzzle.gripCollider=gripCollider;puzzle.handle=grip.transform;
            var label=new GameObject("Estado do mecanismo",typeof(TextMesh));label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,3.9f,2);
            puzzle.label=label.GetComponent<TextMesh>();puzzle.label.fontSize=40;puzzle.label.characterSize=.045f;puzzle.label.anchor=TextAnchor.MiddleCenter;
            puzzle.sounds=AssetDatabase.LoadAssetAtPath<CombatSettings>("Assets/Art/Combat/CombatSettings.asset");puzzle.voice=root.AddComponent<AudioSource>();puzzle.voice.playOnAwake=false;puzzle.voice.spatialBlend=1;puzzle.voice.outputAudioMixerGroup=puzzle.sounds.audioOutput;
            var end=GameObject.CreatePrimitive(PrimitiveType.Cylinder);end.name="Encaixe final";end.transform.SetParent(root.transform,false);end.transform.localPosition=new Vector3(0,.08f,puzzle.travel);end.transform.localScale=new Vector3(1.4f,.06f,1.4f);Object.DestroyImmediate(end.GetComponent<Collider>());end.GetComponent<Renderer>().sharedMaterial=LevelOneAssets.Mat("PuzzleGoal",new Color(.15f,.8f,.5f));
            return puzzle;
        }
        public static SlingshotSite Sling(Transform parent,Vector3 point,Quaternion rotation,CharacterController capsule)
        {
            var root=new GameObject("Estilingue livre");root.transform.SetParent(parent,false);root.transform.SetPositionAndRotation(point,rotation);
            var site=root.AddComponent<SlingshotSite>();site.settings=AssetDatabase.LoadAssetAtPath<SlingshotSettings>("Assets/Settings/SlingshotSettings.asset");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/World/Slingshot/Slingshot.fbx"));model.transform.SetParent(root.transform,false);
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            foreach(var f in model.GetComponentsInChildren<MeshFilter>())
            {
                bool rope=f.name.StartsWith("Linha");f.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/World/Slingshot/"+(rope?"LinhaLa":"Madeira")+".mat");
                if(rope)site.rope=f;else f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
            site.approach=Marker("Aproximação",root.transform,new Vector3(0,0,-1));site.launch=Marker("Lançamento",root.transform,new Vector3(0,0,-2.25f));
            Physics.SyncTransforms();
            foreach(var anchor in new[]{site.approach,site.launch})
            {
                if(Physics.Raycast(anchor.position+Vector3.up*30,Vector3.down,out var ground,70,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))anchor.position=ground.point-Vector3.up*(capsule.center.y-capsule.height/2)+Vector3.up*.025f;
            }
            site.interaction=Marker("Centro da corda",root.transform,Vector3.zero);site.interaction.position=site.rope.GetComponent<Renderer>().bounds.center;
            var trigger=site.interaction.gameObject.AddComponent<SphereCollider>();trigger.radius=.32f;trigger.isTrigger=true;site.interaction.gameObject.AddComponent<AimInteractionSurface>().target=site;return site;
        }
        private static Transform Marker(string name,Transform parent,Vector3 local)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;}
        public static void Gem(Transform parent,Vector3 ground)
        {
            var root=new GameObject("Pedestal da safira");root.transform.SetParent(parent,false);root.transform.position=ground;
            var baseObject=GameObject.CreatePrimitive(PrimitiveType.Cylinder);baseObject.name="Pedestal";Object.DestroyImmediate(baseObject.GetComponent<Collider>());baseObject.AddComponent<MeshCollider>().sharedMesh=baseObject.GetComponent<MeshFilter>().sharedMesh;baseObject.transform.SetParent(root.transform,false);baseObject.transform.localPosition=Vector3.up*.2f;baseObject.transform.localScale=new Vector3(1.4f,.2f,1.4f);baseObject.GetComponent<Renderer>().sharedMaterial=LevelOneAssets.Mat("Pedestal",new Color(.48f,.52f,.56f));
            var definition=LevelOneAssets.Gem("Sapphire");var visual=Object.Instantiate(definition.model,root.transform);visual.name="Safira";visual.transform.localPosition=Vector3.up*1.25f;
            var glow=visual.AddComponent<Light>();glow.color=definition.color;glow.range=3;glow.intensity=.8f;glow.shadows=LightShadows.None;
            var pickup=root.AddComponent<GemPickup>();pickup.gem=definition;pickup.visual=visual.transform;
            var text=new GameObject("Safira já coletada",typeof(TextMesh));text.transform.SetParent(root.transform,false);text.transform.localPosition=Vector3.up*1.2f;
            pickup.collectedLabel=text.GetComponent<TextMesh>();pickup.collectedLabel.text="SAFIRA JÁ COLETADA";pickup.collectedLabel.fontSize=36;pickup.collectedLabel.characterSize=.045f;pickup.collectedLabel.anchor=TextAnchor.MiddleCenter;text.SetActive(false);
        }
    }
}
