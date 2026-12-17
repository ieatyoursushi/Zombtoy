using UnityEngine;
using System.IO;
using Zombtoy.Jack;
var viewer=Object.FindFirstObjectByType<JackShowcase>();
var cam=viewer.GetComponent<Camera>();
var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
var previous=RenderTexture.active;
var target=cam.targetTexture;
Directory.CreateDirectory("Builds/Jack/Frames");
try{
    cam.targetTexture=rt;
    viewer.jack.Play(JackMechanism.Motion.Loop);
    for(int i=0;i<270;i++){
        float t=i/30f;
        viewer.yaw=-18-21*Mathf.Sin(t*Mathf.PI*2/9);
        viewer.pitch=11+8*Mathf.Cos(t*Mathf.PI*2/9);
        viewer.Frame();
        viewer.jack.Sample(t);
        if(viewer.knit.gameObject.activeSelf){
            var knit=viewer.knit.GetComponentInChildren<JackMechanism>();
            knit.motion=viewer.jack.motion;
            knit.Sample(t);
        }
        cam.Render();
        RenderTexture.active=rt;
        image.ReadPixels(new Rect(0,0,1280,720),0,0);
        image.Apply();
        File.WriteAllBytes("Builds/Jack/Frames/"+i.ToString("D3")+".jpg",image.EncodeToJPG(96));
    }
}finally{
    cam.targetTexture=target;
    RenderTexture.active=previous;
    RenderTexture.ReleaseTemporary(rt);
    Object.Destroy(image);
}
return "Render complete";
