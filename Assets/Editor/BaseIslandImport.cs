using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    public static class BaseIslandImport
    {
        public const string Art = "Assets/Art/World/BaseIsland";
        [Serializable] public sealed class Source { public Piece[] assets; public Paint[] materials; public float scale, reference_height; }
        [Serializable] public sealed class Piece { public string name; public string[] materials; public float[] size; }
        [Serializable] public sealed class Paint { public string name; public float[] color; }
        public static void Import(string only = null)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Folder("Assets/Materials/World/BaseIsland");
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(Art + "/source-manifest.json"));
            var pieces = source.assets.Where(a => only == null || a.name == only).ToArray();
            var used = pieces.SelectMany(a => a.materials).Distinct().ToArray();
            foreach (var paint in source.materials.Where(m => used.Contains(m.name)))
            {
                var material = Material(paint.name);
                material.SetColor("_BaseColor", new Color(paint.color[0], paint.color[1], paint.color[2], paint.color[3]).gamma);
                material.SetFloat("_Smoothness", .15f);
                EditorUtility.SetDirty(material);
            }
            foreach (var piece in pieces)
            {
                string path = Art + "/" + piece.name + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.globalScale = 1;
                importer.importAnimation = false;
                importer.isReadable = true;
                importer.importCameras = importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var name in piece.materials.Distinct())
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), Material(name));
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
        private static Material Material(string name)
        {
            string path = "Assets/Materials/World/BaseIsland/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        public static GameObject Model(string name, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/" + name + ".fbx"));
            go.name = name; go.transform.SetParent(parent, false);
            return go;
        }
        public static void MeshColliders(GameObject root)
        {
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>())
            {
                var collider = mesh.GetComponent<MeshCollider>();
                if (collider == null) collider = mesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
            }
        }
    }
}
