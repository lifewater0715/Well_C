// crate/barrel/fence proportions adapted from cinderwatch src/32-props.js PROP.
// 6640b81286df8b1fd2e5a745b48211c4a9323f83, Copyright (c) 2026 kevintngo, MIT ../../ThirdParty/Cinderwatch/LICENSE.txt.
// Worker, truck and scrap silhouettes are new WellC designs.
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public static class PropMeshFactory
    {
        private static readonly Color Wood = CinderPalette.Hex(0x9a7a54);
        private static readonly Color Iron = new Color(.22f,.3f,.35f);
        public static ProceduralMeshBuilder Crate(uint seed,float s)
        {
            var b=new ProceduralMeshBuilder(seed);b.DefaultLayer=3;
            b.Box(Vector3.one*s,Vector3.up*s*.5f,Wood);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                b.Box(new Vector3(.12f,1.04f,.12f)*s,new Vector3(x*.47f,.5f,z*.47f)*s,Wood*.6f);
            b.Box(new Vector3(1.04f,.1f,1.04f)*s,Vector3.up*s*.97f,Wood*.6f);return b;
        }
        public static ProceduralMeshBuilder Barrel(uint seed,float s)
        {
            var b=new ProceduralMeshBuilder(seed);b.DefaultLayer=5;Color c=new Color(.43f,.55f,.58f);
            b.Cylinder(.2f*s,.27f*s,Vector3.up*.135f*s,c,1.16f);
            b.Cylinder(.232f*s,.27f*s,Vector3.up*.405f*s,c,.86f);
            foreach(float h in new[]{.06f,.27f,.48f})
            {float r=.215f;if(h==.27f)r=.242f;b.Cylinder(r*s,.035f*s,Vector3.up*h*s,Iron);}
            return b;
        }
        public static ProceduralMeshBuilder Fence(uint seed,float length)
        {
            var b=new ProceduralMeshBuilder(seed);b.DefaultLayer=3;var r=new SeededRandom(seed);
            int count=Mathf.Max(2,Mathf.RoundToInt(length)+1);
            for(int i=0;i<count;i++)
            {
                float x=-length/2+i*length/(count-1);float h=r.Range(.72f,.95f);
                b.Box(new Vector3(.1f,h,.1f),new Vector3(x,h/2,0),Wood,Quaternion.Euler(r.Range(-.14f,.14f)*Mathf.Rad2Deg,0,r.Range(-.12f,.12f)*Mathf.Rad2Deg));
            }
            foreach(float y in new[]{.36f,.68f})b.Box(new Vector3(length,.07f,.07f),new Vector3(0,y,0),Wood*1.2f);
            return b;
        }
        public static Mesh Worker()
        {
            var b=new ProceduralMeshBuilder(101);Color c=new Color(.05f,.85f,.9f);
            b.Box(new Vector3(.4f,.42f,.28f),new Vector3(0,.43f,0),c);
            b.Box(new Vector3(.32f,.28f,.3f),new Vector3(0,.79f,0),new Color(.93f,.68f,.42f));
            b.Box(new Vector3(.4f,.12f,.38f),new Vector3(0,.96f,0),new Color(1,.74f,.13f));
            b.Box(new Vector3(.29f,.32f,.15f),new Vector3(0,.45f,-.2f),Iron);
            for(int i=-1;i<=1;i+=2)
            {
                b.Box(new Vector3(.13f,.38f,.14f),new Vector3(i*.27f,.4f,0),c*.8f);
                b.Box(new Vector3(.16f,.2f,.23f),new Vector3(i*.12f,.1f,.03f),Iron);
            }
            var m=new ProceduralMeshBuilder();m.Merge(b,Vector3.down*.56f,Quaternion.identity,1,Color.white,0,.8f,.68f);return m.Build("Worker");
        }
        public static Mesh Truck()
        {
            var b=new ProceduralMeshBuilder(202);Color red=new Color(.92f,.19f,.19f);
            b.Box(new Vector3(1.55f,.3f,.65f),new Vector3(0,-.1f,0),red);
            b.Box(new Vector3(.58f,.42f,.6f),new Vector3(.4f,.23f,0),red);
            b.Box(new Vector3(.59f,.2f,.62f),new Vector3(.4f,.28f,0),new Color(.25f,.64f,.75f));
            b.Box(new Vector3(.93f,.22f,.59f),new Vector3(-.3f,.15f,0),new Color(.69f,.25f,.14f));
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                b.Cylinder(.2f,.12f,new Vector3(x*.5f,-.25f,z*.34f),Iron*.4f,1,Quaternion.Euler(90,0,0));
            for(int z=-1;z<=1;z+=2)b.Box(new Vector3(.04f,.12f,.13f),new Vector3(.795f,-.03f,z*.23f),new Color(1,.9f,.5f));
            return b.Build("Truck");
        }
        public static Mesh Scrap(uint seed)
        {
            var b=new ProceduralMeshBuilder(seed);b.DefaultLayer=5;var r=new SeededRandom(seed);
            b.Box(new Vector3(.64f,.08f,.6f),new Vector3(0,-.25f,0),Iron);
            for(int i=0;i<6;i++)
            {
                Color metal=CinderPalette.Hex(0x9caaa5);
                if(i%2==0)metal=CinderPalette.Hex(0x99623e);
                b.Box(new Vector3(r.Range(.14f,.32f),.07f,r.Range(.12f,.29f)),new Vector3(r.Range(-.16f,.16f),-.12f+i*.055f,r.Range(-.15f,.15f)),metal,Quaternion.Euler(r.Range(-20,20),r.Range(0,180),r.Range(-15,15)),5);
            }
            b.Cylinder(.06f,.43f,new Vector3(-.10f,.10f,.02f),CinderPalette.Hex(0x7b8377),1,Quaternion.Euler(75,0,-35),5,6);
            b.Cylinder(.10f,.055f,new Vector3(.16f,.08f,-.06f),CinderPalette.Hex(0x555e54),1,Quaternion.Euler(50,20,0),5,8);
            // A small salvage marker keeps pickups legible against dark battlefield rubble.
            b.Box(new Vector3(.16f,.04f,.12f),new Vector3(0,.20f,0),new Color(1,.73f,.13f),default,8);
            return b.Build("Scrap "+seed);
        }
    }
}
