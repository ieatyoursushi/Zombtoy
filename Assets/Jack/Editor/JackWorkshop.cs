using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using Zombtoy.Jack;
using Object=UnityEngine.Object;

public static class JackWorkshop {
    const string Dir="Assets/Jack/";
    const string ScenePath=Dir+"JackInTheBane_Showcase.unity";
    static T Asset<T>(string name) where T:Object => AssetDatabase.LoadAssetAtPath<T>(Dir+name);
    static Material Paint(string name,string shader="Enamel"){
        var m=Asset<Material>(name+".mat");
        if(!m){
            m=new Material(Shader.Find("Jack/"+shader));
            AssetDatabase.CreateAsset(m,Dir+name+".mat");
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static Material Enamel(string name){
        var m=Paint(name);
        var colors=new Dictionary<string,string>{
            {"Gold","E99938"},{"Bright","FFCF70"},{"Velvet","AB193E"},{"Wine","541336"},{"Teal","125161"},
            {"Ivory","FFE3B2"},{"Ink","161126"},{"Night","231D40"},{"Metal","755D77"},{"Cherry","F13842"},{"Neon","40FF98"}
        };
        ColorUtility.TryParseHtmlString("#"+colors[name],out var c);
        m.color=c;
        m.SetFloat("_Metal",name=="Gold"||name=="Metal"||name=="Bright"?1:0);
        m.SetFloat("_Glow",name=="Neon"?1:0);
        return m;
    }
    static GameObject Reference(string name){
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+name+".prefab");
        var renderer=source.GetComponentsInChildren<Renderer>().First(r=>r is MeshRenderer||r is SkinnedMeshRenderer);
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        Mesh mesh;
        if(renderer is SkinnedMeshRenderer skin){
            mesh=Asset<Mesh>(name+".asset");
            bool create=!mesh;
            if(create)mesh=new Mesh();
            skin.BakeMesh(mesh,true);
            if(create)AssetDatabase.CreateAsset(mesh,Dir+name+".asset");
            else EditorUtility.SetDirty(mesh);
        } else {
            mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            g.transform.localScale=renderer.transform.lossyScale;
        }
        g.GetComponent<MeshFilter>().sharedMesh=mesh;
        var view=g.GetComponent<MeshRenderer>();
        view.sharedMaterials=renderer.sharedMaterials;
        g.transform.rotation=renderer.transform.rotation;
        var b=view.bounds;
        g.transform.position=new Vector3((name=="Hellephant"?-1.15f:-.87f)-b.center.x,-b.min.y,-b.center.z);
        g.SetActive(false);
        return g;
    }
    static Transform Shape(PrimitiveType kind,string name,Material m){
        var g=GameObject.CreatePrimitive(kind);g.name=name;
        g.GetComponent<Renderer>().sharedMaterial=m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g.transform;
    }
    static GameObject Knit(GameObject original){
        var copy=Object.Instantiate(original);
        copy.name="Jack - Night Knit";
        var yarn=new Dictionary<string,string>{
            {"Gold","876353"},{"Bright","C59269"},{"Velvet","732542"},{"Wine","351D39"},
            {"Teal","244257"},{"Ivory","777787"},{"Ink","0B0915"},{"Night","242137"},
            {"Metal","565268"},{"Cherry","A63855"}
        };
        foreach(var r in copy.GetComponentsInChildren<MeshRenderer>()){
            r.sharedMaterials=r.sharedMaterials.Select(src=>{
                if(src.name=="Neon"||src.name=="Metal")return src;
                var m=Paint("Knit"+src.name,"Knitted");
                ColorUtility.TryParseHtmlString("#"+yarn[src.name],out var color);
                m.color=color;
                m.SetFloat("_Patch",src.name=="Ivory"?1:src.name=="Velvet"?2:0);
                return m;
            }).ToArray();
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(copy,Dir+"JackKnit.prefab",InteractionMode.AutomatedAction);
        return copy;
    }
    public static void Make(){
        if(EditorApplication.isPlaying||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save open work before generating the showcase.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.49f,.47f,.55f);
        var root=new GameObject("Jack-in-the-Bane");
        root.transform.localScale=Vector3.one*.59f;
        var pivot=new GameObject("Mechanism");
        pivot.transform.SetParent(root.transform,false);
        var jack=pivot.AddComponent<JackMechanism>();
        var model=Asset<GameObject>("Jack.fbx");
        foreach(var mr in model.GetComponentsInChildren<MeshRenderer>()){
            var obj=new GameObject(mr.name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(pivot.transform,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mr.GetComponent<MeshFilter>().sharedMesh;
            obj.GetComponent<MeshRenderer>().sharedMaterials=mr.sharedMaterials.Select(m=>Enamel(m.name)).ToArray();
        }
        jack.chest=pivot.transform.Find("Chest");jack.mask=pivot.transform.Find("Mask");
        jack.lid=pivot.transform.Find("Lid");jack.crank=pivot.transform.Find("Crank");
        jack.left=pivot.transform.Find("PawL");jack.right=pivot.transform.Find("PawR");jack.coil=pivot.transform.Find("Coil");
        jack.lid.localRotation=Quaternion.Euler(-111,0,0);
        var hinge=new Vector3(0,1,-.612f);
        jack.lid.localPosition=hinge-jack.lid.localRotation*hinge;
        PrefabUtility.SaveAsPrefabAssetAndConnect(root,Dir+"Jack.prefab",InteractionMode.AutomatedAction);
        var camera=new GameObject("Showcase",typeof(Camera),typeof(AudioListener));
        camera.tag="MainCamera";
        var cam=camera.GetComponent<Camera>();
        cam.fieldOfView=30;cam.nearClipPlane=.035f;cam.farClipPlane=40;cam.allowHDR=true;cam.allowMSAA=true;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
        camera.transform.position=new Vector3(-1.7f,1.9f,4.36f);
        camera.transform.LookAt(Vector3.up*.986f);
        var show=camera.AddComponent<JackShowcase>();
        show.knit=Knit(root).transform;
        root.SetActive(false);
        show.model=root.transform;show.jack=jack;show.halo=Paint("Halation","Halo");
        show.references=new[]{"Zombunny","ZomBear","Hellephant","ZomDuckk","Clown"}.Select(Reference).ToArray();
        show.key=new GameObject("Key",typeof(Light)).GetComponent<Light>();
        show.key.type=LightType.Directional;show.key.transform.rotation=Quaternion.Euler(42,213,0);
        var baseMat=Paint("Carousel","Stage");baseMat.SetFloat("_Floor",1);
        show.stage=Shape(PrimitiveType.Cylinder,"Carousel",baseMat);
        show.stage.localScale=new Vector3(2.32f,.132f,2.32f);show.stage.position=Vector3.down*.132f;
        var bg=Shape(PrimitiveType.Quad,"Dusk",Paint("Dusk","Stage"));
        bg.SetParent(camera.transform,false);bg.localPosition=Vector3.forward*16;bg.localScale=new Vector3(80,16,1);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Save failed");
    }
    public static void Build(){
        var result=BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/Jack/Jack-in-the-Bane.app",BuildTarget.StandaloneOSX,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
