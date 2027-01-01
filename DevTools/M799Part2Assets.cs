using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
var scene=EditorSceneManager.NewPreviewScene();
var path="Assets/Guns/Arena/Magic/";
T Load<T>(string name) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(name);
GameObject Root(string name)
{
 var g=new GameObject(name);
 SceneManager.MoveGameObjectToScene(g,scene);
 return g;
}
GameObject Part(Transform parent,string name,string mat,PrimitiveType type,Vector3 p,Vector3 scale)
{
 var g=GameObject.CreatePrimitive(type);
 g.name=name;
 Object.DestroyImmediate(g.GetComponent<Collider>());
 SceneManager.MoveGameObjectToScene(g,scene);
 g.transform.SetParent(parent,false);
 g.transform.localPosition=p;
 g.transform.localScale=scale;
 g.GetComponent<Renderer>().sharedMaterial=Load<Material>("Assets/Jack/"+mat+".mat");
 return g;
}
void Icon(GameObject g,string name,Vector3 at,float size)
{
 var cam=Root("Icon").AddComponent<Camera>();
 cam.scene=scene;
 cam.transform.position=at;
 cam.transform.LookAt(Vector3.up*.38f);
 cam.orthographic=true;cam.orthographicSize=size;
 cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
 var rt=RenderTexture.GetTemporary(384,384,24,RenderTextureFormat.ARGB32);
 var previous=RenderTexture.active;
 cam.targetTexture=rt;
 cam.Render();
 RenderTexture.active=rt;
 var tex=new Texture2D(384,384,TextureFormat.RGBA32,false);
 tex.ReadPixels(new Rect(0,0,384,384),0,0);tex.Apply();
 System.IO.File.WriteAllBytes(name,tex.EncodeToPNG());
 RenderTexture.active=previous;
 cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 Object.DestroyImmediate(tex);
 Object.DestroyImmediate(cam.gameObject);
 AssetDatabase.ImportAsset(name);
 var importer=(TextureImporter)AssetImporter.GetAtPath(name);
 importer.textureType=TextureImporterType.Sprite;
 importer.spriteImportMode=SpriteImportMode.Single;
 importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.SaveAndReimport();
}
try
{
 var root=Root("Toy Sentry");
 Part(root.transform,"Foot","Ink",PrimitiveType.Cylinder,new Vector3(0,.12f,0),new Vector3(.91f,.13f,.91f));
 Part(root.transform,"Foot band","Teal",PrimitiveType.Cylinder,new Vector3(0,.21f,0),new Vector3(.85f,.055f,.85f));
 Part(root.transform,"Bearing","Metal",PrimitiveType.Cylinder,new Vector3(0,.37f,0),new Vector3(.36f,.13f,.36f));
 var pivot=Root("Swivel");
 pivot.transform.SetParent(root.transform,false);pivot.transform.localPosition=Vector3.up*.68f;
 Part(pivot.transform,"Toy shell","Teal",PrimitiveType.Sphere,Vector3.zero,new Vector3(.76f,.56f,.68f));
 Part(pivot.transform,"Face","Ink",PrimitiveType.Cube,new Vector3(0,.045f,.27f),new Vector3(.44f,.25f,.15f));
 for(int i=-1;i<=1;i+=2)
 {
  Part(pivot.transform,"Pilot light","Neon",PrimitiveType.Sphere,new Vector3(.14f*i,.102f,.364f),Vector3.one*.116f);
  var tube=Part(pivot.transform,"Barrel","Night",PrimitiveType.Cylinder,new Vector3(.14f*i,-.1f,.45f),new Vector3(.15f,.22f,.15f));
  tube.transform.localEulerAngles=new Vector3(90,0,0);
  var muzzle=Part(pivot.transform,"Muzzle","Gold",PrimitiveType.Cylinder,new Vector3(.14f*i,-.1f,.65f),new Vector3(.18f,.045f,.18f));
  muzzle.transform.localEulerAngles=new Vector3(90,0,0);
 }
 var prefab=PrefabUtility.SaveAsPrefabAsset(root,path+"Toy Sentry.prefab");
 Icon(root,path+"Turret.png",new Vector3(1.45f,1.35f,2),.73f);
 var sentry=Load<SpellDefinition>(path+"Turret.asset");
 if(!sentry){sentry=ScriptableObject.CreateInstance<SpellDefinition>();AssetDatabase.CreateAsset(sentry,path+"Turret.asset");}
 sentry.id="turret";sentry.displayName="Turret";sentry.effect=SpellEffect.Turret;
 sentry.description="Place a 500 HP sentry within 4 m. It fires for 14 s and can distract nearby enemies, including ranged attackers.";
 sentry.prefab=prefab;sentry.icon=Load<Sprite>(path+"Turret.png");sentry.arcMaterial=Load<Material>("Assets/Jack/Landing.mat");
 sentry.cost=420;sentry.cooldown=20;sentry.range=4;sentry.damage=15;sentry.duration=14;
 sentry.turretHealth=500;sentry.tauntChance=.35f;sentry.turretReach=8;sentry.shotInterval=.45f;
 sentry.castSound=Load<AudioClip>(path+"Sentry deploy.mp3");
 sentry.shotSound=Load<AudioClip>("Assets/Audio/Effects/Player GunShot.wav");
 sentry.detonation=Load<AudioClip>(path+"Pop.mp3");
 EditorUtility.SetDirty(sentry);
 var c=EquipmentCatalog.Current;
 if(!c.spells.Contains(sentry)) c.spells=c.spells.Append(sentry).ToArray();
 EditorUtility.SetDirty(c);
 var grenade=c.FindSpell("grenade");grenade.description="Ready a grenade, then click the floor within 12 m. It bounces before dealing 120 blast damage within 3.6 m. Cover blocks splash.";
 EditorUtility.SetDirty(grenade);

 var d=Load<GameObject>("Assets/ZomDuckk.prefab").GetComponentInChildren<SkinnedMeshRenderer>(true);
 var shell=Root("Fused Zomduck");
 var model=Root("Zomduck").transform;model.SetParent(shell.transform,false);
 model.gameObject.AddComponent<MeshFilter>().sharedMesh=d.sharedMesh;
 model.gameObject.AddComponent<MeshRenderer>().sharedMaterials=d.sharedMaterials;
 model.localScale=Vector3.one*.66f;
 model.localPosition=-d.sharedMesh.bounds.center*.66f;
 var lamp=Part(shell.transform,"Fuse","Cherry",PrimitiveType.Sphere,new Vector3(0,.47f,0),Vector3.one*.13f);
 var light=lamp.AddComponent<Light>();light.color=Color.yellow;light.range=2;light.intensity=1.4f;
 var duck=PrefabUtility.SaveAsPrefabAsset(shell,path+"Fused Zomduck.prefab");

 var missile=Root("Small Titan Rocket");
 var r=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Imported/Rocket Pack/Prefabs/Blue/Rocket5.prefab"),scene);
 r.transform.SetParent(missile.transform,false);
 foreach(var collider in r.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
 var mesh=r.GetComponentInChildren<MeshFilter>().sharedMesh;
 float length=Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
 r.transform.localScale=Vector3.one*(.52f/length);
 r.transform.localEulerAngles=mesh.bounds.size.y>mesh.bounds.size.z ? new Vector3(90,0,0) : Vector3.zero;
 r.transform.localPosition=-(r.transform.localRotation*mesh.bounds.center)*r.transform.localScale.x;
 var small=PrefabUtility.SaveAsPrefabAsset(missile,path+"Small Titan Rocket.prefab");

 var titanPath="Assets/Titan Zombunny.prefab";
 var titan=PrefabUtility.LoadPrefabContents(titanPath);
 try
 {
  var boss=titan.GetComponent<EnemyTargetShooting>();
  boss.rocket=Load<GameObject>("Assets/EnemyRocket Variant.prefab");
  boss.smallRocket=small;boss.duck=duck;boss.detonation=grenade.explosion;
  boss.launch=Load<AudioClip>("Assets/Audio/rocket launch.mp3");
  boss.blast=Load<AudioClip>("Assets/Audio/blast sound.mp3");
  boss.beamCue=c.FindSpell("chain").castSound;
  boss.shieldCue=c.FindSpell("shield").castSound;
  boss.shieldShader=Load<Shader>("Assets/Materials/TitanShield.shader");
  Transform Mount(string name,Vector3 pos)
  {
   var t=titan.transform.Find(name);
   if(!t){t=new GameObject(name).transform;t.SetParent(titan.transform,false);}
   t.localPosition=pos;return t;
  }
  boss.forehead=Mount("Forehead beam",new Vector3(0,1.27f,.43f));
  boss.leftEye=Mount("Left eye",new Vector3(-.24f,1.16f,.43f));boss.rightEye=Mount("Right eye",new Vector3(.24f,1.16f,.43f));
  boss.leftEar=Mount("Left ear",new Vector3(-.30f,1.62f,.13f));boss.rightEar=Mount("Right ear",new Vector3(.30f,1.62f,.13f));
  PrefabUtility.SaveAsPrefabAsset(titan,titanPath);
 }
 finally{PrefabUtility.UnloadPrefabContents(titan);}
 AssetDatabase.SaveAssets();
 return "Saved sentry, duck, rocket and Titan mounts";
}
finally{EditorSceneManager.ClosePreviewScene(scene);}
