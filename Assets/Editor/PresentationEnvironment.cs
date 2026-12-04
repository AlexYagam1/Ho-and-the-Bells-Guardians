using System.Linq;
using HoAndTheBells.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PresentationEnvironment
    {
        public static void Portals(Material material)
        {
            foreach(var site in Object.FindObjectsByType<IslandPortalSite>())
            {
                var surface=site.transform.Find("Portal Surface");if(!surface)continue;
                if(site.gameObject.scene.name=="BaseIsland")
                {
                    // The island already has a mesh fitted to both panels of the authored recess.
                    surface.localPosition=Vector3.zero;surface.localRotation=Quaternion.identity;surface.localScale=Vector3.one;
                    surface.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(BaseIslandImport.Art+"/PortalCavitySurface.asset");
                }
                else
                {
                    surface.localScale=new Vector3(1.8f,2.4f,1);
                    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    surface.GetComponent<MeshFilter>().sharedMesh=quad.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(quad);
                }
                surface.GetComponent<Renderer>().sharedMaterial=material;surface.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                var old=site.transform.Find("Portal Particles");if(old)Object.DestroyImmediate(old.gameObject);
                var particles=new GameObject("Portal Particles").AddComponent<ParticleSystem>();particles.transform.SetParent(site.transform,false);
                var bounds=surface.GetComponent<Renderer>().bounds;
                particles.transform.position=bounds.center-site.transform.forward*.12f;particles.transform.localRotation=Quaternion.identity;
                particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=particles.main;main.loop=true;main.startLifetime=2;main.startSpeed=.18f;main.startSize=.065f;main.maxParticles=96;
                main.startColor=new ParticleSystem.MinMaxGradient(new Color(.25f,.8f,1,.8f),new Color(.65f,.9f,1,.9f));main.cullingMode=ParticleSystemCullingMode.Pause;
                var emission=particles.emission;emission.rateOverTime=28;
                var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=1;shape.radiusThickness=.08f;shape.scale=new Vector3(bounds.size.x*.48f,bounds.size.y*.48f,1);
                var life=particles.colorOverLifetime;life.enabled=true;
                var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.cyan,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.2f),new GradientAlphaKey(0,1)});life.color=gradient;
                var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=PresentationAssets.Spark();
                renderer.shadowCastingMode=ShadowCastingMode.Off;particles.Play();
            }
        }
        private static int Layer(string name)
        {
            int existing=LayerMask.NameToLayer(name);if(existing>=0)return existing;
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);var layers=tags.FindProperty("layers");
            for(int i=20;i<32;i++)if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
            {layers.GetArrayElementAtIndex(i).stringValue=name;tags.ApplyModifiedPropertiesWithoutUndo();return i;}
            return 0;
        }
        private static GameObject DecorationPrefab(bool grass,int variant,int layer)
        {
            string path=PresentationAssets.Root+"/"+(grass?"Grass":"Rock")+variant+".prefab";
            var old=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(old)return old;
            var root=new GameObject((grass?"Matinho ":"Pedra ")+(variant+1));root.layer=layer;
            var mat=PresentationAssets.Material(grass?"GrassColor"+variant:"RockColor"+variant,
                grass?new Color(.27f+variant*.04f,.48f+variant*.04f,.25f):new Color(.43f+variant*.04f,.47f+variant*.03f,.48f+variant*.02f));
            // LODGroup selects the crossfade variant per renderer; forcing it on the material clips steady LODs.
            mat.DisableKeyword("LOD_FADE_CROSSFADE");
            var renderers=new MeshRenderer[2];
            for(int i=0;i<2;i++)
            {
                var obj=new GameObject(i==0?"Detalhado":"Distante",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(root.transform,false);obj.layer=layer;
                obj.GetComponent<MeshFilter>().sharedMesh=grass?PresentationAssets.Grass(variant,i==1):PresentationAssets.Rock(variant,i==1);
                renderers[i]=obj.GetComponent<MeshRenderer>();renderers[i].sharedMaterial=mat;
                if(grass)renderers[i].shadowCastingMode=ShadowCastingMode.Off;
            }
            var lod=root.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.CrossFade;lod.animateCrossFading=true;
            lod.SetLODs(new[]{new LOD(.035f,new Renderer[]{renderers[0]}),new LOD(grass ? .008f : .003f,new Renderer[]{renderers[1]})});lod.RecalculateBounds();
            if(!grass){var collider=root.AddComponent<SphereCollider>();collider.center=Vector3.up*.25f;collider.radius=.58f;}
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);return prefab;
        }
        public static void Decorate()
        {
            var previous=Object.FindObjectsByType<Transform>().FirstOrDefault(t=>t.name.StartsWith("Meadow Decoration"));if(previous)Object.DestroyImmediate(previous.gameObject);
            var root=new GameObject("Meadow Decoration").transform;var ground=GameObject.Find("IslandGround").GetComponentInChildren<MeshCollider>();
            var tree=GameObject.Find("GreatTree");var site=Object.FindAnyObjectByType<IslandPortalSite>();
            var rocks=new GameObject[3];var grass=new GameObject[3];int rockLayer=Layer("AmbientRocks"),grassLayer=Layer("AmbientGrass");
            for(int i=0;i<3;i++){rocks[i]=DecorationPrefab(false,i,rockLayer);grass[i]=DecorationPrefab(true,i,grassLayer);}
            var random=new System.Random(613);int planted=0,placed=0;var rockPoints=new System.Collections.Generic.List<Vector3>();
            for(int attempt=0;attempt<6000 && (planted<180 || placed<40);attempt++)
            {
                bool stone=placed<40 && (attempt%5==0 || planted>=180);
                float x=(float)random.NextDouble()*64-32,z=(float)random.NextDouble()*111-38;
                if(!stone && rockPoints.Count>0 && planted%3!=0)
                {
                    var center=rockPoints[random.Next(rockPoints.Count)];float angle=(float)random.NextDouble()*Mathf.PI*2,radius=1.2f+(float)random.NextDouble()*2;
                    x=center.x+Mathf.Cos(angle)*radius;z=center.z+Mathf.Sin(angle)*radius;
                }
                else if(!stone)x=(random.Next(2)==0?-1:1)*(6+(float)random.NextDouble()*10);
                if(Mathf.Abs(x)<5.2f)continue;
                if(!ground.Raycast(new Ray(new Vector3(x,120,z),Vector3.down),out var hit,220))continue;
                if(Vector3.Angle(hit.normal,Vector3.up)>35 || Vector3.Distance(hit.point,site.arrival.position)<11 || Vector3.Distance(hit.point,site.entrance.position)<11)continue;
                if(tree && Vector3.Distance(hit.point,tree.transform.position)<18)continue;
                var prefab=stone?rocks[placed%3]:grass[planted%3];
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);obj.transform.SetParent(root,false);obj.transform.position=hit.point;
                obj.transform.rotation=Quaternion.FromToRotation(Vector3.up,hit.normal)*Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                float scale=stone ? .55f+(float)random.NextDouble()*.9f : .65f+(float)random.NextDouble()*.6f;obj.transform.localScale=Vector3.one*scale;
                if(stone){placed++;rockPoints.Add(hit.point);}else planted++;
            }
            root.gameObject.name=$"Meadow Decoration ({placed} pedras, {planted} matinhos)";
            foreach(var camera in Object.FindObjectsByType<Camera>())
            {
                var distances=camera.layerCullDistances;distances[grassLayer]=65;distances[rockLayer]=130;camera.layerCullDistances=distances;
            }
        }
        public static void Culling()
        {
            foreach(var camera in Object.FindObjectsByType<Camera>())
            {
                camera.useOcclusionCulling=true;
                if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="BaseIsland")
                {
                    var config=camera.GetComponent<HoAndTheBells.Player.CameraRenderDistances>();
                    if(!config)config=camera.gameObject.AddComponent<HoAndTheBells.Player.CameraRenderDistances>();
                    config.Apply();
                }
            }
            foreach(var renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                if(renderer.GetComponentInParent<HoAndTheBells.Combat.BossMovingPart>() || renderer.GetComponentInParent<HoAndTheBells.Combat.BossBombDispenser>() || renderer.GetComponentInParent<HoAndTheBells.World.CampaignPropMotion>() || renderer.GetComponentInParent<HoAndTheBells.World.CampaignBook>() || renderer.GetComponentInParent<HoAndTheBells.Combat.DesfiadorBoss>() || renderer.GetComponentInParent<HoAndTheBells.World.RaisingPuzzleStairs>() || renderer.GetComponentInParent<HoAndTheBells.World.GemPickup>() || renderer.GetComponentInParent<HoAndTheBells.World.GemPortalRelic>())
                {GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)&~(StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic));continue;}
                var sling=renderer.GetComponentInParent<HoAndTheBells.World.SlingshotSite>();
                if(sling && sling.rope && renderer.gameObject==sling.rope.gameObject)
                {GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)&~(StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic));continue;}
                if(renderer.gameObject.layer==LayerMask.NameToLayer("AmbientGrass") || renderer.GetComponentInParent<IslandPortalSite>() || renderer.GetComponentInParent<HoAndTheBells.Combat.CombatTarget>() || renderer.GetComponentInParent<HoAndTheBells.Combat.LootPickup>())
                {GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)&~(StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic));continue;}
                if(renderer.GetComponentInParent<ParticleSystem>() || renderer.GetComponentInParent<HoAndTheBells.NPC.CatAppearance>() || renderer.GetComponentInParent<TextMesh>())continue;
                if(renderer.sharedMaterial && renderer.sharedMaterial.renderQueue<2500 && !renderer.name.StartsWith("Matinho"))
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,GameObjectUtility.GetStaticEditorFlags(renderer.gameObject)|StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic);
            }
        }
    }
}
