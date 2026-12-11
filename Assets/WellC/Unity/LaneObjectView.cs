using UnityEngine;
using WellC.Core;
namespace WellC.Unity
{
    // Serialized index links the generated scene view to the core object list after reload.
    public sealed class LaneObjectView : MonoBehaviour
    {
        [SerializeField] private int objectIndex;
        [SerializeField] private Transform turret;
        public void Configure(int index,Transform tankTurret=null) { objectIndex=index;turret=tankTurret; }
        public void Sync(LaneSimulation lanes)
        {
            var body=lanes.Objects[objectIndex];
            bool visible=true;
            if(body.Kind==MovingKind.Train)visible=lanes.RailPhase==TrainPhase.Passing;
            gameObject.SetActive(visible);
            float lift=0,pitch=0,roll=0;
            double heading=body.Velocity;
            if(body.CrashSecondsRemaining>0)
            {
                float progress=1f-(float)(body.CrashSecondsRemaining/LaneSimulation.TrafficCrashSeconds);
                float bounce=Mathf.Sin(progress*Mathf.PI);
                lift=bounce*.40f;
                pitch=bounce*17f;
                roll=bounce*12f;
                heading=-heading;
                if(heading<0)roll=-roll;
            }
            transform.localPosition=new Vector3((float)body.X,lift,body.Row);
            float yaw=0; if(heading<0)yaw=180;
            transform.localRotation=Quaternion.Euler(pitch,yaw,roll);
            if(turret!=null)SyncTurret(lanes,body,yaw);
        }
        private void SyncTurret(LaneSimulation lanes,LaneObject body,float yaw)
        {
            float angle=0;
            foreach(var attack in lanes.Attacks)
            {
                if(attack.Source!=body || (attack.Phase!=LaneAttackPhase.Warning && attack.Phase!=LaneAttackPhase.Impact))continue;
                if(attack.Kind==LaneAttackKind.TankSweep)
                {
                    if(attack.Phase==LaneAttackPhase.Warning)angle=(float)attack.PhaseProgress*72f;
                    else angle=72f+(float)attack.PhaseProgress*360f;
                }
                else if(attack.Kind==LaneAttackKind.TankShell)
                {
                    float dx=attack.TargetX-(float)body.X,dz=attack.TargetRow-body.Row;
                    if(dx*dx+dz*dz>.0001f)angle=Mathf.Atan2(-dz,dx)*Mathf.Rad2Deg-yaw;
                }
                break;
            }
            turret.localRotation=Quaternion.Euler(0,angle,0);
        }
    }
}
