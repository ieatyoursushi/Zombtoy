using UnityEngine;
using UnityEngine.UI;

// Track each contact from begin to release. A thumb crossing another button keeps its role.
[DefaultExecutionOrder(-60)]
public sealed class ArenaTouch : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int ZombtoyTouchDevice();
    public static bool Mobile => ZombtoyTouchDevice()!=0;
#else
    public static bool Mobile => Application.isMobilePlatform;
#endif
    public static ArenaTouch Current { get; private set; }
    public Vector2 Motion { get; private set; }
    public bool Shooting => fireId>=0;
    public bool Sprinting => Motion.sqrMagnitude>.98f;
    public Vector2 Aim { get; private set; }
    public bool HasAim { get; private set; }

    WeaponInventory weapons;
    WeaponBar bar;
    SpellBook spells;
    SpellBar magic;
    Pause pause;
    PlayerHealth health;
    RectTransform pad, thumb, fire, reload, menu;
    Canvas overlay;
    int moveId=-1, fireId=-1, aimId=-1;
    Vector2 fireStart;
    Sprite disc;
    Texture2D texture;
    static readonly Color pearl=new Color(1,1,1,.48f);
    static readonly Color ink=new Color(.05f,.09f,.15f,.48f);

    public void Bind(WeaponInventory owner, WeaponBar hud)
    {
        Current=this;
        weapons=owner;
        bar=hud;
        health=GetComponent<PlayerHealth>();
        Input.multiTouchEnabled=true;
    }

    void Start()
    {
        spells=GetComponent<SpellBook>();
        magic=FindFirstObjectByType<SpellBar>();
        pause=FindFirstObjectByType<Pause>();
        overlay=new GameObject("Touch controls",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        overlay.renderMode=RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder=18;
        var scaler=overlay.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1200);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;

        texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
        for(int y=0;y<128;y++)
            for(int x=0;x<128;x++)
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(63.5f-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f)))));
        texture.Apply(false,true);
        disc=Sprite.Create(texture,new Rect(0,0,128,128),Vector2.one*.5f);
        pad=Button("Move",.196f,.282f,284);
        thumb=Circle(pad,"Thumb",117,pearl);
        fire=Button("Fire",.877f,.287f,215);
        reload=Button("Reload",.758f,.214f,128);
        menu=Button("Pause",.949f,.948f,103);
        for(int i=-1;i<=1;i++)
        {
            var cartridge=Rect(fire,"Round",i*36,i==0?5:-5,23,72,new Color(1,.85f,.5f,.93f));
            cartridge.localRotation=Quaternion.Euler(0,0,-18);
            Rect(cartridge,"Base",0,-30,29,8,Color.white);
            Circle(cartridge,"Tip",23,Color.white).anchoredPosition=Vector2.up*34;
        }
        for(int i=-1;i<2;i+=2) Rect(menu,"Pause",i*11,0,12,41,Color.white);
        for(int i=0;i<3;i++) Rect(reload,"Magazine",0,17-i*17,49,9,Color.white);
    }

    RectTransform Rect(Transform parent,string label,float x,float y,float w,float h,Color tint)
    {
        var image=new GameObject(label,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent,false);
        image.raycastTarget=false;
        image.color=tint;
        image.rectTransform.sizeDelta=new Vector2(w,h);
        image.rectTransform.anchoredPosition=new Vector2(x,y);
        return image.rectTransform;
    }
    RectTransform Circle(Transform parent,string label,float size,Color tint)
    {
        var rect=Rect(parent,label,0,0,size,size,tint);
        rect.GetComponent<Image>().sprite=disc;
        return rect;
    }
    RectTransform Button(string label,float x,float y,float size)
    {
        var root=Circle(overlay.transform,label,size,pearl);
        root.anchorMin=root.anchorMax=new Vector2(x,y);
        root.anchoredPosition=Vector2.zero;
        Circle(root,"Inside",size-10,ink);
        return root;
    }
    static bool Hits(RectTransform rect,Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(rect,p);
    void Update()
    {
        bool play=weapons && weapons.enabled && !health.isDead && Time.timeScale>0;
        overlay.enabled=play;
        if (!play) { ResetTouches(); return; }
        for(int i=0;i<Input.touchCount;i++) Handle(Input.GetTouch(i));
        if (Input.touchCount==0) ResetTouches();
        fire.GetComponent<Image>().color=Shooting ? new Color(1,.59f,.12f,.88f) : pearl;
    }
    void Handle(Touch t)
    {
        int id=t.fingerId;
        Vector2 p=t.position;
        if (t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled)
        {
            if (id==moveId) { moveId=-1; Motion=Vector2.zero; thumb.anchoredPosition=Vector2.zero; }
            if (id==fireId) fireId=-1;
            if (id==aimId) aimId=-1;
            return;
        }
        if (t.phase==TouchPhase.Began)
        {
            if (Hits(menu,p)) { pause.pause(); ResetTouches(); return; }
            if (spells && spells.Aiming && !Hits(pad,p))
            {
                if (Hits(reload,p)) spells.CancelAim();
                else if (!Hits(fire,p)) spells.ConfirmTouch(p);
                return;
            }
            if (Hits(reload,p)) { weapons.TryReload(); return; }
            if (Hits(fire,p)) { fireId=id; fireStart=p; }
            else if (Hits(pad,p)) moveId=id;
            else if (bar && bar.Tap(p)) return;
            else if (magic && spells && magic.Tap(p)) return;
            else if (aimId<0) aimId=id;
        }
        if (id==moveId)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pad,p,null,out var local);
            Motion=Vector2.ClampMagnitude(local/106,1);
            if (Motion.sqrMagnitude<.012f) Motion=Vector2.zero;
            thumb.anchoredPosition=Motion*84;
        }
        if (id==aimId) { HasAim=true; Aim=p; }
        if (id==fireId && (p-fireStart).magnitude>Screen.height*.035f)
        {
            HasAim=true;
            Aim=(Vector2)Camera.main.WorldToScreenPoint(transform.position)+(p-fireStart).normalized*Screen.height*.27f;
        }
    }
    void ResetTouches()
    {
        moveId=fireId=aimId=-1;
        Motion=Vector2.zero;
        if (thumb) thumb.anchoredPosition=Vector2.zero;
    }
    void OnApplicationFocus(bool focused) { if (!focused) ResetTouches(); }
    void OnDestroy()
    {
        if (Current==this) Current=null;
        if (overlay) Destroy(overlay.gameObject);
        if (disc) Destroy(disc);
        if (texture) Destroy(texture);
    }
}
