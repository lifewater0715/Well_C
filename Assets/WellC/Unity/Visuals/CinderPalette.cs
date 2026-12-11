// Cinderwatch 10-gfx COL / 29-biome Ashen. Three.Color hex values are linearized once.
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public static class CinderPalette
    {
        public static Color Hex(int hex)
        {
            return new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
        }
        public static Color Grass {get{return Hex(0x69634c);}}
        public static Color Earth {get{return Hex(0x5a4d40);}}
        public static Color Stone {get{return Hex(0x767b88);}}
        public static Color Bark {get{return Hex(0x3a3029);}}
        public static Color Wood {get{return Hex(0x7a5c40);}}
    }
}
