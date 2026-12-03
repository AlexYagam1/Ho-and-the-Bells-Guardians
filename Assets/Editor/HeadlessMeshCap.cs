using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HoAndTheBells.Editor
{
    // Close only boundaries introduced by removing the head; UV seam edges are welded for analysis.
    public static class HeadlessMeshCap
    {
        private struct Edge { public int a,b,count; }
        public static Mesh Close(Mesh source,List<int> triangles)
        {
            var vertices=source.vertices.ToList();var normals=source.normals.ToList();
            var uv=source.uv.ToList();var weights=source.boneWeights.ToList();
            var welded=new Dictionary<Vector3Int,int>();var ids=new int[vertices.Count];
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];var key=new Vector3Int(Mathf.RoundToInt(p.x*100000),Mathf.RoundToInt(p.y*100000),Mathf.RoundToInt(p.z*100000));
                if(!welded.TryGetValue(key,out int id)){id=welded.Count;welded.Add(key,id);}ids[i]=id;
            }
            Dictionary<(int,int),Edge> Count(IEnumerable<int> indices)
            {
                var result=new Dictionary<(int,int),Edge>();var list=indices.ToArray();
                for(int i=0;i<list.Length;i+=3)for(int j=0;j<3;j++)
                {
                    int a=list[i+j],b=list[i+(j+1)%3],x=ids[a],y=ids[b];if(x==y)continue;
                    var key=x<y?(x,y):(y,x);result.TryGetValue(key,out var edge);
                    edge.a=a;edge.b=b;edge.count++;result[key]=edge;
                }
                return result;
            }
            var original=Count(source.triangles);var kept=Count(triangles);
            var boundary=kept.Where(e=>e.Value.count==1 && original[e.Key].count>=2).Select(e=>e.Value).ToList();
            while(boundary.Count>0)
            {
                var group=new List<Edge>{boundary[0]};boundary.RemoveAt(0);
                var connected=new HashSet<int>{ids[group[0].a],ids[group[0].b]};bool changed;
                do
                {
                    changed=false;
                    for(int i=boundary.Count-1;i>=0;i--)
                    {
                        var e=boundary[i];if(!connected.Contains(ids[e.a]) && !connected.Contains(ids[e.b]))continue;
                        group.Add(e);connected.Add(ids[e.a]);connected.Add(ids[e.b]);boundary.RemoveAt(i);changed=true;
                    }
                }while(changed);
                var ring=group.SelectMany(e=>new[]{e.a,e.b}).GroupBy(i=>ids[i]).Select(g=>g.First()).ToArray();
                var center=ring.Aggregate(Vector3.zero,(sum,i)=>sum+vertices[i])/ring.Length;
                var normal=group.Aggregate(Vector3.zero,(sum,e)=>sum+Vector3.Cross(vertices[e.a]-center,vertices[e.b]-center)*-1).normalized;
                var skin=new Dictionary<int,float>();
                foreach(int i in ring)
                {
                    var w=weights[i];void Add(int bone,float weight){skin.TryGetValue(bone,out float old);skin[bone]=old+weight;}
                    Add(w.boneIndex0,w.weight0);Add(w.boneIndex1,w.weight1);Add(w.boneIndex2,w.weight2);Add(w.boneIndex3,w.weight3);
                }
                var best=skin.OrderByDescending(p=>p.Value).Take(4).ToArray();float total=best.Sum(p=>p.Value);
                var average=new BoneWeight();for(int i=0;i<best.Length;i++)
                {
                    int b=best[i].Key;float w=best[i].Value/total;
                    switch(i){case 0:average.boneIndex0=b;average.weight0=w;break;case 1:average.boneIndex1=b;average.weight1=w;break;case 2:average.boneIndex2=b;average.weight2=w;break;case 3:average.boneIndex3=b;average.weight3=w;break;}
                }
                // A single existing fur texel prevents the cap from sampling unrelated atlas islands.
                Vector2 fur=uv[group[0].a];int middle=vertices.Count;
                vertices.Add(center);normals.Add(normal);uv.Add(fur);weights.Add(average);
                foreach(var e in group)
                {
                    int a=vertices.Count;vertices.Add(vertices[e.b]);normals.Add(normal);uv.Add(fur);weights.Add(weights[e.b]);
                    int b=vertices.Count;vertices.Add(vertices[e.a]);normals.Add(normal);uv.Add(fur);weights.Add(weights[e.a]);
                    triangles.Add(middle);triangles.Add(a);triangles.Add(b);
                }
            }
            var mesh=new Mesh {name=source.name, indexFormat=source.indexFormat};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
            // Finalize the deformable vertex layout before Unity allocates its skinning buffers.
            mesh.bindposes=source.bindposes;mesh.boneWeights=weights.ToArray();return mesh;
        }
    }
}
