using UnityEngine;

namespace WellC.Unity.Visuals
{
    // Decorative cover fits existing blocked cells; perimeter ruins stay off the board.
    public static class BattlefieldMeshFactory
    {
        private static Color Steel { get { return CinderPalette.Hex(0x444a43); } }
        private static Color Concrete { get { return CinderPalette.Hex(0x82796b); } }

        public static void Sandbags(ProceduralMeshBuilder mesh, Vector3 position, int columns, int rows)
        {
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    float stagger = 0;
                    if (y % 2 == 1) stagger = .07f;
                    mesh.Box(new Vector3(.25f, .15f, .27f),
                        position + new Vector3((x - (columns - 1) * .5f) * .23f + stagger, .075f + y * .14f, 0),
                        CinderPalette.Hex(0x938566), Quaternion.Euler(0, (x % 2) * 5, 0), 4);
                }
        }

        public static void Hedgehog(ProceduralMeshBuilder mesh, Vector3 position, float scale)
        {
            foreach (float angle in new[] { -45f, 45f })
                mesh.Box(new Vector3(.12f, 1.05f, .12f) * scale, position + Vector3.up * .37f * scale,
                    Steel, Quaternion.Euler(0, 0, angle), 5);
            mesh.Box(new Vector3(.12f, .12f, .92f) * scale, position + Vector3.up * .32f * scale, Steel, default, 5);
            mesh.Box(Vector3.one * .18f * scale, position + Vector3.up * .37f * scale, Steel * 1.4f, default, 5);
        }

        public static Mesh Cover(int index)
        {
            var mesh = new ProceduralMeshBuilder((uint)(2100 + index));
            if (index % 3 == 0) Sandbags(mesh, Vector3.up * .08f, 3, 3);
            else if (index % 3 == 1) Hedgehog(mesh, Vector3.up * .08f, .85f);
            else
            {
                for (int x = -1; x <= 1; x++)
                {
                    int count = 2;
                    if (x == -1) count = 4;
                    for (int y = 0; y < count; y++)
                        mesh.Box(new Vector3(.23f, .16f, .31f), new Vector3(x * .23f, .16f + y * .16f, 0), Concrete, default, 2);
                }
                mesh.Seg(new Vector3(-.22f, .66f, 0), new Vector3(-.16f, .96f, .08f), .016f, .013f, Steel, 5, 4);
                mesh.Box(new Vector3(.23f, .15f, .23f), new Vector3(.21f, .16f, -.24f), Concrete * .75f, Quaternion.Euler(12, 24, 8), 2);
            }
            return mesh.Build("Battlefield cover " + index);
        }

        public static void Perimeter(ProceduralMeshBuilder mesh, Vector3 position, uint seed)
        {
            var random = new SeededRandom(seed);
            // Jagged masonry, exposed reinforcing bars and scattered shattered blocks.
            for (int x = 0; x < 7; x++)
            {
                int height = 2 + (int)(random.Next() * 5);
                for (int y = 0; y < height; y++)
                    mesh.Box(new Vector3(.32f, .23f, .30f), position + new Vector3(x * .31f - .93f, .115f + y * .22f, .55f),
                        Concrete * random.Range(.7f, 1.05f), default, 2);
                if (x % 2 == 0)
                    mesh.Seg(position + new Vector3(x * .31f - .93f, height * .22f, .55f),
                        position + new Vector3(x * .31f - .89f, height * .22f + .35f, .61f), .017f, .012f, Steel, 5, 4);
            }
            Sandbags(mesh, position + new Vector3(0, 0, -.8f), 7, 2);
            Hedgehog(mesh, position + new Vector3(1.5f, 0, -.8f), 1);
            for (int i = 0; i < 15; i++)
                mesh.Box(new Vector3(random.Range(.12f, .38f), random.Range(.10f, .25f), random.Range(.13f, .35f)),
                    position + new Vector3(random.Range(-1.4f, 1.3f), .06f, random.Range(-.4f, .5f)),
                    Concrete * random.Range(.55f, .9f), Quaternion.Euler(random.Range(-25, 25), random.Range(0, 180), random.Range(-20, 20)), 2);
        }

        public static void Scars(ProceduralMeshBuilder mesh, int row, bool road)
        {
            var random = new SeededRandom((uint)(row + 2300));
            for (int i = 0; i < 3; i++)
            {
                float x = random.Range(-4.9f, 4.9f), z = row + random.Range(-.23f, .23f);
                // Flat shell scars are visual only: no invisible holes in the movement grid.
                mesh.Cylinder(random.Range(.18f, .33f), .008f, new Vector3(x, .086f, z),
                    CinderPalette.Hex(0x38332e), 1, default, 4, 7);
                mesh.Cylinder(.105f, .009f, new Vector3(x, .089f, z), CinderPalette.Hex(0x242523), 1, default, 4, 6);
                if (road)
                    mesh.Box(new Vector3(.66f, .009f, .025f), new Vector3(x, .088f, z),
                        CinderPalette.Hex(0x292c2a), Quaternion.Euler(0, random.Range(-50, 50), 0), 1);
            }
            if (road)
                foreach (float z in new[] { -.31f, .31f })
                    for (int x = -5; x <= 5; x++)
                        mesh.Box(new Vector3(.54f, .007f, .09f), new Vector3(x, .085f, row + z),
                            CinderPalette.Hex(0x38382e), default, 4);
        }

        public static Mesh Smoke()
        {
            var mesh = new ProceduralMeshBuilder();
            mesh.Box(Vector3.one, Vector3.zero, CinderPalette.Hex(0x64615b), default, 8);
            return mesh.Build("Battlefield smoke puff");
        }
    }
}
