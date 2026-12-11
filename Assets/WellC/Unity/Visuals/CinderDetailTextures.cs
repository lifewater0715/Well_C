// Port of Cinderwatch 00-util h2/pnoise/pfbm and 10-gfx makeDetailTextures.
// 6640b81286df8b1fd2e5a745b48211c4a9323f83. Copyright (c) 2026 kevintngo.
// MIT: ../../ThirdParty/Cinderwatch/LICENSE.txt. Layers 6/7 use Plain filler.
using System;
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public static class CinderDetailTextures
    {
        public const int Size=64, Layers=9;
        public static double Hash(int x,int y,int seed)
        {
            unchecked {
                uint h=(uint)x*0x27d4eb2dU ^ (uint)y*0x165667b1U ^ (uint)seed*0x9e3779b1U;
                h=(h^(h>>15))*0x85ebca6bU;h=(h^(h>>13))*0xc2b2ae35U;
                return (h^(h>>16))/4294967296.0;
            }
        }
        static int Mod(int k,int p) {return ((k%p)+p)%p;}
        static double Noise(double x,double y,int px,int py,int seed)
        {
            int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y); double u=x-ix,v=y-iy;
            u=u*u*(3-2*u);v=v*v*(3-2*v);
            double a=Hash(Mod(ix,px),Mod(iy,py),seed),b=Hash(Mod(ix+1,px),Mod(iy,py),seed);
            double c=Hash(Mod(ix,px),Mod(iy+1,py),seed),d=Hash(Mod(ix+1,px),Mod(iy+1,py),seed);
            return a+(b-a)*u+(c-a)*v+(a-b-c+d)*u*v;
        }
        static double Fbm(double x,double y,int period,int seed,int oct)
        {
            double a=.5,sum=0,n=0;int f=1;
            for(int i=0;i<oct;i++){sum+=a*Noise(x*f,y*f,period*f,period*f,seed+i*31);n+=a;a*=.5;f*=2;}
            return sum/n;
        }
        static double Smooth(double a,double b,double x) {double t=Math.Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
        static byte Byte(double x) {return (byte)Math.Clamp(x,0,255);}
        static Color32 Put(double r,double g,double b,double h) {return new Color32(Byte(r*127.5),Byte(g*127.5),Byte(b*127.5),Byte(h*255));}
        public static Color32[][] Generate(int seed=0)
        {
            var data=new Color32[Layers][];for(int l=0;l<Layers;l++)data[l]=new Color32[Size*Size];
            var sites=new double[64,4];
            for(int j=0;j<8;j++)for(int i=0;i<8;i++){int k=j*8+i;sites[k,0]=(i+.2+.6*Hash(i,j,11+seed))*8;sites[k,1]=(j+.2+.6*Hash(i,j,12+seed))*8;sites[k,2]=Hash(i,j,13+seed);sites[k,3]=Hash(i,j,14+seed);}
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                int k=y*Size+x;
                {
                    double n=Fbm(x/8.0,y/8.0,8,1+seed,4),sp=Hash(x,y,3+seed),n2=Fbm(x/16.0,y/16.0,4,5+seed,2);
                    double m=.78+.34*n+(n2-.5)*.2,h=.35+.35*n;
                    if(sp>.985){m+=.14;h+=.4;}else if(sp<.03){m-=.1;h-=.12;}
                    data[0][k]=Put(m*1.02,m,m*.97,h);
                }
                {
                    double n=Fbm(x/8.0,y/8.0,8,21+seed,4),n2=Fbm(x/16.0,y/16.0,4,23+seed,3),n3=Fbm(x/16.0+9,y/16.0+3,4,27+seed,3),crack=0;
                    if(Math.Abs(n2-.5)<.022||Math.Abs(n3-.52)<.016)crack=1;
                    double strata=Math.Sin((y+n2*26)*Math.PI*2/16)*.05,m=.74+.42*n+strata-crack*.34+(Hash(x,y,29+seed)-.5)*.08,h=.3+.6*n-crack*.4;
                    data[1][k]=Put(m,m,m*1.03,h);
                }
                {
                    int row=y/8,ox=0;if((row&1)!=0)ox=8;
                    int bx=(x+ox)/16,lx=(x+ox)%16,ly=y%8;
                    double id=Hash(bx%4,row,31+seed),id2=Hash(bx%4,row,32+seed),n=Noise(x/2.0,y/2.0,32,32,33+seed)-.5;
                    double m=.8+.32*id+n*.2,h=.66+.2*id2+n*.15;
                    if(id2>.86){m-=.12;h-=.22;}if(ly==1||lx==1)m+=.09;if(ly==7||lx==15)m-=.1;
                    double r=m*(1+(id-.5)*.06),g=m,b=m*(1-(id-.5)*.08);
                    if(ly==0||lx==0){r=.46+n*.1;g=r;b=r;h=.12;}
                    data[2][k]=Put(r,g,b,h);
                }
                {
                    int pl=x/8,lx=x%8;double id=Hash(pl,0,41+seed),grain=Noise(x*1.25,y/7.0,80,9,42+pl+seed),g2=Noise(x*2.5,y/3.0,160,21,44+seed);
                    double m=.8+.28*id+(grain-.5)*.34+(g2-.5)*.12,h=.55+grain*.25;int joint=(int)Math.Floor(8+id*48);
                    if(lx==0||y==joint){m=.42;h=.1;}else if(lx==1)m+=.06;else if(lx==7)m-=.08;
                    if((y==(joint+3)%64||y==(joint+61)%64)&&(lx==2||lx==6)){m=.38;h=.8;}
                    double knot=(lx-4)*(lx-4)+(y-(joint+29)%64)*(y-(joint+29)%64);if(knot<5&&id>.5)m-=.2*(1-knot/5);
                    data[3][k]=Put(m*1.03,m,m*.95,h);
                }
                {
                    double d1=1e9,d2=1e9;int closest=0;
                    for(int s=0;s<64;s++){double dx=Math.Abs(x+.5-sites[s,0]),dy=Math.Abs(y+.5-sites[s,1]);if(dx>32)dx=64-dx;if(dy>32)dy=64-dy;double d=Math.Sqrt(dx*dx*.85+dy*dy*1.15);if(d<d1){d2=d1;d1=d;closest=s;}else if(d<d2)d2=d;}
                    double edge=d2-d1,n=Noise(x/2.0,y/2.0,32,32,51+seed)-.5,m,h,r,g,b;
                    if(edge<1.15){m=.36+n*.1;h=.04;r=m*1.04;g=m;b=m*.95;}
                    else{double dome=Smooth(1.15,4.2,edge);m=.7+.42*sites[closest,2]+n*.16+dome*.1;h=.25+.7*dome+n*.1;double warm=(sites[closest,3]-.5)*.12;r=m*(1+warm);g=m;b=m*(1-warm);if(sites[closest,2]>.9){r*=.8;g*=.8;b*=.82;h*=.7;}}
                    data[4][k]=Put(r,g,b,h);
                }
                {
                    double st=Noise(x/3.0,y*1.5,21,96,61+seed)-.5,rust=Fbm(x/16.0,y/16.0,4,63+seed,3),pit=Hash(x,y,65+seed);
                    double m=.92+st*.22,r=m,g=m,b=m*1.03,h=.5+st*.12;
                    if(rust>.58){double t=Smooth(.58,.72,rust);r+=(m*1.05-r)*t;g+=(m*.74-g)*t;b+=(m*.55-b)*t;h-=.08*t;}
                    if(pit<.03){r*=.7;g*=.7;b*=.7;h-=.2;}
                    if((x%16==2||x%16==13)&&(y%16==2||y%16==13)){r*=1.25;g*=1.25;b*=1.25;h=1;}
                    data[5][k]=Put(r,g,b,h);
                }
                double plain=Noise(x/2.0,y/2.0,32,32,91+seed)-.5;
                for(int l=6;l<9;l++)data[l][k]=Put(1+plain*.07,1+plain*.07,1+plain*.07,.5+plain*.1);
            }
            return data;
        }
        public static Texture2DArray Create(Color32[][] pixels,string name,FilterMode filter)
        {
            var t=new Texture2DArray(Size,Size,Layers,TextureFormat.RGBA32,true,true){name=name,filterMode=filter,wrapMode=TextureWrapMode.Repeat,anisoLevel=1};
            for(int l=0;l<Layers;l++)t.SetPixels32(pixels[l],l);t.Apply(true,false);return t;
        }
    }
}
