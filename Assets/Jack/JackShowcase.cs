using UnityEngine;
namespace Zombtoy.Jack {
    [RequireComponent(typeof(Camera))]
    public class JackShowcase : MonoBehaviour {
        public JackMechanism jack;
        public Transform model, knit;
        public enum Finish { Knit, Original, Both }
        public Finish finish;
        JackMechanism knitted;
        public void Style(Finish next){
            finish=next;
            if(next==Finish.Both){
                reference=-1;
                foreach(var item in references)item.SetActive(false);
            }
            model.gameObject.SetActive(next!=Finish.Knit);
            knit.gameObject.SetActive(next!=Finish.Original);
            Frame();
        }
        void LateUpdate(){
            if(!jack.paused)jack.elapsed+=Time.deltaTime;
            jack.Sample(jack.elapsed);
            if(knit.gameObject.activeSelf){
                knitted.motion=jack.motion;
                knitted.Sample(jack.elapsed);
            }
        }
        public GameObject[] references;
        public Material halo;
        public Light key;
        public Transform stage;
        public float yaw=-22, pitch=11, zoom=1;
        public bool spin, neutral, hide;
        public int reference=-1;
        Camera lens;
        readonly string[] labels={"Loop","Dormant","Wind-up","Reveal","Idle"};
        readonly Color mint=new Color(.4f,1,.77f);
        void Awake(){ if(!Application.isEditor) Application.targetFrameRate=60; lens=GetComponent<Camera>();
            knitted=knit.GetComponentInChildren<JackMechanism>(true);
            knitted.enabled=false;
            jack.enabled=false;
            Style(finish); }
        void OnDisable(){Shader.SetGlobalFloat("_JackNeutral",0);}
        void OnRenderImage(RenderTexture source,RenderTexture destination){
            Graphics.Blit(source,destination,halo);
        }
        public void Compare() {
            if(finish==Finish.Both) Style(Finish.Knit);
            reference=(reference+2)%(references.Length+1)-1;
            for(int i=0;i<references.Length;i++)references[i].SetActive(i==reference);
            Frame();
        }
        public void Frame(){
            bool duo=reference>=0||finish==Finish.Both;
            bool large=reference==2;
            model.position=Vector3.right*(large?1.27f:duo?.77f:0);
            knit.position=finish==Finish.Both?Vector3.left*.87f:model.position;
            Shader.SetGlobalVector("_JackFeet", new Vector4(model.position.x,duo?(large?-1.15f:-.87f):20,large?1.4f:.72f,0));
            stage.localScale=new Vector3(large?5.86f:duo?4.76f:2.38f,.132f,large?5.86f:duo?4.76f:2.38f);
            var target=new Vector3(0,large?1.04f:.936f,0);
            float distance=(large?7.55f:duo?5.89f:5.08f)*zoom*Mathf.Max(1,(duo?1.5f:.91f)/lens.aspect);
            transform.position=target+Quaternion.Euler(-pitch,yaw,0)*Vector3.forward*distance;
            transform.LookAt(target);
            Shader.SetGlobalFloat("_JackNeutral",neutral?1:0);
            key.intensity=neutral?1.05f:.83f;
        }
        void Update(){
            if(!Application.isEditor && Input.GetKeyDown(KeyCode.Escape))Application.Quit();
            if(Input.GetKeyDown(KeyCode.Space))jack.Play(JackMechanism.Motion.Loop);
            if(Input.GetKeyDown(KeyCode.V))Style((Finish)(((int)finish+1)%3));
            if(Input.GetKeyDown(KeyCode.Tab))Compare();
            if(Input.GetKeyDown(KeyCode.H))hide=!hide;
            if(Input.GetKeyDown(KeyCode.P))jack.paused=!jack.paused;
            if(Input.GetKeyDown(KeyCode.L))neutral=!neutral;
            for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))jack.Play((JackMechanism.Motion)i);
            if(Input.GetMouseButton(0)&&Input.mousePosition.y>Screen.height*.15f&&Input.mousePosition.y<Screen.height*.82f){
                spin=false;
                yaw+=Input.GetAxisRaw("Mouse X")*4;
                pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*3,1,70);
            }
            if(spin)yaw+=Time.deltaTime*21;
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.051f,.48f,1.55f);
            Frame();
        }
        void Text(Rect r,string msg,int size,Color col,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft){
            var style=new GUIStyle(GUI.skin.label){alignment=anchor,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal};
            style.normal.textColor=col;
            GUI.Label(r,msg,style);
        }
        bool Button(float x,float y,float w,string name,bool on=false){
            var r=new Rect(x,y,w,36);
            var hover=r.Contains(Event.current.mousePosition);
            GUI.color=on?mint:hover?new Color(.21f,.26f,.33f):new Color(.112f,.119f,.18f,.96f);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
            Text(r,name,14,on?new Color(.04f,.09f,.11f):Color.white,true,TextAnchor.MiddleCenter);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void OnGUI(){
            if(hide)return;
            float scale=Mathf.Min(Screen.width/1140f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            var cream=new Color(1,.88f,.68f);
            Text(new Rect(31,22,420,24),"Z O M B T O Y     /     0 6 . 1",14,mint,true);
            Text(new Rect(30,46,460,47),"Jack-in-the-Bane",33,cream,true);
            Text(new Rect(32,94,360,26),finish==Finish.Both?"Original   /   Knit     •     "+jack.Phase:reference<0?jack.Phase:"Scale with "+references[reference].name,17,Color.white);
            Text(new Rect(w-360,24,328,24),"Drag to orbit    /    Scroll to zoom",14,cream,false,TextAnchor.MiddleRight);
            Text(new Rect(w-360,50,328,24),"Space   Replay        H   Hide controls",14,Color.white,false,TextAnchor.MiddleRight);
            if(Button(w-353,89,94,"Knit",finish==Finish.Knit))Style(Finish.Knit);
            if(Button(w-255,89,99,"Original",finish==Finish.Original))Style(Finish.Original);
            if(Button(w-152,89,120,"Both   /   V",finish==Finish.Both))Style(Finish.Both);
            float x=w*.5f-502,y=h-54;
            for(int i=0;i<5;i++){
                if(Button(x+95*i,y,91,labels[i],(int)jack.motion==i))jack.Play((JackMechanism.Motion)i);
            }
            if(Button(x+490,y,84,jack.paused?"Resume":"Pause",jack.paused))jack.paused=!jack.paused;
            if(Button(x+578,y,77,"Orbit",spin))spin=!spin;
            if(Button(x+659,y,96,"Neutral",neutral))neutral=!neutral;
            if(Button(x+759,y,147,"Compare  /  Tab",reference>=0))Compare();
            if(Button(x+910,y,94,"Reset")){spin=neutral=false;zoom=1;yaw=-22;pitch=11;reference=references.Length-1;Compare();jack.paused=false;jack.Play(JackMechanism.Motion.Loop);}
        }
    }
}
