// WellC visual-only occupancy extension; Cinderwatch uses Soup, not a voxel engine.
using System.Collections.Generic;
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public sealed class VoxelMeshBuilder
    {
        readonly struct Cell
        {
            public readonly Color Color;public readonly float Layer;
            public Cell(Color color,float layer){Color=color;Layer=layer;}
        }
        readonly Dictionary<Vector3Int,Cell> occupied=new Dictionary<Vector3Int,Cell>();
        readonly Vector3 step,origin;
        public int CellCount {get{return occupied.Count;}}
        public VoxelMeshBuilder(Vector3 cellSize,Vector3 offset=default){step=cellSize;origin=offset;}
        public void Set(int x,int y,int z,Color color,float layer=8){occupied[new Vector3Int(x,y,z)]=new Cell(color,layer);}
        public void Fill(Vector3Int min,Vector3Int max,Color color,float layer=8)
        {for(int x=min.x;x<max.x;x++)for(int y=min.y;y<max.y;y++)for(int z=min.z;z<max.z;z++)Set(x,y,z,color,layer);}
        static readonly Vector3Int[] Directions={Vector3Int.left,Vector3Int.right,Vector3Int.down,Vector3Int.up,new Vector3Int(0,0,-1),new Vector3Int(0,0,1)};
        static readonly int[] Faces={0,4,6,2,1,3,7,5,0,1,5,4,2,6,7,3,0,2,3,1,4,5,7,6};
        public void Emit(ProceduralMeshBuilder mesh)
        {
            var p=new Vector3[8];
            foreach(var pair in occupied)
            {
                Vector3Int cell=pair.Key;var value=pair.Value;
                for(int i=0;i<8;i++){int dx=i&1,dy=(i>>1)&1,dz=(i>>2)&1;p[i]=origin+Vector3.Scale(new Vector3(cell.x+dx,cell.y+dy,cell.z+dz),step);}
                for(int f=0;f<6;f++)
                {
                    if(occupied.ContainsKey(cell+Directions[f]))continue;
                    int q=f*4;mesh.Quad(p[Faces[q]],p[Faces[q+1]],p[Faces[q+2]],p[Faces[q+3]],value.Color,default,value.Layer);
                }
            }
        }
        public Mesh Build(string name){var b=new ProceduralMeshBuilder();Emit(b);return b.Build(name);}
        public static void SteppedBox(ProceduralMeshBuilder mesh,Vector3 size,Vector3 center,Color tint,float layer=8,float cell=.10f)
        {
            int nx=Mathf.Max(2,Mathf.RoundToInt(size.x/cell)),ny=Mathf.Max(2,Mathf.RoundToInt(size.y/cell)),nz=Mathf.Max(2,Mathf.RoundToInt(size.z/cell));
            var v=new VoxelMeshBuilder(new Vector3(size.x/nx,size.y/ny,size.z/nz),center-size*.5f);
            for(int x=0;x<nx;x++)for(int y=0;y<ny;y++)for(int z=0;z<nz;z++)
            {
                // Upper corner cuts create stepped shoulders/roofs while preserving bounds and floor contact.
                if(nx>2&&nz>2&&ny>2&&y==ny-1&&(x==0||x==nx-1)&&(z==0||z==nz-1))continue;
                float brightness=.94f+(float)CinderDetailTextures.Hash(x,y+z*17,41)*.12f;
                Color c=tint*brightness;c.a=1;v.Set(x,y,z,c,layer);
            }
            v.Emit(mesh);
        }
    }
}
