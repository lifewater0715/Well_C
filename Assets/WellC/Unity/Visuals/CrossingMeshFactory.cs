using UnityEngine;
using WellC.Core;
namespace WellC.Unity.Visuals
{
    public static class CrossingMeshFactory
    {
        public static Mesh Terrain(int row,LaneKind kind)
        {
            var m=new ProceduralMeshBuilder((uint)(row+50));EmitTerrain(m,row,kind,11.1f);return m.Build("Crossing terrain "+row);
        }
        static void EmitTerrain(ProceduralMeshBuilder m,int row,LaneKind kind,float width)
        {
            Color c=CinderPalette.Grass;float layer=0;
            if(kind==LaneKind.Road){c=CinderPalette.Hex(0x494b54);layer=1;}
            if(kind==LaneKind.SandRoad){c=CinderPalette.Hex(0x897454);layer=4;}
            if(kind==LaneKind.River){c=CinderPalette.Hex(0x3e5350);layer=8;}
            if(kind==LaneKind.Railroad){c=CinderPalette.Earth;layer=4;}
            m.Box(new Vector3(width,.3f,1),new Vector3(0,-.07f,row),c,default,layer);
            if(kind==LaneKind.Road)for(int x=-5;x<=5;x+=2)m.Box(new Vector3(.65f,.008f,.045f),new Vector3(x,.084f,row),new Color(.58f,.56f,.41f),default,8);
            if(kind==LaneKind.SandRoad)
            {
                var random=new SeededRandom((uint)(row+730));
                for(int i=0;i<28;i++)
                {
                    float x=random.Range(-5.33f,5.33f),z=row+random.Range(-.41f,.41f);
                    float length=random.Range(.08f,.38f);
                    m.Box(new Vector3(length,.009f,.04f),new Vector3(x,.085f,z),CinderPalette.Hex(0xc7a474),default,4);
                }
            }
            if(kind==LaneKind.River)
                for(int x=-5;x<=5;x+=2)m.Box(new Vector3(.35f,.004f,.012f),new Vector3(x+.2f,.083f,row+.17f),new Color(.10f,.27f,.34f),default,8);
            if(kind==LaneKind.Railroad)
            {
                for(float x=-width/2;x<width/2;x+=.55f)m.Box(new Vector3(.17f,.12f,.84f),new Vector3(x,.13f,row),new Color(.25f,.18f,.13f),default,3);
                for(int i=-1;i<=1;i+=2)m.Box(new Vector3(width,.1f,.065f),new Vector3(0,.23f,row+i*.27f),new Color(.47f,.51f,.55f),default,5);
            }
            if(kind==LaneKind.Grass)
            {
                var random=new SeededRandom((uint)(row+200));
                for(int i=0;i<12;i++)
                {
                    float x=random.Range(-5.3f,5.3f),z=row+random.Range(-.4f,.4f);
                    // Low isolated tufts avoid the former repeated stripe across every tile.
                    if(Mathf.Abs(x)<.6f&&row==0)continue;
                    for(int j=0;j<2;j++)m.Box(new Vector3(.035f,.025f,.10f),new Vector3(x+j*.05f,.092f,z),CinderPalette.Grass*1.2f,Quaternion.Euler(0,random.Range(0,180),0),8);
                }
                if(row>=0&&row<=12)for(int side=-1;side<=1;side+=2)m.Box(new Vector3(.12f,.1f,.85f),new Vector3(side*5.55f,.10f,row),new Color(.43f,.44f,.32f),default,1);
            }
            if(kind==LaneKind.Grass || kind==LaneKind.Road || kind==LaneKind.SandRoad)
                BattlefieldMeshFactory.Scars(m,row,kind==LaneKind.Road || kind==LaneKind.SandRoad);
        }
        public static Mesh OuterChunk(int start,int side)
        {
            var m=new ProceduralMeshBuilder((uint)(800+start+side));var rng=new SeededRandom((uint)(600+start+side));
            float x=side*12.8f;
            m.Box(new Vector3(14.4f,.45f,6),new Vector3(x,-.15f,start+2.5f),CinderPalette.Grass*.82f,default,0);
            m.Box(new Vector3(2,.34f,6),new Vector3(side*6.65f,-.25f,start+2.5f),CinderPalette.Stone*.68f,default,1);
            for(int i=0;i<5;i++)
            {
                float px=side*rng.Range(7.5f,13),pz=start+rng.Range(-.2f,5.2f);
                m.Box(new Vector3(rng.Range(.7f,1.5f),rng.Range(.2f,.6f),rng.Range(.5f,1.2f)),new Vector3(px,.05f,pz),CinderPalette.Stone*.78f,Quaternion.Euler(0,rng.Range(-10,10),0),1);
                if(i==0)AddDeadTree(m,new Vector3(px,.12f,pz),rng.Range(1.8f,2.7f),rng);
                if(i==1)AddDeadTree(m,new Vector3(px,.12f,pz),rng.Range(1.1f,1.8f),rng);
            }
            BattlefieldMeshFactory.Perimeter(m,new Vector3(side*7.1f,.08f,start+2.5f),(uint)(3500+start+side));
            if(start<0||start>12)m.Box(new Vector3(1.3f,.35f,5.9f),new Vector3(side*6.5f,.06f,start+2.5f),new Color(.27f,.29f,.28f),default,2);
            return m.Build("Outer terrain chunk "+start+" "+side);
        }
        public static Mesh BackgroundChunk(int start)
        {
            var m=new ProceduralMeshBuilder((uint)(start+100));for(int row=start;row<start+6;row++)EmitTerrain(m,row,LaneKind.Grass,11.1f);
            return m.Build("Background chunk "+start);
        }
        // Adapted 32-props PROP.tree branching recurrence, with Crossy perimeter placement.
        static void AddDeadTree(ProceduralMeshBuilder m,Vector3 p,float h,SeededRandom rng)
        {
            m.Cylinder(h*.12f,.3f,p+Vector3.up*.1f,CinderPalette.Bark,.7f,default,3,6);
            Branch(m,p+Vector3.up*.05f,new Vector3(rng.Range(-.15f,.15f),1,rng.Range(-.15f,.15f)),h*.42f,h*.075f,0,rng);
        }
        static void Branch(ProceduralMeshBuilder m,Vector3 a,Vector3 direction,float length,float radius,int depth,SeededRandom rng)
        {
            Vector3 b=a+direction*length;int sides=6;if(depth>1)sides=4;
            m.Seg(a,b,radius,radius*.64f,CinderPalette.Bark,3,sides);
            if(depth>=4||length<.3f)return;
            int kids=1;if(rng.Next()>.5f)kids=2;if(depth==0)kids++;
            for(int k=0;k<kids;k++)
            {
                Vector3 next=new Vector3(direction.x+rng.Range(-1,1),direction.y*.5f+rng.Range(.05f,.7f),direction.z+rng.Range(-1,1)).normalized;
                Branch(m,b,next,length*rng.Range(.55f,.8f),radius*.58f,depth+1,rng);
            }
            if(depth<2)
            {
                Vector3 next=new Vector3(direction.x+rng.Range(-.3f,.3f),1,direction.z+rng.Range(-.3f,.3f)).normalized;
                Branch(m,b,next,length*.72f,radius*.64f,depth+1,rng);
            }
        }
        // 33-flora pine tier count/radius/height equations. Occupancy crowns replace deformed cones.
        static void AddPine(ProceduralMeshBuilder m,Vector3 p,float h,SeededRandom rng)
        {
            float lx=rng.Range(-.05f,.05f),lz=rng.Range(-.05f,.05f);
            m.Seg(p-Vector3.up*.1f,p+new Vector3(lx*h,h*.94f,lz*h),h*.05f,h*.012f,CinderPalette.Bark,3,6);
            int tiers=Mathf.RoundToInt(4+h*.55f);
            for(int k=0;k<tiers;k++)
            {
                float u=(float)k/(tiers-1),y=h*(.2f+.66f*u),r=h*(.33f-.23f*u)*rng.Range(.88f,1.1f),height=h*(.3f-.11f*u);
                Color c=Color.Lerp(CinderPalette.Hex(0x33492c),CinderPalette.Hex(0x58703a),rng.Next()*.6f+u*.25f)*rng.Range(.8f,1.15f);
                // A broad, uneven lower tier and smaller raised core preserve the source taper as blocks.
                VoxelMeshBuilder.SteppedBox(m,new Vector3(r*2,height*.35f,r*1.8f),p+new Vector3(lx*y,y+height*.175f,lz*y),c,8,.21f);
                VoxelMeshBuilder.SteppedBox(m,new Vector3(r*1.15f,height*.7f,r),p+new Vector3(lx*y,y+height*.5f,lz*y),c*1.08f,8,.21f);
            }
        }
        static void AddTree(ProceduralMeshBuilder m,Vector3 p,float scale)
        {
            Color bark=CinderPalette.Bark,leaf=new Color(.16f,.25f,.19f);
            m.Seg(p,p+Vector3.up*1.6f*scale,.115f*scale,.05f*scale,bark,3);
            for(int i=0;i<4;i++)
            {
                float a=i*2.4f;Vector3 direction=new Vector3(Mathf.Cos(a),.5f,Mathf.Sin(a));
                Vector3 joint=p+Vector3.up*(.65f+i*.19f)*scale,end=joint+direction*.45f*scale;
                m.Seg(joint,end,.055f*scale,.018f*scale,bark,3,6);
                VoxelMeshBuilder.SteppedBox(m,new Vector3(.66f,.24f,.59f)*scale,end+Vector3.up*.10f,leaf*(.88f+i*.06f),8,.16f);
            }
            VoxelMeshBuilder.SteppedBox(m,new Vector3(.48f,.38f,.45f)*scale,p+Vector3.up*1.6f*scale,leaf*1.12f,8,.14f);
        }
        public static Mesh Moving(LaneObject body,int index,bool includeTurret=true)
        {
            var m=new ProceduralMeshBuilder((uint)(200+index));float length=(float)body.Length;
            if(body.Kind==MovingKind.Tank)return Tank(m,length,includeTurret);
            if(body.Kind==MovingKind.PatrolBoat)return PatrolBoat(m,length);
            if(body.Kind==MovingKind.Log)
            {
                Quaternion rot=Quaternion.Euler(0,0,90);
                m.Cylinder(.27f,length,Vector3.up*.21f,CinderPalette.Bark*1.3f,1,rot,3);
                m.Cylinder(.225f,.009f,new Vector3(-length/2+.006f,.21f,0),CinderPalette.Hex(0x9a7a54),1,rot,3);
                m.Cylinder(.225f,.009f,new Vector3(length/2-.006f,.21f,0),CinderPalette.Hex(0x9a7a54),1,rot,3);
                m.Seg(new Vector3(-length*.2f,.22f,.12f),new Vector3(-length*.2f+.15f,.43f,.28f),.085f,.045f,new Color(.25f,.16f,.09f),3);
                m.Box(new Vector3(length-.04f,.0025f,.12f),new Vector3(0,.48125f,0),new Color(.29f,.19f,.11f),default,3);
                return m.Build("River log "+index);
            }
            Color color=new Color(.57f,.22f,.13f);if(index%3==1)color=new Color(.18f,.36f,.40f);if(index%3==2)color=new Color(.56f,.41f,.18f);
            if(body.Kind==MovingKind.Train)
            {
                for(int car=0;car<4;car++)
                {
                    float x=-3+car*2;
                    VoxelMeshBuilder.SteppedBox(m,new Vector3(1.88f,.72f,.78f),new Vector3(x,.66f,0),new Color(.28f,.34f,.37f),5,.16f);
                    VoxelMeshBuilder.SteppedBox(m,new Vector3(1.7f,.18f,.67f),new Vector3(x,1.06f,0),new Color(.33f,.38f,.39f),5,.16f);
                    m.Box(new Vector3(1.5f,.19f,.79f),new Vector3(x,.82f,0),CinderPalette.Hex(0x565b40),default,5);
                    for(int strap=-1;strap<=1;strap+=2)
                        m.Box(new Vector3(.07f,.86f,.81f),new Vector3(x+strap*.55f,.71f,0),CinderPalette.Hex(0x353b34),default,5);
                }
            }
            else
            {
                VoxelMeshBuilder.SteppedBox(m,new Vector3(length,.37f,.76f),new Vector3(0,.43f,0),color,5,.13f);
                float cab=.58f;if(body.Kind==MovingKind.Car)cab=.74f;
                VoxelMeshBuilder.SteppedBox(m,new Vector3(cab,.35f,.65f),new Vector3(length*.18f,.78f,0),color*.85f,5,.12f);
                m.Box(new Vector3(cab-.10f,.18f,.662f),new Vector3(length*.18f,.82f,0),new Color(.07f,.16f,.20f),default,8);
                if(body.Kind==MovingKind.Truck)VoxelMeshBuilder.SteppedBox(m,new Vector3(length*.53f,.57f,.72f),new Vector3(-length*.20f,.75f,0),new Color(.38f,.38f,.31f),5,.14f);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)m.Cylinder(.19f,.09f,new Vector3(x*length*.3f,.26f,z*.38f),new Color(.065f,.08f,.10f),1,Quaternion.Euler(90,0,0),8);
                m.Box(new Vector3(.015f,.10f,.52f),new Vector3(length/2-.008f,.48f,0),new Color(1,.75f,.29f),default,8);
            }
            return m.Build("Traffic "+index);
        }
        private static Mesh Tank(ProceduralMeshBuilder m,float length,bool includeTurret)
        {
            Color track=CinderPalette.Hex(0x292e2b), hull=CinderPalette.Hex(0x727a46);
            for(int side=-1;side<=1;side+=2)
            {
                VoxelMeshBuilder.SteppedBox(m,new Vector3(length,.29f,.23f),new Vector3(0,.25f,side*.33f),track,5,.09f);
                for(int wheel=-2;wheel<=2;wheel++)
                    m.Cylinder(.083f,.04f,new Vector3(wheel*length*.16f,.24f,side*.448f),hull,1,Quaternion.Euler(90,0,0),5,6);
            }
            VoxelMeshBuilder.SteppedBox(m,new Vector3(length*.79f,.27f,.72f),new Vector3(0,.45f,0),hull,5,.10f);
            if(includeTurret)AddTankTurret(m,length,TankTurretPivot(length));
            return m.Build("Armored tank");
        }
        public static Vector3 TankTurretPivot(float length) { return Vector3.left*(length*.10f); }
        public static Mesh TankTurret(float length)
        {
            var m=new ProceduralMeshBuilder();
            AddTankTurret(m,length,Vector3.zero);
            return m.Build("Tank turret");
        }
        private static void AddTankTurret(ProceduralMeshBuilder m,float length,Vector3 pivot)
        {
            Color turret=CinderPalette.Hex(0x929861);
            m.Cylinder(.29f,.26f,pivot+new Vector3(0,.69f,0),turret,.83f,default,5,8);
            m.Box(new Vector3(length*.43f,.12f,.11f),pivot+new Vector3(length*.36f,.71f,0),turret,default,5);
            m.Box(new Vector3(length*.08f,.16f,.15f),pivot+new Vector3(length*.54f,.71f,0),CinderPalette.Hex(0x292e2b),default,5);
            m.Box(new Vector3(.10f,.055f,.18f),pivot+new Vector3(-length*.06f,.84f,0),CinderPalette.Hex(0x727a46),default,5);
        }
        private static Mesh PatrolBoat(ProceduralMeshBuilder m,float length)
        {
            Color hull=CinderPalette.Hex(0x36535a), deck=CinderPalette.Hex(0xb4b5a6), window=CinderPalette.Hex(0x35576f);
            VoxelMeshBuilder.SteppedBox(m,new Vector3(length*.80f,.32f,.77f),new Vector3(-length*.10f,.19f,0),hull,5,.10f);
            m.Box(new Vector3(length*.22f,.24f,.54f),new Vector3(length*.31f,.23f,0),hull,default,5);
            m.Box(new Vector3(length*.11f,.22f,.32f),new Vector3(length*.445f,.24f,0),hull,default,5);
            m.Box(new Vector3(length*.85f,.055f,.64f),new Vector3(-length*.06f,.36f,0),deck,default,5);
            VoxelMeshBuilder.SteppedBox(m,new Vector3(length*.34f,.36f,.52f),new Vector3(-length*.10f,.55f,0),deck,5,.09f);
            m.Box(new Vector3(length*.27f,.12f,.525f),new Vector3(-length*.08f,.61f,0),window,default,8);
            m.Box(new Vector3(.04f,.12f,.38f),new Vector3(length*.073f,.61f,0),window,default,8);
            m.Box(new Vector3(.05f,.24f,.05f),new Vector3(-length*.14f,.83f,0),hull,default,5);
            m.Box(new Vector3(.19f,.065f,.11f),new Vector3(-length*.14f,.96f,0),new Color(.98f,.68f,.28f),default,8);
            for(int side=-1;side<=1;side+=2)
                m.Box(new Vector3(length*.69f,.065f,.018f),new Vector3(-length*.10f,.28f,side*.39f),new Color(.82f,.40f,.18f),default,8);
            return m.Build("Patrol boat");
        }
        public static Mesh Wire(int index)
        {
            var m=new ProceduralMeshBuilder((uint)(1400+index));
            Color steel=CinderPalette.Hex(0x9a9e91), stake=CinderPalette.Hex(0x70645a);
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(new Vector3(.07f,.52f,.07f),new Vector3(side*.41f,.34f,-.18f),stake,Quaternion.Euler(0,0,side*8),5);
                m.Box(new Vector3(.07f,.30f,.07f),new Vector3(side*.41f,.23f,.19f),stake,default,5);
            }
            m.Seg(new Vector3(-.42f,.47f,-.18f),new Vector3(.42f,.47f,-.18f),.020f,.020f,steel,5,5);
            m.Seg(new Vector3(-.42f,.25f,.19f),new Vector3(.42f,.25f,.19f),.020f,.020f,steel,5,5);
            Vector3 previous=new Vector3(-.42f,.37f,.18f);
            for(int i=1;i<=30;i++)
            {
                float angle=i*Mathf.PI*.2f;
                Vector3 point=new Vector3(-.42f+i*.028f,.37f+Mathf.Sin(angle)*.18f,Mathf.Cos(angle)*.18f);
                m.Seg(previous,point,.020f,.020f,steel,5,5);
                if(i%3==0)m.Seg(point+new Vector3(.06f,-.05f,0),point+new Vector3(-.06f,.05f,0),.017f,.008f,steel,5,5);
                previous=point;
            }
            return m.Build("Barbed wire "+index);
        }
        public static Mesh Rock(int index)
        {
            var m=new ProceduralMeshBuilder((uint)(1500+index));
            var random=new SeededRandom((uint)(1200+index));
            Color stone=CinderPalette.Hex(0x9e826e);
            m.Cylinder(.37f,.28f,new Vector3(-.03f,.26f,.015f),stone,.87f,Quaternion.Euler(8,random.Range(0,40),-12),1,6);
            m.Cylinder(.30f,.22f,new Vector3(-.085f,.43f,.02f),stone*1.12f,.53f,Quaternion.Euler(4,random.Range(8,34),-12),1,6);
            m.Cylinder(.16f,.19f,new Vector3(.235f,.17f,-.19f),stone*.86f,.64f,Quaternion.Euler(7,35,16),1,5);
            return m.Build("Road rock "+index);
        }
        public static Mesh AttackTile(bool impact)
        {
            var m=new ProceduralMeshBuilder();
            m.DefaultSurface=new SurfaceData(SurfaceKind.Plain,.92f,0,.36f);
            Color color=new Color(1,.53f,.07f);
            if(impact)color=new Color(1,.16f,.025f);
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(new Vector3(.86f,.016f,.075f),new Vector3(0,0,side*.40f),color);
                m.Box(new Vector3(.075f,.016f,.73f),new Vector3(side*.40f,0,0),color);
            }
            if(impact)
            {
                m.Box(new Vector3(.58f,.02f,.10f),Vector3.zero,color,Quaternion.Euler(0,45,0));
                m.Box(new Vector3(.58f,.02f,.10f),Vector3.zero,color,Quaternion.Euler(0,-45,0));
                return m.Build("Attack impact tile");
            }
            m.Box(new Vector3(.10f,.016f,.25f),new Vector3(0,0,.05f),color);
            m.Box(new Vector3(.10f,.016f,.08f),new Vector3(0,0,-.17f),color);
            return m.Build("Attack warning tile");
        }
        public static Mesh AttackLight()
        {
            var m=new ProceduralMeshBuilder();
            m.DefaultSurface=new SurfaceData(SurfaceKind.Plain,.92f,0,.43f);
            m.Box(new Vector3(.26f,.13f,.13f),Vector3.zero,new Color(1,.56f,.10f));
            m.Box(new Vector3(.12f,.15f,.15f),new Vector3(.055f,0,0),new Color(1,.89f,.45f));
            return m.Build("Attack light");
        }
        public static Mesh Obstacle(int index)
        {
            return BattlefieldMeshFactory.Cover(index);
        }
    }
}

