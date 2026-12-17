using UnityEngine;

namespace Zombtoy.Jack {
    // The FBX nodes share an origin. Rotate each rigid piece about its mechanical pivot.
    public class JackMechanism : MonoBehaviour {
        public enum Motion { Loop, Dormant, WindUp, Reveal, Idle }
        public Motion motion;
        public Transform chest, lid, crank, coil, mask, left, right;
        public bool paused;
        public float elapsed;
        public string Phase { get; private set; }
        static readonly Vector3 Neck = new Vector3(0,1.74f,0);
        static readonly Vector3 Seat = new Vector3(0,.986f,0);
        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        public void Play(Motion next) { motion=next; elapsed=0; Sample(0); }
        void Update() {
            if(!paused) elapsed+=Time.deltaTime;
            Sample(elapsed);
        }
        static void Pivot(Transform t,Vector3 p,Vector3 dest,Quaternion rot,Vector3 scale) {
            t.localScale=scale;
            t.localRotation=rot;
            t.localPosition=dest-rot*Vector3.Scale(p,scale);
        }
        public void Sample(float time) {
            float t=time%9;
            switch(motion) {
                case Motion.Dormant: t=0; break;
                case Motion.WindUp: t=1+time%2; break;
                case Motion.Reveal: t=2.94f+time%3.5f; break;
                case Motion.Idle: t=5; break;
            }
            Phase=t<1?"Dormant":t<3?"Wind-up":t<4.35f?"Reveal":t<8?"Idle":"Reset";
            float wind=Ease(1,3,t);
            float energy=wind*(1-Ease(3,3.38f,t));
            float tremor=Mathf.Sin(time*49)*energy;
            transform.localRotation=Quaternion.Euler(0,0,tremor*2.8f);
            transform.localPosition=Vector3.up*(.028f*Mathf.Abs(tremor));
            float u=Mathf.Max(0,t-3.16f);
            float up=Ease(3.16f,3.47f,t)*(1-Ease(8,8.61f,t));
            float settle=Mathf.Sin(u*15-4.12f)*Mathf.Exp(-Mathf.Max(0,u-.32f)*4)*Ease(.26f,.34f,u);
            float lift=up*(1+.27f*settle+.057f*Mathf.Sin(time*3.3f));
            float open=Ease(3,3.24f,t)*(1-Ease(8.59f,8.95f,t));
            Vector3 hinge=new Vector3(0,1,-.612f);
            Pivot(lid,hinge,hinge,Quaternion.Euler(-open*(111+settle*12)+energy*1.5f*tremor,0,0),Vector3.one);
            Vector3 axle=new Vector3(-.79f,.54f,0);
            Pivot(crank,axle,axle,Quaternion.Euler(-1080*wind,0,0),Vector3.one);
            bool visible=up>.002f;
            if(moving==null) moving=new[]{mask,left,right,coil};
            foreach(var piece in moving) if(piece.gameObject.activeSelf!=visible) piece.gameObject.SetActive(visible);
            if(!visible)return;
            Pivot(coil,Seat,Seat,Quaternion.identity,new Vector3(1,lift,1));
            var center=Seat+(Neck-Seat)*lift;
            float size=Ease(.02f,.84f,up);
            var head=Quaternion.Euler(5*Mathf.Sin(time*3),11*Mathf.Sin(time*1.48f),8*Mathf.Cos(time*2.17f)+settle*13);
            Pivot(mask,Neck,center,head,Vector3.one*size);
            Arm(left,1,center,size,time);
            Arm(right,-1,center,size,time);
        }
        Transform[] moving;

        void Arm(Transform arm,float side,Vector3 center,float size,float time) {
            var offset=Vector3.right*.28f*side;
            var rot=Quaternion.Euler(9*Mathf.Sin(time*3.1f+side),0,side*12*Mathf.Sin(time*3.7f+side));
            Pivot(arm,Neck+offset,center+offset*size,rot,Vector3.one*size);
        }
    }
}
