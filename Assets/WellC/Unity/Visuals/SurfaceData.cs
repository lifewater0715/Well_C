using UnityEngine;
namespace WellC.Unity.Visuals
{
    public enum SurfaceKind { Dirt=0, Rock=1, Masonry=2, Wood=3, Cobble=4, Metal=5, Plain=8 }
    public readonly struct SurfaceData
    {
        public readonly SurfaceKind Kind;
        public readonly float Roughness, Sway, Emission;
        public SurfaceData(SurfaceKind kind,float roughness=.92f,float sway=0,float emission=0)
        { Kind=kind;Roughness=roughness;Sway=sway;Emission=emission; }
        public Vector4 Packed { get { return new Vector4((float)Kind,Roughness,Sway,Emission); } }
        public static SurfaceData For(float layer)
        {
            float rough=.92f;
            if(layer==5)rough=.58f;
            if(layer==3)rough=.88f;
            if(layer==4)rough=.85f;
            return new SurfaceData((SurfaceKind)Mathf.RoundToInt(layer),rough);
        }
    }
}
