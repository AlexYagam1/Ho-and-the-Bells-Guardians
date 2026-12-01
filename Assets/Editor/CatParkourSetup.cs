using HoAndTheBells.Movement;
using HoAndTheBells.NPC;
using HoAndTheBells.Player;
using UnityEditor;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    public static class CatParkourSetup
    {
        public static AirImpulseSettings PrepareSettings()
        {
            const string path = "Assets/Settings/AirImpulse.asset";
            var settings = AssetDatabase.LoadAssetAtPath<AirImpulseSettings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<AirImpulseSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            EditorUtility.SetDirty(settings);
            const string prefab = "Assets/Prefabs/Player/AdventurePlayer.prefab";
            var player = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                Assign(player.GetComponent<AdventurePlayerMotor>(), settings);
                PrefabUtility.SaveAsPrefabAsset(player, prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            foreach (var motor in Object.FindObjectsByType<AdventurePlayerMotor>())
            {
                Assign(motor, settings);
                PrefabUtility.RecordPrefabInstancePropertyModifications(motor);
            }
            return settings;
        }

        private static void Assign(AdventurePlayerMotor motor, AirImpulseSettings settings)
        {
            var serialized = new SerializedObject(motor);
            serialized.FindProperty("airSettings").objectReferenceValue = settings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static CatParkourRoute[] Build(Transform parent)
        {
            var root = new GameObject("Elevated Cat Parkour").transform;
            root.SetParent(parent, false);
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AdventureDemo/Warm Stone.mat");
            var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AdventureDemo/Golden Steps.mat");
            var groundMaterial = GameObject.Find("Ground").GetComponent<Renderer>().sharedMaterial;
            Box(root,"North recovery floor",new Vector3(0,-0.25f,66),new Vector3(38,0.5f,36),groundMaterial);
            var routes = new CatParkourRoute[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -7 : 7;
                bool dual = i == 1;
                var course = new GameObject(dual ? "Double jump circuit" : "Jump circuit").transform;
                course.SetParent(root,false);
                Ramp(course,"Entry ramp",x,50,59,0,6f,stone);
                Box(course,"Launch platform",new Vector3(x,3f,60.5f),new Vector3(4.2f,6f,3),gold);
                float front = dual ? 67.5f : 64.4f;
                float back = dual ? 74 : 69.5f;
                float height = dual ? 3.2f : 3.5f;
                var landing = Box(course,"Landing platform",new Vector3(x,height/2,(front+back)/2),new Vector3(4.2f,height,back-front),stone);
                Ramp(course,"Exit ramp",x,back,81,height,0,stone);
                var route = course.gameObject.AddComponent<CatParkourRoute>();
                route.doubleJump = dual;
                route.launchSpeed = dual ? 2.8f : 3.4f;
                route.takeoff = Marker(course,"Takeoff",new Vector3(x,6f,61.65f));
                route.landing = Marker(course,"Landing",new Vector3(x,height,dual ? 68.1f : 65f));
                route.landingSurface = landing.GetComponent<Collider>();
                var sign = new GameObject("Course sign",typeof(TextMesh));
                sign.transform.SetParent(course,false);
                sign.transform.position = new Vector3(x,2.6f,49.5f);
                sign.transform.rotation = Quaternion.Euler(0,180,0);
                var text = sign.GetComponent<TextMesh>();
                text.text = dual ? "PULO DUPLO\nVao 5,5 m - queda longa" : "PULO\nVao 2,4 m - queda longa";
                text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
                text.characterSize = 0.18f; text.fontSize = 48;
                routes[i] = route;
            }
            return routes;
        }

        private static Transform Marker(Transform parent,string name,Vector3 position)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent,false); marker.position = position;
            return marker;
        }

        private static GameObject Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name; box.transform.SetParent(parent,false);
            box.transform.position = position; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void Ramp(Transform parent,string name,float x,float start,float end,float low,float high,Material material)
        {
            var ramp = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
            ramp.transform.SetParent(parent,false);
            var mesh = new Mesh {name = parent.name + " " + name};
            float w = 2.1f;
            mesh.vertices = new[] {
                new Vector3(x-w,-0.02f,start),new Vector3(x+w,-0.02f,start),
                new Vector3(x-w,low,start),new Vector3(x+w,low,start),
                new Vector3(x-w,-0.02f,end),new Vector3(x+w,-0.02f,end),
                new Vector3(x-w,high,end),new Vector3(x+w,high,end)};
            mesh.triangles = new[] {2,6,3,3,6,7,0,1,4,1,5,4,0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5};
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // Persist procedural geometry: an unsaved Mesh reference disappears when reopening the scene.
            string path = "Assets/Navigation/Cats/" + parent.name + " " + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh,existing); Object.DestroyImmediate(mesh); mesh = existing; EditorUtility.SetDirty(mesh); }
            else AssetDatabase.CreateAsset(mesh,path);
            ramp.GetComponent<MeshFilter>().sharedMesh = mesh;
            ramp.GetComponent<MeshCollider>().sharedMesh = mesh;
            ramp.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
