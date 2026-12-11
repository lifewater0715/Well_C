using UnityEngine;
namespace WellC.Unity.Visuals
{
    public sealed class WorkerAnimation : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform head;
        [SerializeField] private Transform[] arms;
        [SerializeField] private Transform[] legs;
        [SerializeField] private bool importedModel;
        [SerializeField] private Quaternion[] armRestRotations;
        private float stepSign = 1;
        private Vector3 moveOffset;
        private float moveAge=1;
        private float hitAge=1;
        private float yaw;
        private bool protection;
        public void Configure(Transform root,Transform headPivot,Transform[] armPivots,Transform[] legPivots)
        {visual=root;head=headPivot;arms=armPivots;legs=legPivots;importedModel=false;ResetPose();}
        // Imported meshes retain their own rest pose beneath the animated wrapper.
        public void ConfigureImported(Transform root)
        {visual=root;head=null;arms=new Transform[0];legs=new Transform[0];importedModel=true;ResetPose();}
        public void ConfigureImportedArms(Transform[] armPivots)
        {
            arms=armPivots;
            armRestRotations=new Quaternion[arms.Length];
            for(int i=0;i<arms.Length;i++)armRestRotations[i]=arms[i].localRotation;
            ResetPose();
        }
        public void Step(Vector3 previousWorldPosition,Vector2Int direction)
        {
            moveOffset=transform.InverseTransformPoint(previousWorldPosition+visual.localPosition);
            moveAge=0;
            stepSign=-stepSign;
            yaw=Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg;
        }
        public void Hit() {hitAge=0;}
        public void SetProtection(bool value) {protection=value;}
        public void ResetPose()
        {
            moveAge=1;hitAge=1;yaw=0;moveOffset=Vector3.zero;protection=false;stepSign=1;
            if(visual==null)return;
            visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one;
            if(importedModel)
            {
                if(arms!=null && armRestRotations!=null)
                    for(int i=0;i<arms.Length;i++)arms[i].localRotation=armRestRotations[i];
                return;
            }
            head.localRotation=Quaternion.identity;
            foreach(var arm in arms)arm.localRotation=Quaternion.identity;
            foreach(var leg in legs)leg.localRotation=Quaternion.identity;
        }
        private void LateUpdate() {AdvancePose(Time.deltaTime,Time.time);}
        public void AdvancePose(float deltaTime,float clock)
        {
            if(visual==null)return;
            moveAge=Mathf.Min(1,moveAge+deltaTime/.14f);
            hitAge=Mathf.Min(1,hitAge+deltaTime/.32f);
            float hop=Mathf.Sin(moveAge*Mathf.PI);
            float recoil=Mathf.Sin(hitAge*Mathf.PI)*(1-hitAge);
            float breathe=Mathf.Sin(clock*3)*.012f;
            Vector3 offset=moveOffset*(1-Mathf.SmoothStep(0,1,moveAge));
            offset.y+=hop*.18f+breathe;
            offset+=Quaternion.Euler(0,yaw,0)*Vector3.back*recoil*.12f;
            visual.localPosition=offset;
            visual.localRotation=Quaternion.Euler(-recoil*18,yaw,0);
            float blink=0;if(protection)blink=Mathf.Sin(clock*18)*.045f;
            visual.localScale=new Vector3(1+recoil*.18f,1+breathe-recoil*.25f+blink,1+recoil*.18f);
            if(importedModel)
            {
                float sway=Mathf.Sin(moveAge*Mathf.PI*2)*7f;
                visual.localRotation=Quaternion.Euler(-hop*12-recoil*18,yaw,sway);
                visual.localScale=new Vector3(1+hop*.06f+recoil*.18f,1-hop*.06f+breathe-recoil*.25f+blink,1+hop*.06f+recoil*.18f);
                if(arms!=null && armRestRotations!=null)
                {
                    float armSwing=hop*35*stepSign+Mathf.Sin(clock*3)*3;
                    for(int i=0;i<arms.Length;i++)
                    {
                        float angle=armSwing;
                        if(i==1)angle=-angle;
                        arms[i].localRotation=Quaternion.Euler(angle-recoil*25,0,0)*armRestRotations[i];
                    }
                }
                return;
            }
            head.localRotation=Quaternion.Euler(Mathf.Sin(clock*2)*2-recoil*10,0,0);
            float swing=hop*35;
            arms[0].localRotation=Quaternion.Euler(swing-recoil*45,0,-3-Mathf.Sin(clock*3)*2);
            arms[1].localRotation=Quaternion.Euler(-swing-recoil*45,0,3+Mathf.Sin(clock*3)*2);
            legs[0].localRotation=Quaternion.Euler(-swing,0,0);
            legs[1].localRotation=Quaternion.Euler(swing,0,0);
        }
    }
}
