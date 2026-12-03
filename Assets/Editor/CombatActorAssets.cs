using System.Linq;
using HoAndTheBells.Audio;
using HoAndTheBells.Combat;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class CombatActorAssets
    {
        public static CombatSettings Settings;
        public static int AgentType=>0;
        public static CombatSettings PrepareSettings()
        {
            const string path="Assets/Art/Combat/CombatSettings.asset";Settings=AssetDatabase.LoadAssetAtPath<CombatSettings>(path);
            if(!Settings){Settings=ScriptableObject.CreateInstance<CombatSettings>();AssetDatabase.CreateAsset(Settings,path);}
            string[] names={"Attack","Impact","Yarn","Break","Pickup"};
            foreach(string name in names)
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(CombatArtwork.Root+"/Audio/"+name+".wav");
                var sample=importer.defaultSampleSettings;sample.loadType=AudioClipLoadType.DecompressOnLoad;sample.compressionFormat=AudioCompressionFormat.PCM;sample.preloadAudioData=true;importer.defaultSampleSettings=sample;importer.forceToMono=true;importer.SaveAndReimport();
            }
            AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>(CombatArtwork.Root+"/Audio/"+name+".wav");
            Settings.attackClip=Clip("Attack");Settings.impactClip=Clip("Impact");Settings.yarnClip=Clip("Yarn");Settings.breakClip=Clip("Break");Settings.pickupClip=Clip("Pickup");
            Settings.audioOutput=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/IslandAudio.mixer").FindMatchingGroups("SFX").Single();
            EditorUtility.SetDirty(Settings);return Settings;
        }
        public static AudioSource Voice(GameObject root,bool player=false)
        {
            var voice=root.AddComponent<AudioSource>();voice.playOnAwake=false;voice.outputAudioMixerGroup=Settings.audioOutput;
            voice.spatialBlend=player?0:1;voice.dopplerLevel=0;voice.minDistance=2;voice.maxDistance=28;voice.rolloffMode=AudioRolloffMode.Linear;voice.priority=player?35:100;return voice;
        }
        public static GameObject Actor(bool enemy,CatPalette enemyPalette)
        {
            var root=new GameObject(enemy?"Gato inimigo":"Companheiro de equipe");
            var visual=new GameObject("Visual");visual.transform.SetParent(root.transform,false);visual.transform.localScale=Vector3.one*.25f;
            PresentationSetup.ReplaceVisual(visual,0,null);var appearance=visual.GetComponent<CatAppearance>();
            if(enemy){appearance.palette=enemyPalette;appearance.Apply();}
            var agent=root.AddComponent<NavMeshAgent>();agent.agentTypeID=AgentType;agent.radius=.28f;agent.height=1.35f;agent.speed=3.5f;agent.angularSpeed=360;agent.acceleration=12;agent.stoppingDistance=.5f;
            var capsule=root.AddComponent<CharacterController>();capsule.center=Vector3.up*.675f;capsule.height=1.35f;capsule.radius=.28f;capsule.skinWidth=.015f;capsule.stepOffset=.3f;capsule.enabled=false;
            var query=root.AddComponent<CapsuleCollider>();query.center=Vector3.up*.675f;query.height=1.35f;query.radius=.28f;
            var fighter=root.AddComponent<CatFighter>();fighter.settings=Settings;fighter.appearance=appearance;fighter.faction=enemy?CombatFaction.Enemy:CombatFaction.Party;fighter.voice=Voice(root);
            if(enemy)
            {
                fighter.damageOverride=1;fighter.reachOverride=1.6f;fighter.minimumInterval=1.2f;
                var brain=root.AddComponent<EnemyBrain>();brain.fighter=fighter;brain.agent=agent;brain.capsule=capsule;
                var particles=new GameObject("Puff de derrota").AddComponent<ParticleSystem>();particles.transform.SetParent(root.transform,false);particles.transform.localPosition=Vector3.up*.7f;
                var main=particles.main;main.playOnAwake=false;main.loop=false;main.duration=.6f;main.startLifetime=.6f;main.startSpeed=.8f;main.startSize=.22f;main.maxParticles=20;main.startColor=new Color(.55f,.26f,.75f,.7f);main.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=particles.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,12)});
                var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.32f;
                var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Presentation/PortalSpark.mat");brain.defeatParticles=particles;
            }
            else {root.AddComponent<PartyTarget>();root.AddComponent<CompanionFollower>();}
            GameAudioSetup.ConfigureActor(root,AssetDatabase.LoadAssetAtPath<MovementSounds>(GameAudioSetup.LibraryPath));
            string path=CombatArtwork.Root+"/"+(enemy?"Enemy":"Companion")+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);return prefab;
        }
        public static GameObject Loot(bool heart)
        {
            var root=new GameObject(heart?"Coração":"Moeda");var pickup=root.AddComponent<LootPickup>();pickup.heart=heart;pickup.settings=Settings;Voice(root);
            var visual=new GameObject("Visual",typeof(MeshFilter),typeof(MeshRenderer));visual.transform.SetParent(root.transform,false);
            if(heart)visual.GetComponent<MeshFilter>().sharedMesh=Heart();
            else
            {
                var primitive=GameObject.CreatePrimitive(PrimitiveType.Cylinder);visual.GetComponent<MeshFilter>().sharedMesh=primitive.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(primitive);
                visual.transform.localRotation=Quaternion.Euler(90,0,0);visual.transform.localScale=new Vector3(.4f,.045f,.4f);
            }
            visual.GetComponent<MeshRenderer>().sharedMaterial=CombatArtwork.Material(heart?"HeartGlow":"CoinGlow",heart?new Color(1,.12f,.28f):new Color(1,.74f,.13f),true);
            var glow=root.AddComponent<Light>();glow.color=heart?new Color(1,.2f,.3f):new Color(1,.75f,.2f);glow.range=1.3f;glow.intensity=.5f;glow.shadows=LightShadows.None;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,CombatArtwork.Root+"/"+(heart?"Heart":"Coin")+".prefab");Object.DestroyImmediate(root);return prefab;
        }
        private static Mesh Heart()
        {
            string path=CombatArtwork.Root+"/Heart.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing)return existing;
            const int count=40;var vertices=new Vector3[count*2+2];var triangles=new System.Collections.Generic.List<int>();
            for(int i=0;i<count;i++)
            {
                float t=i*Mathf.PI*2/count,x=Mathf.Pow(Mathf.Sin(t),3)*.25f;
                float y=(13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t))*.016f;
                vertices[i]=new Vector3(x,y,-.045f);vertices[count+i]=new Vector3(x,y,.045f);
            }
            vertices[count*2]=new Vector3(0,0,-.045f);vertices[count*2+1]=new Vector3(0,0,.045f);
            for(int i=0;i<count;i++)
            {int next=(i+1)%count;triangles.AddRange(new[]{count*2,next,i,count*2+1,count+i,count+next,i,next,count+next,i,count+next,count+i});}
            var mesh=new Mesh{name="Heart pickup",vertices=vertices,triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        public static GameObject Barrel(GameObject heart,GameObject coin)
        {
            var root=new GameObject("Barril quebrável");var imported=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CombatArtwork.Root+"/Barril.fbx"));
            imported.transform.SetParent(root.transform,false);
            var wood=CombatArtwork.Material("BarrelWood",new Color(.38f,.19f,.085f));var iron=CombatArtwork.Material("BarrelIron",new Color(.13f,.17f,.22f));iron.SetFloat("_Metallic",.6f);
            foreach(var renderer in imported.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterials=new[]{wood,iron};
            var collider=root.AddComponent<BoxCollider>();collider.center=Vector3.up*.4886f;collider.size=new Vector3(.7226f,.9772f,.7226f);
            var obstacle=root.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;
            var barrel=root.AddComponent<BreakableBarrel>();barrel.settings=Settings;barrel.heartPrefab=heart;barrel.coinPrefab=coin;Voice(root);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,CombatArtwork.Root+"/BreakableBarrel.prefab");Object.DestroyImmediate(root);return prefab;
        }
    }
}
