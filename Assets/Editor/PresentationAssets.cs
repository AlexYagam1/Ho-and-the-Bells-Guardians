using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using HoAndTheBells.NPC;
using Object=UnityEngine.Object;

namespace HoAndTheBells.Editor
{
    public static class PresentationAssets
    {
        public const string Root="Assets/Art/Presentation";
        public static readonly string[] PaletteIds={"01_Ardosia","02_Petroleo","03_Laranja","04_Branco","05_Alien"};
        public static readonly string[] PaletteNames={"Cinza azul-ardósia","Cinza azul profundo","Laranja","Branco","Verde alien"};
        public static void Folder(string path)
        {Directory.CreateDirectory(path);AssetDatabase.Refresh();}
        public static Material Material(string name,Color color,string shader="Universal Render Pipeline/Lit")
        {
            string path=Root+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find(shader)){name=name};AssetDatabase.CreateAsset(mat,path);}
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);else if(mat.HasProperty("_Color"))mat.SetColor("_Color",color);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.05f);mat.enableInstancing=true;return mat;
        }
        private static Material CatMaterial(string slug,string palette)
        {
            string path="Assets/Materials/Cats/"+slug+"_"+palette+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            string image="Assets/Art/Cats/Textures/"+slug+"_"+palette+"_BaseColor.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(image);
            importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(image));mat.SetColor("_BaseColor",Color.white);
            mat.SetFloat("_Smoothness",.05f);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);return mat;
        }
        public static CatPalette[] Cats()
        {
            Folder("Assets/Settings/CatPalettes");Folder("Assets/Materials/Cats");Folder(Root);
            var result=new CatPalette[5];string[] slugs={"CaudaFina","CaudaGrossa","Gordo","CaudaReta"};
            for(int i=0;i<5;i++)
            {
                string path="Assets/Settings/CatPalettes/"+PaletteIds[i]+".asset";
                var palette=AssetDatabase.LoadAssetAtPath<CatPalette>(path);
                if(!palette){palette=ScriptableObject.CreateInstance<CatPalette>();AssetDatabase.CreateAsset(palette,path);}
                palette.paletteId=PaletteIds[i];palette.displayName=PaletteNames[i];
                for(int m=0;m<4;m++)palette.bodies[m]=CatMaterial(slugs[m],PaletteIds[i]);
                for(int m=0;m<2;m++)
                {palette.backpacks[m]=CatMaterial(m==0?"Mochila":"MochilaGordo",PaletteIds[i]);palette.straps[m]=CatMaterial(m==0?"Alca":"AlcaGordo",PaletteIds[i]);}
                palette.needle=CatMaterial("Agulha",PaletteIds[i]);EditorUtility.SetDirty(palette);result[i]=palette;
            }
            return result;
        }
        public static Material Sky()
        {
            Folder(Root);const int width=4096,height=2048;var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)
            {
                Color c=Color.Lerp(new Color32(215,232,230,255),new Color32(86,161,217,255),Mathf.SmoothStep(0,1,(float)y/height));
                for(int x=0;x<width;x++)pixels[y*width+x]=c;
            }
            var random=new System.Random(741);
            for(int i=0;i<35;i++)
            {
                int x=random.Next(width),y=random.Next(850,1550),rx=random.Next(70,180),ry=random.Next(15,45);
                Ellipse(pixels,width,height,x,y,rx,ry,new Color(1,.99f,.94f,.32f));
            }
            for(int i=0;i<8;i++)
            {
                float x=210+i*512,y=1060+random.Next(-30,65),w=36+random.Next(50),h=40+random.Next(50);
                Poly(pixels,width,height,new[]{new Vector2(x-w,y),new Vector2(x-w*.6f,y-h*.65f),new Vector2(x-w*.17f,y-h),new Vector2(x+w*.23f,y-h*.70f),new Vector2(x+w*.7f,y-h*.22f),new Vector2(x+w,y)},new Color32(117,137,154,255));
                Poly(pixels,width,height,new[]{new Vector2(x-w,y),new Vector2(x-w*.15f,y-h),new Vector2(x-w*.05f,y),new Vector2(x+w*.5f,y)},new Color32(139,156,169,255));
                Poly(pixels,width,height,new[]{new Vector2(x-w,y),new Vector2(x-w*.5f,y+25),new Vector2(x+w*.4f,y+32),new Vector2(x+w,y),new Vector2(x+w*.5f,y-12),new Vector2(x-w*.5f,y-10)},new Color32(153,185,150,255));
                Ellipse(pixels,width,height,(int)(x-w*.3f),(int)(y+24),22,28,new Color(.46f,.63f,.54f,.8f));
            }
            var texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.SetPixels32(pixels);texture.Apply();
            string path=Root+"/FloatingIslandsSky.png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureShape=TextureImporterShape.TextureCube;importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
            importer.sRGBTexture=true;importer.maxTextureSize=4096;importer.mipmapEnabled=true;importer.SaveAndReimport();
            var mat=Material("FloatingIslandsSky",Color.white,"Skybox/Cubemap");mat.SetTexture("_Tex",AssetDatabase.LoadAssetAtPath<Cubemap>(path));
            mat.SetFloat("_Exposure",1);mat.SetColor("_Tint",new Color(.5f,.5f,.5f));EditorUtility.SetDirty(mat);return mat;
        }
        private static void Ellipse(Color32[] data,int width,int height,int cx,int cy,int rx,int ry,Color color)
        {
            for(int y=Mathf.Max(0,cy-ry);y<Mathf.Min(height,cy+ry);y++)for(int x=cx-rx;x<cx+rx;x++)
            {
                float d=Mathf.Pow((x-cx)/(float)rx,2)+Mathf.Pow((y-cy)/(float)ry,2);
                if(d>=1)continue;int index=y*width+(x%width+width)%width;
                data[index]=Color.Lerp(data[index],color,color.a*Mathf.Clamp01((1-d)*8));
            }
        }
        private static void Poly(Color32[] data,int width,int height,Vector2[] points,Color32 color)
        {
            float minX=float.MaxValue,minY=minX,maxX=float.MinValue,maxY=maxX;
            foreach(var p in points){minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);}
            for(int y=Mathf.Max(0,(int)minY);y<Mathf.Min(height,(int)maxY);y++)for(int x=(int)minX;x<maxX;x++)
            {
                bool inside=false;for(int i=0,j=points.Length-1;i<points.Length;j=i++)
                {var a=points[i];var b=points[j];if((a.y>y)!=(b.y>y) && x<(b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x)inside=!inside;}
                if(inside)data[y*width+(x%width+width)%width]=color;
            }
        }
        public static Material Portal()
        {
            const int size=512;var tex=new Texture2D(size,size,TextureFormat.RGBA32,true);var data=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size*2-1,v=(y+.5f)/size*2-1,r=Mathf.Sqrt(u*u+v*v),angle=Mathf.Atan2(v,u);
                float wave=.5f+.5f*Mathf.Sin(angle*5-r*23);var c=Color.Lerp(new Color(.05f,.16f,.48f),new Color(.30f,.9f,1),wave);
                c.a=Mathf.Clamp01((1-r)*12)*(.68f+.28f*wave);data[y*size+x]=c;
            }
            tex.SetPixels(data);tex.Apply();string path=Root+"/PortalSwirl.png";File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
            var mat=Material("PortalSwirl",Color.white,"HoGrao/PortalSwirl");mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));return mat;
        }
        public static Material Spark()
        {
            const int size=32;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var data=new Color[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {float r=new Vector2((x+.5f)/size*2-1,(y+.5f)/size*2-1).magnitude;data[y*size+x]=new Color(1,1,1,Mathf.Clamp01(1-r)*Mathf.Clamp01(1-r));}
            texture.SetPixels(data);texture.Apply();string path=Root+"/PortalSpark.png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var mat=Material("PortalSpark",Color.white,"Universal Render Pipeline/Particles/Unlit");mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);mat.SetFloat("_ZWrite",0);
            mat.SetOverrideTag("RenderType","Transparent");mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;EditorUtility.SetDirty(mat);return mat;
        }
        public static Mesh Rock(int seed,bool low=false)
        {
            int sides=low?4:6;string path=Root+"/Rock"+seed+(low?"Low":"")+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old)return old;
            var random=new System.Random(seed+192);var vertices=new Vector3[sides*2+2];vertices[0]=Vector3.up*.85f;vertices[vertices.Length-1]=Vector3.down*.12f;
            for(int ring=0;ring<2;ring++)for(int i=0;i<sides;i++)
            {float a=(i+ring*.3f)*Mathf.PI*2/sides,r=.55f+(float)random.NextDouble()*.22f;vertices[1+ring*sides+i]=new Vector3(Mathf.Cos(a)*r,ring==0 ? .5f : 0,Mathf.Sin(a)*r);}
            var triangles=new System.Collections.Generic.List<int>();
            for(int i=0;i<sides;i++){int n=(i+1)%sides;triangles.AddRange(new[]{0,1+n,1+i,1+i,1+n,1+sides+n,1+i,1+sides+n,1+sides+i,vertices.Length-1,1+sides+i,1+sides+n});}
            return FlatMesh(path,vertices,triangles.ToArray());
        }
        public static Mesh Grass(int seed,bool low=false)
        {
            string path=Root+"/Grass"+seed+(low?"Low":"")+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old)return old;
            var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();var random=new System.Random(seed+681);
            for(int i=0;i<(low?3:9);i++)
            {
                float a=i*2.4f,x=((float)random.NextDouble()-.5f)*.55f,z=((float)random.NextDouble()-.5f)*.55f,h=.35f+(float)random.NextDouble()*.4f;
                var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.07f;var center=new Vector3(x,0,z);int n=vertices.Count;
                vertices.Add(center-side);vertices.Add(center+side);vertices.Add(center+Vector3.up*h+side*1.2f);
                triangles.AddRange(new[]{n,n+2,n+1,n,n+1,n+2});
            }
            return FlatMesh(path,vertices.ToArray(),triangles.ToArray());
        }
        private static Mesh FlatMesh(string path,Vector3[] vertices,int[] triangles)
        {
            var flat=new Vector3[triangles.Length];var indices=new int[triangles.Length];for(int i=0;i<triangles.Length;i++){flat[i]=vertices[triangles[i]];indices[i]=i;}
            var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(path)};mesh.vertices=flat;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
    }
}
