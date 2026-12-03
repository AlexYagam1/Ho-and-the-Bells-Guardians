using System;
using System.IO;
using System.Linq;
using HoAndTheBells.NPC;
using HoAndTheBells.Party;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class CombatArtwork
    {
        public const string Root="Assets/Art/Combat";
        public static void Folder(string path){Directory.CreateDirectory(path);AssetDatabase.Refresh();}
        public static Material Material(string name,Color color,bool glowing=false)
        {
            string path=Root+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.08f);material.enableInstancing=true;
            if(glowing){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.8f);}
            EditorUtility.SetDirty(material);return material;
        }
        public static CatPalette EnemyPalette()
        {
            var original=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/01_Ardosia.asset");
            string path=Root+"/EnemyPalette.asset";var palette=AssetDatabase.LoadAssetAtPath<CatPalette>(path);
            if(!palette){palette=Object.Instantiate(original);AssetDatabase.CreateAsset(palette,path);}
            palette.paletteId="enemy";palette.displayName="Gato sombrio";
            for(int i=0;i<2;i++)
            {palette.backpacks[i]=Material("EnemyBackpack",new Color(.19f,.11f,.22f));palette.straps[i]=Material("EnemyStraps",new Color(.1f,.08f,.13f));}
            string[] names={"CaudaFina","CaudaGrossa","Gordo","CaudaReta"};
            for(int i=0;i<4;i++)
            {
                string image=Root+"/Textures/"+names[i]+"_Enemy_BaseColor.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(image);importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.maxTextureSize=1024;importer.SaveAndReimport();
                var material=Material("EnemyBody"+i,Color.white);material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(image));palette.bodies[i]=material;
            }
            EditorUtility.SetDirty(palette);return palette;
        }
        public static Mesh[] Headless(bool needle)
        {
            string source=needle?NeedleCatAssets.Model:CatNpcAssets.ModelPath;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(source);var meshes=new Mesh[4];
            var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for(int index=0;index<4;index++)
            {
                var renderer=renderers.Single(r=>r.name==CatAppearance.Models[index]);var original=renderer.sharedMesh;
                bool[] headBones=renderer.bones.Select(b=>b && (b.name=="Head" || b.name.StartsWith("Ear.") || b.name.StartsWith("Moustache."))).ToArray();
                var weights=original.boneWeights;
                float Weight(int v)
                {
                    var w=weights[v];return (headBones[w.boneIndex0]?w.weight0:0)+(headBones[w.boneIndex1]?w.weight1:0)+(headBones[w.boneIndex2]?w.weight2:0)+(headBones[w.boneIndex3]?w.weight3:0);
                }
                var copy=Object.Instantiate(original);copy.name="Headless "+(needle?"Agulha":"Mochila")+" "+index;
                int[] triangles=original.triangles;var keep=new System.Collections.Generic.List<int>();
                for(int t=0;t<triangles.Length;t+=3)
                    if((Weight(triangles[t])+Weight(triangles[t+1])+Weight(triangles[t+2]))/3<=.5f)
                    {keep.Add(triangles[t]);keep.Add(triangles[t+1]);keep.Add(triangles[t+2]);}
                if(keep.Count==0 || keep.Count==triangles.Length)throw new InvalidOperationException("Head filter removed no geometry or the entire model.");
                Object.DestroyImmediate(copy);copy=HeadlessMeshCap.Close(original,keep);
                copy.name="Headless_"+(needle?"Agulha":"Mochila")+"_"+index;
                string path=Root+"/Headless_"+(needle?"Agulha":"Mochila")+"_"+index+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing){existing.Clear(false);EditorUtility.CopySerialized(copy,existing);Object.DestroyImmediate(copy);meshes[index]=existing;EditorUtility.SetDirty(existing);}
                else{AssetDatabase.CreateAsset(copy,path);meshes[index]=copy;}
            }
            return meshes;
        }
        public static PartyCharacter[] Roster()
        {
            Folder("Assets/Settings/PartyCharacters");Folder(Root+"/Portraits");
            string[] ids={"nimbo","mare","brasa","faisca","cosmo","orion","neve","lotus"};
            string[] names={"Nimbo","Maré","Brasa","Faísca","Cosmo","Órion","Neve","Lótus"};
            string[] colors={"01_Ardosia","02_Petroleo","03_Laranja","03_Laranja","05_Alien","02_Petroleo","04_Branco","04_Branco"};
            var roster=new PartyCharacter[8];
            for(int i=0;i<8;i++)
            {
                string path="Assets/Settings/PartyCharacters/"+ids[i]+".asset";
                var character=AssetDatabase.LoadAssetAtPath<PartyCharacter>(path);
                if(!character){character=ScriptableObject.CreateInstance<PartyCharacter>();AssetDatabase.CreateAsset(character,path);}
                character.id=ids[i];character.displayName=names[i];character.model=i/2;character.needle=i%2==1;
                character.palette=AssetDatabase.LoadAssetAtPath<CatPalette>("Assets/Settings/CatPalettes/"+colors[i]+".asset");
                character.portrait=Portrait(character);EditorUtility.SetDirty(character);roster[i]=character;
            }
            return roster;
        }
        private static Sprite Portrait(PartyCharacter character)
        {
            string path=Root+"/Portraits/"+character.id+".png";
            var obj=new GameObject("Portrait preview");obj.transform.position=new Vector3(0,1000,0);
            var visual=new GameObject("Visual");visual.transform.SetParent(obj.transform,false);visual.transform.localScale=Vector3.one*.25f;
            PresentationSetup.ReplaceVisual(visual,character.model,null);
            var appearance=visual.GetComponent<CatAppearance>();appearance.needle=character.needle;appearance.palette=character.palette;appearance.Apply();
            foreach(var child in obj.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
            var camera=new GameObject("Portrait camera").AddComponent<Camera>();camera.transform.position=obj.transform.position+new Vector3(0,1.18f,2);
            camera.transform.LookAt(obj.transform.position+Vector3.up*1.18f);camera.orthographic=true;camera.orthographicSize=.43f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<31;camera.nearClipPlane=.05f;
            var light=new GameObject("Portrait light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(35,-25,0);
            var target=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
            var previous=RenderTexture.active;camera.Render();RenderTexture.active=target;
            var image=new Texture2D(256,256,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,256,256),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(light.gameObject);Object.DestroyImmediate(obj);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spritePixelsPerUnit=256;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
