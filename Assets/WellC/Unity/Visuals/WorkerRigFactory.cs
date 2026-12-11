using UnityEngine;
namespace WellC.Unity.Visuals
{
    // New WellC rig. Cinderwatch 50-rig's separate body/head/limb responsibility informed the structure.
    public static class WorkerRigFactory
    {
        public static WorkerAnimation Create(Transform parent, Material material)
        {
            var root = new GameObject("Worker visual rig"); root.transform.SetParent(parent, false);
            Color cyan = new Color(.05f, .85f, .9f);
            var body = new ProceduralMeshBuilder(101);
            VoxelMeshBuilder.SteppedBox(body,new Vector3(.4f,.42f,.28f),new Vector3(0,.43f,0),cyan);
            VoxelMeshBuilder.SteppedBox(body,new Vector3(.29f,.32f,.15f),new Vector3(0,.45f,-.2f),new Color(.22f,.3f,.35f));
            Part(root.transform,"Body",body,Vector3.down*.56f,material);
            var head = new ProceduralMeshBuilder(102);
            VoxelMeshBuilder.SteppedBox(head,new Vector3(.32f,.28f,.3f),Vector3.zero,new Color(.93f,.68f,.42f));
            VoxelMeshBuilder.SteppedBox(head,new Vector3(.4f,.12f,.38f),Vector3.up*.17f,new Color(1,.74f,.13f));
            VoxelMeshBuilder.SteppedBox(head,new Vector3(.30f,.12f,.28f),Vector3.up*.26f,new Color(.90f,.60f,.07f),8,.06f);
            Transform headPivot=Part(root.transform,"Head",head,new Vector3(0,.23f,0),material);
            Transform[] arms=new Transform[2],legs=new Transform[2];
            for(int i=0;i<2;i++)
            {
                float side=-1;if(i==1)side=1;
                var arm=new ProceduralMeshBuilder((uint)(103+i));
                VoxelMeshBuilder.SteppedBox(arm,new Vector3(.13f,.38f,.14f),Vector3.down*.17f,cyan*.8f);
                arms[i]=Part(root.transform,"Arm "+i,arm,new Vector3(side*.27f,.01f,0),material);
                var leg=new ProceduralMeshBuilder((uint)(105+i));
                VoxelMeshBuilder.SteppedBox(leg,new Vector3(.16f,.2f,.23f),new Vector3(0,-.1f,.03f),new Color(.22f,.3f,.35f));
                legs[i]=Part(root.transform,"Leg "+i,leg,new Vector3(side*.12f,-.36f,0),material);
            }
            var animation=parent.gameObject.AddComponent<WorkerAnimation>();
            animation.Configure(root.transform,headPivot,arms,legs);return animation;
        }
        private static Transform Part(Transform parent,string name,ProceduralMeshBuilder mesh,Vector3 position,Material material)
        {
            var part=new GameObject(name);part.transform.SetParent(parent,false);part.transform.localPosition=position;
            part.AddComponent<MeshFilter>().sharedMesh=mesh.Build("Worker "+name);
            part.AddComponent<MeshRenderer>().sharedMaterial=material;return part.transform;
        }
    }
}
