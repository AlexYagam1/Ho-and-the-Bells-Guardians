using System;
using System.IO;
using System.Linq;
using HoAndTheBells.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace HoAndTheBells.Editor
{
    public static class LevelOneAssets
    {
        public const string Root="Assets/Art/World/LevelOne";
        public static Material Mat(string name,Color color,bool gem=false)
        {
            string path=Root+"/Mat_"+Safe(name)+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",gem?.65f:.08f);mat.enableInstancing=true;
            if(gem){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*.45f);}
            EditorUtility.SetDirty(mat);return mat;
        }
        private static string Safe(string name)=>string.Concat(name.Select(c=>char.IsLetterOrDigit(c)?c:'_'));
        public static void Import()
        {
            var manifest=JObject.Parse(File.ReadAllText(Root+"/level-one-source.json"));
            var materials=manifest["materials"].Children<JProperty>().ToDictionary(p=>p.Name,p=>
            {var a=p.Value.Values<float>().ToArray();return Mat(p.Name,new Color(a[0],a[1],a[2],a[3]),p.Name.StartsWith("Gem"));});
            foreach(string file in Directory.GetFiles(Root,"*.fbx"))
            {
                string path=file.Replace('\\','/');AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;importer.importAnimation=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
                foreach(var material in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                    if(materials.TryGetValue(material.name,out var replacement))importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),material.name),replacement);
                importer.SaveAndReimport();
            }
            foreach(var id in new[]{"Ruby","Sapphire","Emerald"})Gem(id);
            Rocks();AssetDatabase.SaveAssets();
        }
        public static GameObject Model(string name,Transform parent=null)
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+name+".fbx"));
            if(parent)model.transform.SetParent(parent,false);model.name=name;return model;
        }
        public static GemDefinition Gem(string name)
        {
            string path=Root+"/"+name+".asset";var gem=AssetDatabase.LoadAssetAtPath<GemDefinition>(path);
            if(!gem){gem=ScriptableObject.CreateInstance<GemDefinition>();AssetDatabase.CreateAsset(gem,path);}
            gem.id=name.ToLowerInvariant();gem.displayName=name=="Ruby"?"Rubi":name=="Sapphire"?"Safira":"Esmeralda";
            gem.color=name=="Ruby"?new Color(.95f,.08f,.15f):name=="Sapphire"?new Color(.08f,.4f,1):new Color(.05f,.9f,.35f);
            gem.model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Gem"+name+".fbx");EditorUtility.SetDirty(gem);return gem;
        }
        public static void MeshColliders(GameObject root)
        {foreach(var f in root.GetComponentsInChildren<MeshFilter>()){var c=f.GetComponent<MeshCollider>();if(!c)c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;}}
        private static Mesh RockMesh(int index,bool low,float scale)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Stone"+(index+1)+(low?"Low":"")+".fbx");var source=asset.GetComponentInChildren<MeshFilter>();
            var mesh=Object.Instantiate(source.sharedMesh);var matrix=asset.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
            mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)*scale).ToArray();mesh.RecalculateBounds();mesh.RecalculateNormals();
            string path=Root+"/AuthoredRock"+index+(low?"Low":"")+".asset";mesh.name=Path.GetFileNameWithoutExtension(path);
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){existing.Clear(false);EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        private static void Rocks()
        {
            for(int i=0;i<3;i++)
            {
                string path="Assets/Art/Presentation/Rock"+i+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var filters=root.GetComponentsInChildren<MeshFilter>();
                    var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Presentation/Rock"+i+".asset");
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Stone"+(i+1)+".fbx").GetComponentInChildren<MeshFilter>();
                    float scale=original.bounds.size.magnitude/source.sharedMesh.bounds.size.magnitude;
                    for(int lod=0;lod<filters.Length;lod++)
                    {
                        filters[lod].sharedMesh=RockMesh(i,lod>0,scale);
                        var renderer=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Stone"+(i+1)+(lod>0?"Low":"")+".fbx").GetComponentInChildren<Renderer>();
                        filters[lod].GetComponent<Renderer>().sharedMaterials=renderer.sharedMaterials;
                    }
                    foreach(var c in root.GetComponents<Collider>())Object.DestroyImmediate(c);
                    root.AddComponent<MeshCollider>().sharedMesh=filters[0].sharedMesh;root.GetComponent<LODGroup>().RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
        }
    }
}
