using System.Collections.Generic;
using UnityEngine;
using WellC.Unity.Visuals;
using WellC.Core;

namespace WellC.Unity
{
    public sealed class WorldBuilder : MonoBehaviour
    {
        [SerializeField] private GridPlayer player;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private List<VehicleHazard> vehicles = new List<VehicleHazard>();
        [SerializeField] private List<LaneObjectView> laneViews = new List<LaneObjectView>();
        [SerializeField] private List<GameObject> railLamps = new List<GameObject>();
        [SerializeField] private List<ScrapPickupView> pickups = new List<ScrapPickupView>();
        [SerializeField] private Material surfaceMaterial;
        [SerializeField] private Mesh scrapMesh;
        [SerializeField] private Material scrapMaterial;
        [SerializeField] private Material scrapOutlineMaterial;
        [SerializeField] private GameFeedback feedback;
        [SerializeField] private LaneAttackPresentation attackPresentation;
        public GridPlayer Player { get { return player; } }
        public IReadOnlyList<VehicleHazard> Vehicles { get { return vehicles; } }
        public IReadOnlyList<ScrapPickupView> Pickups { get { return pickups; } }
        public GameFeedback Feedback { get { return feedback; } }
        public void Build()
        {
            surfaceMaterial=VisualEnvironment.CreateMaterial();
            var level = new LevelDefinition();
            for(int z=0;z<=12;z++)Object("Terrain row "+z,CrossingMeshFactory.Terrain(z,level.KindAt(z)),Vector3.zero);
            for(int z=-18;z<0;z+=6)Object("Background band "+z,CrossingMeshFactory.BackgroundChunk(z),Vector3.zero);
            for(int z=13;z<=30;z+=6)Object("Background band "+z,CrossingMeshFactory.BackgroundChunk(z),Vector3.zero);
            for(int z=-18;z<=30;z+=6)for(int side=-1;side<=1;side+=2)Object("Outer chunk "+z+" "+side,CrossingMeshFactory.OuterChunk(z,side),Vector3.zero);
            int obstacleIndex=0;
            foreach(var cell in level.Obstacles)
                Object("Battlefield cover "+cell.X+","+cell.Row,CrossingMeshFactory.Obstacle(obstacleIndex++),new Vector3(cell.X,0,cell.Row));
            int wireIndex=0;
            foreach(var cell in level.WireCells)
                Object("Barbed wire "+cell.X+","+cell.Row,CrossingMeshFactory.Wire(wireIndex++),new Vector3(cell.X,0,cell.Row));
            int rockIndex=0;
            foreach(var cell in level.RockCells)
                Object("Road rock "+cell.X+","+cell.Row,CrossingMeshFactory.Rock(rockIndex++),new Vector3(cell.X,0,cell.Row));
            var lampMesh=new ProceduralMeshBuilder();
            lampMesh.DefaultSurface=new SurfaceData(SurfaceKind.Plain,.92f,0,.3f);
            lampMesh.Box(new Vector3(.25f,.25f,.25f),Vector3.zero,new Color(1,.21f,.06f));
            Mesh warningMesh=lampMesh.Build("Rail warning lamp");
            var warningMaterial=new Material(surfaceMaterial){name="WellC Rail warning glow"};
            warningMaterial.SetFloat("_Emission",0);
            for(int side=-1;side<=1;side+=2)
            {
                var pole=new ProceduralMeshBuilder();pole.DefaultLayer=5;
                pole.Box(new Vector3(.12f,1.2f,.12f),Vector3.up*.7f,new Color(.5f,.48f,.38f));
                pole.Box(new Vector3(.55f,.10f,.12f),Vector3.up*1.27f,new Color(.9f,.73f,.4f),Quaternion.Euler(0,0,35));
                pole.Box(new Vector3(.55f,.10f,.12f),Vector3.up*1.27f,new Color(.9f,.73f,.4f),Quaternion.Euler(0,0,-35));
                Object("Rail crossing sign",pole.Build("Rail sign "+side),new Vector3(side*5.8f,0,9));
                var lamp=Object("Rail warning light",warningMesh,new Vector3(side*5.8f,1.05f,8.9f));
                lamp.GetComponent<MeshRenderer>().sharedMaterial=warningMaterial;
                railLamps.Add(lamp);
            }
            var sell=new ProceduralMeshBuilder();
            sell.Box(new Vector3(.94f,.006f,.94f),new Vector3(0,.085f,0),new Color(.18f,.92f,.47f));
            sell.Box(new Vector3(.62f,.004f,.12f),new Vector3(0,.09f,0),new Color(.83f,1,.73f));
            Object("SELL - return here",sell.Build("Sell tile"),Vector3.zero);
            var paving=new ProceduralMeshBuilder();
            paving.Box(new Vector3(2,.006f,1.5f),new Vector3(-2.9f,.082f,-.65f),new Color(.36f,.34f,.28f),default,4);
            paving.Box(new Vector3(2.4f,.25f,.28f),new Vector3(-3,.16f,-1.55f),new Color(.30f,.29f,.27f),default,2);
            Object("Cobble yard and masonry retaining plinth",paving.Build("Cobble masonry"),Vector3.zero);
            var yard=new ProceduralMeshBuilder();
            yard.Merge(PropMeshFactory.Crate(12,.65f),new Vector3(-3,.1f,-.75f),Quaternion.Euler(0,12,0),1,Color.white,0,.6f,.65f);
            yard.Merge(PropMeshFactory.Barrel(13,1.3f),new Vector3(-2,.1f,-.75f),Quaternion.identity,1,Color.white,0,.6f,.65f);
            BattlefieldMeshFactory.Sandbags(yard,new Vector3(-3,.1f,-1.35f),12,3);
            yard.Merge(PropMeshFactory.Crate(15,.8f),new Vector3(4,.1f,12.7f),Quaternion.Euler(0,-12,0),1,Color.white,0,.8f,.65f);
            Object("Frontline scrap collection post",yard.Build("Yard props"),Vector3.zero);
            var playerObject=new GameObject("Player - Wolcheon Ribe");playerObject.transform.SetParent(transform,false);
            playerObject.transform.localPosition=new Vector3(0,.65f,0);
            RibeCharacterFactory.Create(playerObject.transform);
            player=playerObject.AddComponent<GridPlayer>();
            scrapMesh=PropMeshFactory.Scrap(303);
            scrapMaterial=new Material(surfaceMaterial){name="WellC Scrap glow"};
            scrapMaterial.SetFloat("_Emission",.22f);
            scrapOutlineMaterial=new Material(Shader.Find("WellC/ScrapOutline")){name="WellC Scrap outline"};
            scrapOutlineMaterial.SetFloat("_OutlineWidth",.035f);
            AddScrap(-1,1,6,120);AddScrap(1,2,6,120);AddScrap(-3,5,12,12);AddScrap(3,5,12,12);
            AddScrap(-2,8,16,12);AddScrap(2,8,16,12);AddScrap(-3,11,20,12);AddScrap(0,12,20,12);AddScrap(3,11,20,12);
            var simulation=new LaneSimulation(level);
            for(int i=0;i<simulation.Objects.Count;i++)
            {
                LaneObject body=simulation.Objects[i];
                var view=Object(body.Kind+" lane body "+i,CrossingMeshFactory.Moving(body,i,false),Vector3.zero).AddComponent<LaneObjectView>();
                Transform turret=null;
                if(body.Kind==MovingKind.Tank)
                {
                    turret=Object("Tank turret",CrossingMeshFactory.TankTurret((float)body.Length),Vector3.zero).transform;
                    turret.SetParent(view.transform,false);
                    turret.localPosition=CrossingMeshFactory.TankTurretPivot((float)body.Length);
                }
                view.Configure(i,turret); laneViews.Add(view);
            }
            feedback=gameObject.AddComponent<GameFeedback>();
            var spark=new ProceduralMeshBuilder();spark.Box(Vector3.one,Vector3.zero,new Color(1,.66f,.13f));
            var dust=new ProceduralMeshBuilder();dust.Box(Vector3.one,Vector3.zero,new Color(.7f,.58f,.42f));
            feedback.Configure(surfaceMaterial,spark.Build("Spark"),dust.Build("Dust"));
            attackPresentation=gameObject.AddComponent<LaneAttackPresentation>();
            attackPresentation.Configure(surfaceMaterial);
            SyncLanes(simulation);
            var cameraObject=new GameObject("Game Camera");cameraObject.transform.SetParent(transform,false);
            gameCamera=cameraObject.AddComponent<Camera>();gameCamera.tag="MainCamera";gameCamera.orthographic=true;
            gameCamera.clearFlags=CameraClearFlags.SolidColor;gameCamera.backgroundColor=new Color(.15f,.21f,.29f);
            gameCamera.nearClipPlane=.1f;gameCamera.farClipPlane=80;cameraObject.AddComponent<QuarterViewCamera>();
            VisualEnvironment.Setup(transform,gameCamera,surfaceMaterial);
            gameCamera.GetComponent<CinderPixelCamera>().focusTarget=player.transform;FitCamera();
            Font guideFont=null;
#if UNITY_EDITOR
            guideFont=UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/WellC/Fonts/NotoSansKR/NotoSansKR[wght].ttf");
#endif
            gameObject.AddComponent<NearestScrapGuide>().Configure(gameCamera,guideFont);
        }
        public void FitCamera()
        {
            if(gameCamera==null)return;
            gameCamera.GetComponent<QuarterViewCamera>().Follow(gameCamera,player.transform.position);
        }
        private GameObject Object(string label,Mesh mesh,Vector3 position)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);go.transform.localPosition=position;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=surfaceMaterial;
            return go;
        }
        private void AddScrap(int x,int z,int amount,float respawn)
        {
            var pickup=Object("Scrap "+amount,scrapMesh,new Vector3(x,.4f,z)).AddComponent<ScrapPickupView>();
            pickup.GetComponent<MeshRenderer>().sharedMaterial=scrapMaterial;
            pickup.gameObject.AddComponent<ScrapVisual>().Configure(scrapOutlineMaterial);
            pickup.Configure(new Vector2Int(x,z),amount,respawn);pickups.Add(pickup);
        }
        public void SyncLanes(LaneSimulation lanes)
        {
            foreach(var view in laneViews)view.Sync(lanes);
            bool flash=lanes.RailPhase==TrainPhase.Warning && Mathf.FloorToInt(Time.unscaledTime*7)%2==0;
            foreach(var lamp in railLamps)lamp.SetActive(flash);
            if(attackPresentation!=null)attackPresentation.Sync(lanes,feedback);
        }
        public void ShowTrafficCrashes(LaneSimulation lanes)
        {
            foreach(var crash in lanes.Crashes)
                feedback.Burst(new Vector3(crash.Rock.X,.48f,crash.Rock.Row),true);
        }
        public void ResetCamera()
        {
            gameCamera.GetComponent<QuarterViewCamera>().ResetFollow(); FitCamera();
        }
        public ScrapDropView CreateDrop(int id,Vector2Int cell)
        {
            var view=Object("Dropped scrap "+id,scrapMesh,Vector3.zero).AddComponent<ScrapDropView>();
            view.GetComponent<MeshRenderer>().sharedMaterial=scrapMaterial;view.Configure(id,cell);
            view.gameObject.AddComponent<ScrapVisual>().Configure(scrapOutlineMaterial);return view;
        }
    }
}
