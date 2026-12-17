using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using V=UnityEngine.Vector2;

// A retained Canvas pool. HUD and modal layers own independent pools.
public sealed class Paper {
    public static readonly Color ink=C(0x34352b),teal=C(0x135149),leaf=C(0x228868),light=C(0xfff8df),gold=C(0xffd46a),white=Color.white,shade=C(0x263830,.87f);
    public static Color C(int rgb,float alpha=1)=>new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,alpha);
    readonly GardenArt art;
    readonly Font font;
    readonly RectTransform root;
    readonly List<Image> images=new List<Image>();
    readonly List<Text> labels=new List<Text>();
    readonly Transform pictures,words;
    int ni,nt,oldI,oldT;
    public V pointer;
    readonly V[] taps=new V[10];
    readonly int[] actions=new int[10];
    Rect safe;
    public int TapCount {get;private set;}
    public int ActionAt(int index)=>actions[index];
    public void Tap(V position){
        if(TapCount>=taps.Length||position.x<0||position.x>=W||position.y<0||position.y>=H)return;
        taps[TapCount]=position;actions[TapCount++]=0;
    }
    public float W,H,scale;
    public Paper(GardenArt a,int order){
        art=a;font=Resources.Load<Font>("Jua");
        var canvas=new GameObject("Paper "+order,typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
        root=new GameObject("Safe",typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(canvas.transform,false);
        root.anchorMin=root.anchorMax=root.pivot=new V(0,1);
        pictures=Group("Paint");words=Group("Lettering");
    }
    RectTransform Group(string name){
        var tr=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();tr.SetParent(root,false);
        tr.anchorMin=tr.anchorMax=tr.pivot=new V(0,1);return tr;
    }
    public V Convert(V pixel)=>new V((pixel.x-safe.xMin)/scale,(safe.yMax-pixel.y)/scale);
    public void Begin()=>Begin(Screen.safeArea);
    public void Begin(Rect area){
        safe=area.width>0&&area.height>0?area:new Rect(0,0,Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height));
        scale=Mathf.Min(safe.width/1440f,safe.height/810f);
        W=safe.width/scale;H=safe.height/scale;
        root.localScale=Vector3.one*scale;root.anchoredPosition=new V(safe.xMin,safe.yMax-Screen.height);
        root.sizeDelta=new V(W,H);ni=nt=TapCount=0;pointer=new V(-1000,-1000);
    }
    public void End(){
        for(int i=ni;i<oldI;i++)images[i].enabled=false;
        for(int i=nt;i<oldT;i++)labels[i].enabled=false;
        oldI=ni;oldT=nt;
    }
    static T Create<T>(Transform parent) where T:Graphic{
        T t=new GameObject(typeof(T).Name,typeof(RectTransform)).AddComponent<T>();
        t.raycastTarget=false;var r=t.rectTransform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new V(0,1);
        return t;
    }
    static void Set(RectTransform r,float x,float y,float w,float h){
        V p=new V(x,-y),size=new V(w,h);
        if(r.anchoredPosition!=p)r.anchoredPosition=p;
        if(r.sizeDelta!=size)r.sizeDelta=size;
    }
    public void Pic(Sprite sprite,float x,float y,float w,float h,Color color){
        if(ni==images.Count)images.Add(Create<Image>(pictures));
        var im=images[ni++];im.enabled=true;
        im.sprite=sprite;im.color=color;
        im.type=sprite!=null&&sprite.border.x>0?Image.Type.Sliced:Image.Type.Simple;
        Set(im.rectTransform,x,y,w,h);
    }
    public void Icon(Sprite sprite,float x,float y,float size){
        float a=sprite.rect.width/sprite.rect.height;
        Pic(sprite,x,y,size*Mathf.Min(a,1),size*Mathf.Min(1/a,1),white);
    }
    public void Panel(float x,float y,float w,float h,Color c)=>Pic(art.box,x,y,w,h,c);
    public void Pill(float x,float y,float w,float h,Color c)=>Pic(art.round,x,y,w,h,c);
    public void Circle(float x,float y,float size,Color c)=>Pic(art.dot,x,y,size,size,c);
    public void T(string s,float x,float y,int size,Color c,float width=500,TextAnchor align=TextAnchor.MiddleCenter){
        if(nt==labels.Count){
            var tx=Create<Text>(words);tx.font=font;tx.horizontalOverflow=HorizontalWrapMode.Overflow;
            tx.verticalOverflow=VerticalWrapMode.Overflow;tx.supportRichText=false;labels.Add(tx);
        }
        var l=labels[nt++];l.enabled=true;l.text=s;l.fontSize=size;l.color=c;l.alignment=align;
        Set(l.rectTransform,x,y,width,size*1.4f);
    }
    public void Bold(string s,float x,float y,int size,Color c,Color outline,int d=2){
        T(s,x-d,y,size,outline);T(s,x+d,y,size,outline);T(s,x,y-d,size,outline);T(s,x,y+d+1,size,outline);T(s,x,y,size,c);
    }
    public bool Touch(int code,float x,float y,float w,float h){
        Rect r=new Rect(x-w*.5f,y-h*.5f,w,h);
        for(int i=0;i<TapCount;i++)if(r.Contains(taps[i]))actions[i]=code;
        return r.Contains(pointer);
    }
    public void Button(int code,string name,float x,float y,float w,float h=52,bool primary=false,int size=23){
        bool hot=Touch(code,x,y,w,h);
        Pill(x,y+4,w,h,primary?C(0x104d43):C(0xcdb385));
        Pill(x,y,w,h,primary?(hot?C(0x2e9f73):leaf):(hot?C(0xffedb6):light));
        T(name,x,y+1,size,primary?white:ink);
    }
    public void Bar(float x,float y,float w,float h,float fraction,Color color){
        Pill(x,y,w,h,C(0x282d2b,.93f));
        float length=(w-6)*Mathf.Clamp01(fraction);
        if(length>.1f)Pill(x-(w-6-length)*.5f,y,length,h-6,color);
    }
}
