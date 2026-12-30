using System.Linq;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
var scene=EditorSceneManager.NewPreviewScene();
var prefabs="Assets/Collector Drafts";
var art="ArtSource/Collector";
if(!AssetDatabase.IsValidFolder(prefabs)) AssetDatabase.CreateFolder("Assets","Collector Drafts");
var parts=new Dictionary<string,(Mesh mesh, Material[] materials)>();
foreach(var name in new[]{"Zombunny","ZomBear","Hellephant","Clown","ZomDuckk"})
{
 var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+name+".prefab");
 var body=source.GetComponentInChildren<SkinnedMeshRenderer>(true);
 parts.Add(name,(body.sharedMesh,body.sharedMaterials));
}
GameObject Root(string name)
{
 var root=new GameObject(name);
 SceneManager.MoveGameObjectToScene(root,scene);
 return root;
}
void Part(GameObject root,string kind,float x,float y,float z,float height,float yaw,float tilt,float pitch)
{
 var part=parts[kind];
 var hinge=Root(kind);
 hinge.transform.SetParent(root.transform,false);
 hinge.transform.localPosition=new Vector3(x,y,z);
 hinge.transform.localRotation=Quaternion.Euler(pitch,yaw,tilt);
 var g=Root("Original mesh");
 g.transform.SetParent(hinge.transform,false);
 var bound=part.mesh.bounds;
 float scale=height/bound.size.y;
 g.transform.localScale=Vector3.one*scale;
 g.transform.localPosition=-new Vector3(bound.center.x,bound.min.y,bound.center.z)*scale;
 g.AddComponent<MeshFilter>().sharedMesh=part.mesh;
 g.AddComponent<MeshRenderer>().sharedMaterials=part.materials;
}
var cast=new List<CollectorMesh>();
foreach(var row in parts)
{
 var (mesh,materials)=row.Value;
 var data=new CollectorMesh { name=row.Key, vertices=mesh.vertices, uv=mesh.uv,
    sections=Enumerable.Range(0,mesh.subMeshCount).Select(i=>new CollectorSection { triangles=mesh.GetTriangles(i) }).ToArray(),
    materials=materials.Select(m=>new CollectorMaterial {
       name=m.name, color=m.HasProperty("_Color")?m.color:Color.white,
       emission=m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor"):Color.black,
       diffuse=m.HasProperty("_MainTex")?AssetDatabase.GetAssetPath(m.GetTexture("_MainTex")):"",
       glow=m.HasProperty("_EmissionMap")?AssetDatabase.GetAssetPath(m.GetTexture("_EmissionMap")):""
    }).ToArray()
 };
 cast.Add(data);
}
System.IO.File.WriteAllText("/tmp/zombtoy-collector-cast.json",Newtonsoft.Json.JsonConvert.SerializeObject(new { cast = cast.Select(c => new {
 c.name, vertices = c.vertices.Select(v => new { v.x, v.y, v.z }),
 uv = c.uv.Select(v => new { v.x, v.y }), c.sections,
 materials = c.materials.Select(m => new { m.name, m.diffuse, m.glow,
 color = new { m.color.r, m.color.g, m.color.b, m.color.a },
 emission = new { m.emission.r, m.emission.g, m.emission.b, m.emission.a } })
 }) }));
try
{
 var layout = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(art + "/CastLayout.json"));
 foreach (var draft in layout.Properties())
 {
  var root = Root(draft.Name);
  foreach (var piece in draft.Value)
   Part(root,(string)piece[0],(float)piece[1],(float)piece[2],(float)piece[3],(float)piece[4],
    (float)piece[5],(float)piece[6],(float)piece[7]);
  PrefabUtility.SaveAsPrefabAsset(root, prefabs + "/" + draft.Name + ".prefab");
 }
 AssetDatabase.SaveAssets();
 return "Saved three render-only prefabs from all five original enemies";
}
finally { EditorSceneManager.ClosePreviewScene(scene); }

[System.Serializable] class CollectorMesh
{
 public string name;
 public Vector3[] vertices;
 public Vector2[] uv;
 public CollectorSection[] sections;
 public CollectorMaterial[] materials;
}
[System.Serializable] class CollectorSection { public int[] triangles; }
[System.Serializable] class CollectorMaterial { public string name, diffuse, glow; public Color color, emission; }
