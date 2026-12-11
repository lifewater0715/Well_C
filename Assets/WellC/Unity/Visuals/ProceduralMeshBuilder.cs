// Adapted from https://github.com/kevintngo/cinderwatch src/10-gfx.js Soup tri/add/merge/box/cyl.
// Commit 6640b81286df8b1fd2e5a745b48211c4a9323f83, Copyright (c) 2026 kevintngo.
// MIT: ../../ThirdParty/Cinderwatch/LICENSE.txt. Independent triangles preserve flat normals.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace WellC.Unity.Visuals
{
    public sealed class ProceduralMeshBuilder
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Vector4> surfaces = new List<Vector4>();
        private SurfaceData defaultSurface=new SurfaceData(SurfaceKind.Plain);
        public SurfaceData DefaultSurface {get{return defaultSurface;}set{defaultSurface=value;}}
        public float DefaultLayer {get{return (float)defaultSurface.Kind;}set{defaultSurface=SurfaceData.For(value);}}
        private readonly SeededRandom rng;
        public ProceduralMeshBuilder(uint seed = 777) { rng = new SeededRandom(seed); }
        private void Vertex(Vector3 p, Vector3 n, Color c, Vector2 offset, float layer)
        {
            Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            Vector2 uv = new Vector2(p.x, p.y);
            if (a.y >= a.x && a.y >= a.z) uv = new Vector2(p.x, p.z);
            else if (a.x >= a.z) uv = new Vector2(p.z, p.y);
            positions.Add(p); normals.Add(n); colors.Add(c); uvs.Add(uv * .25f + offset);
            Vector4 packed=SurfaceData.For(layer).Packed;
            if(Mathf.RoundToInt(layer)==(int)defaultSurface.Kind)packed=defaultSurface.Packed;
            surfaces.Add(packed);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector2 offset = default, float layer = -1)
        {
            if(layer<0)layer=DefaultLayer;
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            Vertex(a,n,color,offset,layer); Vertex(b,n,color,offset,layer); Vertex(c,n,color,offset,layer);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector2 offset = default, float layer = -1)
        { Tri(a,b,c,color,offset,layer); Tri(a,c,d,color,offset,layer); }
        public void Box(Vector3 size, Vector3 center, Color color, Quaternion rotation = default, float layer = -1)
        {
            if (rotation == default) rotation = Quaternion.identity;
            Color tint = color * rng.Range(.93f,1.07f); tint.a = 1;
            Vector2 offset = new Vector2(Mathf.Floor(rng.Next()*64)/16, Mathf.Floor(rng.Next()*64)/16);
            Vector3[] p = new Vector3[8];
            for(int i=0;i<8;i++)
            {
                float x=-.5f; float y=-.5f; float z=-.5f;
                if((i&1)!=0)x=.5f; if((i&2)!=0)y=.5f; if((i&4)!=0)z=.5f;
                p[i]=rotation*Vector3.Scale(new Vector3(x,y,z),size)+center;
            }
            int[] q={0,4,6,2, 1,3,7,5, 0,1,5,4, 2,6,7,3, 0,2,3,1, 4,5,7,6};
            for(int i=0;i<q.Length;i+=4) Quad(p[q[i]],p[q[i+1]],p[q[i+2]],p[q[i+3]],tint,offset,layer);
        }
        public void Cylinder(float radius,float height,Vector3 center,Color color,float topRatio=1,Quaternion rotation=default, float layer=-1, int segments=8)
        {
            if(rotation==default)rotation=Quaternion.identity;
            Color tint=color*rng.Range(.93f,1.07f); tint.a=1;
            Vector2 uv=new Vector2(Mathf.Floor(rng.Next()*64)/16,Mathf.Floor(rng.Next()*64)/16);
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments; float b=(i+1)*Mathf.PI*2/segments;
                Vector3 loA=new Vector3(Mathf.Cos(a)*radius,-height/2,Mathf.Sin(a)*radius);
                Vector3 loB=new Vector3(Mathf.Cos(b)*radius,-height/2,Mathf.Sin(b)*radius);
                Vector3 hiA=new Vector3(loA.x*topRatio,height/2,loA.z*topRatio);
                Vector3 hiB=new Vector3(loB.x*topRatio,height/2,loB.z*topRatio);
                Quad(rotation*loB+center,rotation*loA+center,rotation*hiA+center,rotation*hiB+center,tint,uv,layer);
                Tri(rotation*Vector3.up*height/2+center,rotation*hiB+center,rotation*hiA+center,tint,uv,layer);
                Tri(rotation*Vector3.down*height/2+center,rotation*loA+center,rotation*loB+center,tint,uv,layer);
            }
        }
        // Cinderwatch 32-props seg: taper a cylinder along the vector between branch endpoints.
        public void Seg(Vector3 a,Vector3 b,float r0,float r1,Color tint,float layer=3,int segments=7)
        {
            Vector3 delta=b-a;
            if(delta.sqrMagnitude<.000001f)return;
            Cylinder(r0,delta.magnitude,(a+b)*.5f,tint,r1/r0,Quaternion.FromToRotation(Vector3.up,delta),layer,segments);
        }
        public void Merge(ProceduralMeshBuilder child,Vector3 position,Quaternion rotation,float scale,Color tint,float low=-.5f,float high=.5f,float darkness=.72f)
        {
            for(int i=0;i<child.positions.Count;i++)
            {
                Vector3 p=child.positions[i];
                float t=Mathf.InverseLerp(low,high,p.y); t=t*t*(3-2*t);
                Color c=child.colors[i]*tint*Mathf.Lerp(darkness,1,t); c.a=1;
                positions.Add(rotation*(p*scale)+position); normals.Add(rotation*child.normals[i]); colors.Add(c);
                uvs.Add(child.uvs[i]); surfaces.Add(child.surfaces[i]);
            }
        }
        public Mesh Build(string name)
        {
            var mesh=new Mesh {name="WellC "+name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uvs);mesh.SetUVs(1,surfaces);
            var indices=new int[positions.Count];for(int i=0;i<indices.Length;i++)indices[i]=i;
            mesh.SetTriangles(indices,0);mesh.RecalculateBounds();return mesh;
        }
    }
}
