using System;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using HoAndTheBells.World;
using HoAndTheBells.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class CampaignAssets
    {
        public const string Root="Assets/Art/Campaign";
        public static T Asset<T>(string name) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(Root+"/"+name);
        public static Material Material(string name,Color color,bool glow=false)
        {
            string path=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            if(glow && Shader.Find("HoAndGrao/WovenGlow"))m.shader=Shader.Find("HoAndGrao/WovenGlow");
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.15f);m.enableInstancing=true;
            if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.5f);}EditorUtility.SetDirty(m);return m;
        }
        public static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        public static TextMesh Label(string text,Transform parent,Vector3 position,float size=.07f)
        {
            var node=new GameObject(text,typeof(TextMesh));node.transform.SetParent(parent,true);node.transform.position=position;
            var t=node.GetComponent<TextMesh>();t.text=text;t.fontSize=42;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;return t;
        }
        public static void Import()
        {
            Directory.CreateDirectory(Root);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string path=Root+"/Workbench.fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.importAnimation=false;importer.isReadable=true;importer.SaveAndReimport();
            foreach(var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),Material("Workbench_"+m.name.Replace('.','_'),m.name.Contains("Livro")?new Color(.87f,.77f,.54f):new Color(.3f,.16f,.09f)));
            importer.SaveAndReimport();
            Hero("grao","Grão",true,"01_Ardosia");Hero("ho","Ho",false,"02_Petroleo");
            Sequence("opening","O presente",40,new[]{"Ho|Queria dar à Lia uma coisa que durasse mais que um buquê.","Grão|Você já desmanchou esse cachecol três vezes.","Ho|Então ele já tem bastante história.","Morador|Seu antepassado deixou um novelo dourado. Mas o templo só desperta ao ouvir os três guizos."});
            Sequence("departure","O fio da aventura",20,new[]{"Grão|Primeiro aprendemos a voltar inteiros. Depois viramos lenda.","Ho|Combinado. Você abre caminho, eu seguro a ponta.","Morador|O rubi abrirá a primeira ilha. Os mecanismos respondem à lã e à força. Procurem a safira!"});
            Sequence("sapphire","A safira e a ameaça",20,new[]{"Ho|Um caminho escondido atrás de outro…","Grão|E marcas de lã negra. Alguém chegou antes.","Ho|Vamos voltar à vila. Precisamos saber quem deixou isso aqui."});
            Sequence("boss-intro","O Desfiador",30,new[]{"Desfiador|Três guizos. Nenhum rival. Tudo preso ao meu fio.","Ho|Você guardou tudo… e ficou sem ninguém.","Grão|Ho, conversa depois. Olha o tamanho da agulha!"});
            Sequence("temple-victory","O novelo dourado",16,new[]{"Desfiador|Eu… ainda consigo ouvir os guizos. Há quanto tempo não descansava?","Ho|Os fios escuros se foram. Você está livre.","Grão|Os três guizos abriram o templo!","Ho|O novelo dourado… Vamos levá-lo para casa."});
            Sequence("ending","O cachecol perfeito",60,new[]{"Desfiador|Eu… ainda consigo ouvir os guizos. Há quanto tempo não descansava?","Ho|Venha ouvir a vila com a gente.","Grão|Três guizos. Uma porta. Vamos buscar esse novelo!","Ho|Pensei que o fio perfeito faria o presente perfeito.","Lia|Você voltou com uma história. E trouxe todo mundo com você.","Grão|Ótimo. Agora alguém me ensina a tricotar sem furar o sofá?","Ho|Este cachecol tem um pedaço de cada um de nós.","Todos|Ho & Grão e os Guardiões dos Guizos · Obrigado por jogar!"});
            Portraits();AssetDatabase.SaveAssets();
        }
        public static void Portraits()
        {
            foreach(string id in new[]{"ho","grao"})
            {
                var character=Asset<PartyCharacter>(id+".asset");var root=new GameObject("Temporary portrait rig");root.transform.position=new Vector3(10000,3000,10000);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Combat/Enemy.prefab").GetComponent<CatFighter>().appearance;
                var visual=Object.Instantiate(source,root.transform);visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.Euler(0,180,0);character.Apply(visual);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
                var camera=new GameObject("Portrait Camera").AddComponent<Camera>();camera.transform.position=root.transform.position+new Vector3(0,1,-2.6f);camera.transform.LookAt(root.transform.position+Vector3.up*.9f);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.24f,.28f,0);camera.fieldOfView=34;camera.nearClipPlane=.02f;camera.farClipPlane=10;
                var light=new GameObject("Portrait Light").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(40,140,0);light.cullingMask=1<<31;light.intensity=2;
                var rt=new RenderTexture(180,240,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(180,240,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,180,240),0,0);image.Apply();string path=Root+"/Portrait_"+id+".png";File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=null;
                Object.DestroyImmediate(root);Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(light.gameObject);Object.DestroyImmediate(rt);Object.DestroyImmediate(image);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.alphaIsTransparency=true;importer.SaveAndReimport();character.portrait=AssetDatabase.LoadAssetAtPath<Sprite>(path);EditorUtility.SetDirty(character);
            }
        }
        private static void Hero(string id,string title,bool needle,string palette)
        {
            string path=Root+"/"+id+".asset";var c=AssetDatabase.LoadAssetAtPath<PartyCharacter>(path);if(!c){c=ScriptableObject.CreateInstance<PartyCharacter>();AssetDatabase.CreateAsset(c,path);}
            c.id=id;c.displayName=title;c.model=0;c.needle=needle;c.palette=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/"+palette+".asset");if(id=="ho")
            {
                string deepPath=Root+"/HoDeepBlue.asset";var deep=AssetDatabase.LoadAssetAtPath<CatPalette>(deepPath);if(!deep){deep=Object.Instantiate(c.palette);AssetDatabase.CreateAsset(deep,deepPath);}
                for(int i=0;i<deep.bodies.Length;i++){string materialPath=Root+"/HoBody"+i+".mat";var body=AssetDatabase.LoadAssetAtPath<Material>(materialPath);if(!body){body=new Material(c.palette.bodies[i]);AssetDatabase.CreateAsset(body,materialPath);}body.SetColor("_BaseColor",new Color(.48f,.68f,1));deep.bodies[i]=body;EditorUtility.SetDirty(body);}
                c.palette=deep;EditorUtility.SetDirty(deep);
            }
            EditorUtility.SetDirty(c);
        }
        private static void Sequence(string id,string title,float seconds,string[] lines)
        {
            var sequence=Asset<NarrativeSequence>(id+".asset");if(!sequence){sequence=ScriptableObject.CreateInstance<NarrativeSequence>();AssetDatabase.CreateAsset(sequence,Root+"/"+id+".asset");}
            sequence.id=id;sequence.title=title;sequence.seconds=seconds;sequence.lines=lines.Select(l=>{var a=l.Split('|');return new NarrativeSequence.Line{speaker=a[0],text=a[1]};}).ToArray();
            var timeline=Asset<TimelineAsset>(id+".playable");if(!timeline){timeline=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(timeline,Root+"/"+id+".playable");}
            foreach(var track in timeline.GetRootTracks().ToArray())timeline.DeleteTrack(track);
            var animation=timeline.CreateTrack<AnimationTrack>(null,"Travelling narrativo");var clip=animation.CreateClip<AnimationPlayableAsset>();clip.start=0;clip.duration=seconds;
            var anim=new AnimationClip{name=id+" Camera"};anim.SetCurve("",typeof(Transform),"localPosition.x",AnimationCurve.EaseInOut(0,-3,seconds,3));anim.SetCurve("",typeof(Transform),"localPosition.y",AnimationCurve.Linear(0,2.5f,seconds,2.2f));anim.SetCurve("",typeof(Transform),"localPosition.z",AnimationCurve.Linear(0,-6,seconds,-5));
            AssetDatabase.AddObjectToAsset(anim,timeline);((AnimationPlayableAsset)clip.asset).clip=anim;sequence.timeline=timeline;EditorUtility.SetDirty(sequence);EditorUtility.SetDirty(timeline);
        }
        public static PartyCharacter[] Roster()=>new[]{Asset<PartyCharacter>("grao.asset"),Asset<PartyCharacter>("ho.asset")}.Concat(AssetDatabase.FindAssets("t:PartyCharacter",new[]{"Assets/Settings/PartyCharacters"}).Select(g=>AssetDatabase.LoadAssetAtPath<PartyCharacter>(AssetDatabase.GUIDToAssetPath(g)))).ToArray();
        public static void Configure(CampaignScene c)
        {
            c.opening=Asset<NarrativeSequence>("opening.asset");c.departure=Asset<NarrativeSequence>("departure.asset");c.sapphire=Asset<NarrativeSequence>("sapphire.asset");c.bossIntro=Asset<NarrativeSequence>("boss-intro.asset");c.ending=Asset<NarrativeSequence>("ending.asset");
            c.templeVictory=Asset<NarrativeSequence>("temple-victory.asset");
            c.voices=Enumerable.Range(0,6).Select(i=>Asset<AudioClip>("Meow"+i+".wav")).ToArray();c.gameplay=AssetDatabase.LoadAssetAtPath<CombatSettings>("Assets/Art/Combat/CombatSettings.asset").audioOutput;
            c.calmMusic=Asset<AudioClip>("Calm.wav");c.bossMusic=Asset<AudioClip>("Tension.wav");c.finalMusic=Asset<AudioClip>("Finale.wav");
            c.ambience=AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>("Assets/Audio/IslandAudio.mixer").FindMatchingGroups("Ambience").FirstOrDefault();
        }
        public static ParticleSystem Sparks(Transform parent,Vector3 localPosition,Color color)
        {
            var node=new GameObject("Fios luminosos");node.transform.SetParent(parent,false);node.transform.localPosition=localPosition;
            var particles=node.AddComponent<ParticleSystem>();var main=particles.main;main.startLifetime=2;main.startSpeed=.4f;main.startSize=.06f;main.startColor=color;main.maxParticles=60;
            var emission=particles.emission;emission.rateOverTime=12;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=1;
            string path=Root+"/Particles.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",Color.white);material.SetFloat("_Surface",1);material.SetFloat("_ZWrite",0);material.SetFloat("_SrcBlend",5);material.SetFloat("_DstBlend",10);material.renderQueue=3000;material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");EditorUtility.SetDirty(material);particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;return particles;
        }
    }
}
