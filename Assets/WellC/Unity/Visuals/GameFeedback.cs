// Motion/lifetime adapted from cinderwatch src/40-fx.js fxSparks/updateFX.
// Commit 6640b81286df8b1fd2e5a745b48211c4a9323f83, Copyright (c) 2026 kevintngo.
// MIT ../../ThirdParty/Cinderwatch/LICENSE.txt. Mesh pool and color choices are WellC-specific.
using System.Collections.Generic;
using UnityEngine;
namespace WellC.Unity.Visuals
{
    public sealed class GameFeedback : MonoBehaviour
    {
        private sealed class Fleck { public Transform Transform;public Vector3 Velocity;public float Remaining;public float Life;public float Size;public bool Dust; }
        private readonly List<Fleck> flecks=new List<Fleck>();
        private readonly SeededRandom rng=new SeededRandom(813);
        [SerializeField] private Mesh sparkMesh;
        [SerializeField] private Mesh dustMesh;
        [SerializeField] private Mesh splashMesh;
        [SerializeField] private Material material;
        public void Configure(Material sharedMaterial,Mesh spark,Mesh dust){material=sharedMaterial;sparkMesh=spark;dustMesh=dust;
            var water=new ProceduralMeshBuilder();water.Box(Vector3.one,Vector3.zero,new Color(.26f,.73f,.87f));splashMesh=water.Build("Water splash");}
        public void Burst(Vector3 position,bool hit=false,bool sale=false)
        {
            int count=8;if(hit)count=14;if(sale)count=12;
            for(int i=0;i<count;i++)
            {
                Fleck f=null;
                foreach(var candidate in flecks)if(!candidate.Transform.gameObject.activeSelf){f=candidate;break;}
                if(f==null)
                {
                    var go=new GameObject("Feedback fleck");go.transform.SetParent(transform,false);
                    go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=material;
                    f=new Fleck{Transform=go.transform};flecks.Add(f);
                }
                f.Dust=hit&&i%3==0;
                Mesh mesh=sparkMesh;if(f.Dust)mesh=dustMesh;
                f.Transform.GetComponent<MeshFilter>().sharedMesh=mesh;
                float a=rng.Range(0,Mathf.PI*2),e=rng.Range(.1f,1.3f),speed=rng.Range(.8f,2);
                if(sale)speed*=1.3f;
                f.Velocity=new Vector3(Mathf.Cos(a)*Mathf.Cos(e),Mathf.Sin(e),Mathf.Sin(a)*Mathf.Cos(e))*speed;
                f.Remaining=rng.Range(.25f,.6f);f.Life=f.Remaining;f.Size=rng.Range(.045f,.09f);
                if(f.Dust)f.Size*=2;
                f.Transform.localScale=Vector3.one*f.Size;
                f.Transform.localPosition=position;f.Transform.localRotation=Quaternion.Euler(rng.Range(0,180),rng.Range(0,180),0);
                f.Transform.gameObject.SetActive(true);
            }
        }
        public void Splash(Vector3 position)
        {
            Burst(position,true);
            foreach(var f in flecks)
                if(f.Transform.gameObject.activeSelf)
                {
                    f.Transform.GetComponent<MeshFilter>().sharedMesh=splashMesh;
                    f.Velocity.y=Mathf.Abs(f.Velocity.y)+1;
                }
        }
        private void Update()
        {
            foreach(var f in flecks)
            {
                if(!f.Transform.gameObject.activeSelf)continue;
                float dt=Time.deltaTime;f.Remaining-=dt;
                if(f.Remaining<=0){f.Transform.gameObject.SetActive(false);continue;}
                float gravity=9,drag=.6f;if(f.Dust){gravity=.2f;drag=3;}
                f.Velocity+=Vector3.down*gravity*dt;f.Velocity*=Mathf.Exp(-drag*dt);
                f.Transform.localPosition+=f.Velocity*dt;
                float fade=Mathf.Min(1,f.Remaining/f.Life*2.5f);
                f.Transform.localScale=Vector3.one*f.Size*fade;
            }
        }
        public void Clear(){foreach(var f in flecks)f.Transform.gameObject.SetActive(false);}
    }
}
