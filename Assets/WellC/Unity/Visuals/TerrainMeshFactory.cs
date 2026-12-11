// Adapted from cinderwatch src/31-terrain.js buildBoard alternating triangles / strata concept.
// Commit 6640b81286df8b1fd2e5a745b48211c4a9323f83. Copyright (c) 2026 kevintngo.
// MIT ../../ThirdParty/Cinderwatch/LICENSE.txt. Flat movement grid is WellC-specific.
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public static class TerrainMeshFactory
    {
        public static Mesh Row(int z,bool road)
        {
            var row=new ProceduralMeshBuilder();
            for(int x=-5;x<=5;x++)
            {
                uint seed=SeededRandom.Hash(x,z,2026);var r=new SeededRandom(seed);var tile=new ProceduralMeshBuilder(seed);
                Color c=new Color(.31f,.33f,.28f);if(road)c=new Color(.25f,.27f,.31f);
                c*=r.Range(.94f,1.06f);c.a=1;
                Vector3 a=new Vector3(-.485f,.09f,-.485f),b=new Vector3(-.485f,.09f,.485f),d=new Vector3(.485f,.09f,-.485f),e=new Vector3(.485f,.09f,.485f);
                if((x+z)%2==0)tile.Quad(a,b,e,d,c);
                else tile.Quad(b,e,d,a,c);
                tile.Box(new Vector3(.97f,.24f,.97f),new Vector3(0,-.04f,0),c*.83f);
                tile.Box(new Vector3(.94f,.24f,.94f),new Vector3(0,-.28f,0),new Color(.36f,.29f,.23f));
                tile.Box(new Vector3(.9f,.2f,.9f),new Vector3(0,-.5f,0),new Color(.25f,.24f,.25f));
                row.Merge(tile,new Vector3(x,0,z),Quaternion.identity,1,Color.white,-.6f,.1f,.66f);
                if(road && x%2==0)row.Box(new Vector3(.4f,.012f,.055f),new Vector3(x,.101f,z),new Color(.9f,.8f,.5f));
            }
            return row.Build("Terrain row "+z);
        }
    }
}
