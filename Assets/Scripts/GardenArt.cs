using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using U=UnityEngine.Object;

public class GardenArt {
    public Sprite[] actor=new Sprite[16],forms=new Sprite[16],wardens=new Sprite[16],prop=new Sprite[48],land=new Sprite[9],animal=new Sprite[16];
    public Sprite title,dot,disc,ring,cone,donut,shadow,round,box;
    readonly List<SpriteRenderer> pool=new List<SpriteRenderer>();
    readonly Tilemap map;
    readonly Tile tile;
    readonly Material ink;
    readonly Camera cam;
    readonly Transform hero;
    readonly SpriteRenderer body;
    readonly Sprite[,] breeze=new Sprite[15,9];
    V buddy;
    // Nine reusable poses bend the leaf tips, without moving the root or eyes.
    static Sprite Bend(Sprite original,float offset){
        var s=Sprite.Create(original.texture,original.rect,original.pivot/original.rect.size,100,0,SpriteMeshType.FullRect);
        float h=s.rect.height,w=s.rect.width;
        V[] v=new V[10];ushort[] tris=new ushort[24];
        for(int j=0;j<5;j++){
            float y=h*(j==0?.01f:j==1?.60f:j==2?.72f:j==3?.86f:.99f);
            v[2*j]=new V(1,y);
            v[2*j+1]=new V(w-1,y);
            if(j==4)continue;
            int[] ids={0,2,1,1,2,3};
            for(int k=0;k<6;k++)tris[j*6+k]=(ushort)(j*2+ids[k]);
        }
        s.OverrideGeometry(v,tris);
        var source=s.GetVertexAttribute<Vector3>(VertexAttribute.Position);
        var points=new Unity.Collections.NativeArray<Vector3>(source.Length,Unity.Collections.Allocator.Temp);
        for(int i=0;i<points.Length;i++){
            var point=source[i];
            float fraction=(point.y*100+s.pivot.y)/h;
            point.x+=.01f*offset*Pow(Max(0,fraction-.62f)/.38f,2);
            points[i]=point;
        }
        s.SetVertexAttribute(VertexAttribute.Position,points);
        points.Dispose();
        return s;
    }
    int used,old;
    public static Sprite Slice(Texture2D t,float x,float y,float w,float h,float px=.5f,float py=.5f){
        var rect=new Rect(Round(x),t.height-Round(y+h),Round(w),Round(h));
        return Sprite.Create(t,rect,new V(px,py),100,0,SpriteMeshType.FullRect);
    }
    static Sprite Shape(int size,System.Func<float,float,float> calc,float border=0){
        var t=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        Color32[] data=new Color32[size*size];
        for(int j=0;j<size;j++)for(int i=0;i<size;i++){
            float x=(2*i+1f)/size-1,y=(2*j+1f)/size-1;
            data[i+j*size]=new Color(1,1,1,Clamp01(calc(x,y)));
        }
        t.SetPixels32(data);t.Apply(false,true);
        return Sprite.Create(t,new Rect(0,0,size,size),new V(.5f,.5f),100,0,SpriteMeshType.FullRect,Vector4.one*border);
    }
    static float Radius(float x,float y)=>Sqrt(x*x+y*y);
    static float Zone(float x,float y,int mode){
        float d=Radius(x,y);
        if(d>1||mode==1&&x<d*.5f||mode==2&&d<1.65f/5.6f)return 0;
        return d>.977f||mode==1&&x<d*.5f+.02f||mode==2&&d<.313f?1:.39f;
    }
    public GardenArt(Camera camera){
        cam=camera;
        ink=Resources.Load<Material>("Ink");
        var a=Resources.Load<Texture2D>("Art/actors");var p=Resources.Load<Texture2D>("Art/props");
        var t=Resources.Load<Texture2D>("Art/title");
        title=Slice(t,0,0,t.width,t.height);
        string[] files={"village","forest","fall","cave","snow","brook","orchard","lagoon","aurora"};
        for(int i=0;i<files.Length;i++){
            var bg=Resources.Load<Texture2D>("Art/"+files[i]);
            land[i]=Slice(bg,0,0,bg.width,bg.height);
        }
        // Trim to the feet, separate from the trail or impact shapes.
        actor[0]=Slice(a,68,40,206,250,.50f,.038f);
        actor[1]=Slice(a,346,55,245,232,.60f,.053f);
        actor[2]=Slice(a,655,54,228,232,.57f,.054f);
        actor[3]=Slice(a,960,55,289,234,.37f,.06f);
        actor[4]=Slice(a,48,360,235,239,.49f,.135f);
        actor[5]=Slice(a,348,344,258,257,.51f,.165f);
        actor[6]=Slice(a,651,388,251,198,.45f,.08f);
        actor[7]=Slice(a,925,357,324,225,.51f,.048f);
        actor[8]=Slice(a,51,714,227,178,.5f,.092f);
        actor[9]=Slice(a,346,676,237,214,.55f,.05f);
        actor[10]=Slice(a,653,677,241,212,.50f,.052f);
        actor[11]=Slice(a,976,656,253,237,.43f,.048f);
        actor[12]=Slice(a,8,944,301,287,.5f,.04f);
        actor[13]=Slice(a,324,963,297,268,.5f,.042f);
        actor[14]=Slice(a,626,980,304,217,.5f,.05f);
        actor[15]=Slice(a,937,947,311,282,.5f,.04f);
        for(int i=0;i<3;i++)for(int j=0;j<9;j++)breeze[i,j]=Bend(actor[i],(j-4)*5);
        for(int i=0;i<16;i++)prop[i]=Slice(p,(i%4)*p.width/4+2,(i/4)*p.height/4+2,p.width/4-4,p.height/4-4);
        var sc=Resources.Load<Texture2D>("Art/scenery");
        for(int i=0;i<16;i++)prop[16+i]=Slice(sc,i%4*sc.width/4+3,i/4*sc.height/4+3,sc.width/4-6,sc.height/4-6);
        var creatures=Resources.Load<Texture2D>("Art/friends");
        int[,] cuts={{60,118,248,194},{331,70,254,246},{616,88,264,223},{899,95,301,222},
            {70,374,222,236},{306,353,284,260},{604,388,283,222},{895,342,319,266},
            {33,666,301,216},{336,642,253,234},{600,680,280,203},{895,616,324,273},
            {54,924,255,260},{312,932,278,259},{595,926,283,258},{894,897,327,302}};
        for(int i=0;i<16;i++)animal[i]=Slice(creatures,cuts[i,0],cuts[i,1],cuts[i,2],cuts[i,3],.5f,.037f);
        var costume=Resources.Load<Texture2D>("Art/forms");
        var keepers=Resources.Load<Texture2D>("Art/wardens");
        var goods=Resources.Load<Texture2D>("Art/traders");
        int[,] poses={{67,15,209,275},{358,21,233,267},{682,21,201,269},{980,33,233,255},
            {67,325,209,277},{358,333,235,269},{680,335,203,271},{976,347,243,255},
            {61,631,217,287},{354,643,247,273},{676,645,205,277},{980,649,251,267},
            {51,954,237,273},{350,956,245,273},{672,958,213,275},{956,968,261,259}};
        int[,] keep={{25,11,277,291},{334,9,267,289},{642,13,281,285},{966,9,271,297},
            {9,317,287,299},{322,333,291,279},{636,315,307,299},{954,323,303,287},
            {9,639,291,273},{310,641,319,269},{648,633,283,285},{960,629,289,283},
            {9,934,289,295},{316,954,299,269},{626,932,307,295},{942,928,305,297}};
        for(int i=0;i<16;i++){
            forms[i]=Slice(costume,poses[i,0],poses[i,1],poses[i,2],poses[i,3],i%4==1?.59f:i%4==3?.56f:.5f,.015f);
            if(i%4<3)for(int j=0;j<9;j++)breeze[3+i/4*3+i%4,j]=Bend(forms[i],(j-4)*3);
            wardens[i]=Slice(keepers,keep[i,0],keep[i,1],keep[i,2],keep[i,3],.5f,.02f);
            prop[32+i]=Slice(goods,313*i%1252+2,313*(i/4)+2,309,309);
        }
        dot=Shape(64,(x,y)=>Clamp01((1-Radius(x,y))*48));
        shadow=Shape(96,(x,y)=>Pow(Max(0,1-x*x-y*y),.68f));
        disc=Shape(256,(x,y)=>Zone(x,y,0));
        cone=Shape(384,(x,y)=>Zone(x,y,1));
        donut=Shape(480,(x,y)=>Zone(x,y,2));
        ring=Shape(192,(x,y)=>Clamp01((.039f-Abs(.95f-Radius(x,y)))*80));
        round=Shape(64,(x,y)=>(.94f-Radius(Max(Abs(x)-.06f,0),Max(Abs(y)-.06f,0)))*42,31);
        box=Shape(48,(x,y)=>(.59f-Radius(Max(Abs(x)-.41f,0),Max(Abs(y)-.41f,0)))*28,15);
        var grid=new GameObject("Meadows",typeof(Grid));
        map=new GameObject("Ground",typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
        map.transform.SetParent(grid.transform);map.tileAnchor=Vector3.zero;
        var renderer=map.GetComponent<TilemapRenderer>();renderer.sharedMaterial=ink;renderer.sortingOrder=-3000;
        tile=ScriptableObject.CreateInstance<Tile>();tile.flags=TileFlags.None;
        hero=new GameObject("Radish • feet").transform;
        body=U.Instantiate(Resources.Load<GameObject>("Sprout"),hero).GetComponent<SpriteRenderer>();
    }
    public Sprite Portrait(int form)=>form==0?actor[0]:forms[(form-1)*4];
    public void Landscape(int z){
        tile.sprite=land[z];map.ClearAllTiles();map.SetTile(Vector3Int.zero,tile);
        V size=tile.sprite.bounds.size;map.transform.localScale=new Vector3(36/size.x,24/size.y,1);
        map.RefreshAllTiles();
    }
    void Draw(Sprite pic,V pos,float width,float height,int order,Color tint,float angle=0){
        if(used==pool.Count){
            var item=new GameObject("Brush").AddComponent<SpriteRenderer>();item.sharedMaterial=ink;pool.Add(item);
        }
        var sr=pool[used++];sr.enabled=true;sr.sprite=pic;sr.sortingOrder=order;sr.color=tint;
        var tr=sr.transform;tr.SetPositionAndRotation(pos,Quaternion.Euler(0,0,angle));
        tr.localScale=new Vector3(width/pic.bounds.size.x,height/pic.bounds.size.y,1);
    }
    static int Layer(V p)=>RoundToInt(-p.y*80);
    static float Angle(V d)=>Atan2(d.y,d.x)*Rad2Deg;
    static readonly Color shade=new Color(.105f,.17f,.08f,.53f);
    void Shade(V p,float w)=>Draw(shadow,p,w,w*.36f,-1800,shade);
    void Item(int i,V p,float size,float alpha=1){
        Shade(p,size*.88f);
        Draw(prop[i],p+V.up*size*.42f,size,size,Layer(p),new Color(1,1,1,alpha));
    }
    public void Paint(Field g,bool shake,bool snap){
        used=0;float t=g.elapsed;
        cam.orthographicSize=Min(6.35f,17.95f/cam.aspect);
        V range=new V(18-cam.orthographicSize*cam.aspect,12-cam.orthographicSize);
        V focus=g.pos+V.up*.66f;
        V at=snap?focus:V.Lerp(cam.transform.position,focus,1-Exp(-Time.unscaledDeltaTime*12));
        if(shake&&g.shake>0)at+=new V(Sin(t*159),Cos(t*92))*g.shake*.58f;
        cam.transform.position=new Vector3(Clamp(at.x,-range.x,range.x),Clamp(at.y,-range.y,range.y),-10);
        foreach(var w in g.walls)Item(g.z<2?w.tree?0:1:16+(g.z-2)*2+(w.tree?0:1),w.pos,w.tree?3.4f:2.05f,
            Abs(g.pos.x-w.pos.x)<1.45f&&g.pos.y>w.pos.y&&g.pos.y<w.pos.y+3?.36f:1);
        if(g.InTrail)TrailArt(g,t);
        else if(!g.stress){
            Item(37,g.Trader.pos+new V(.8f,.53f),1.65f);Item(32+g.z,g.Trader.pos,1.96f);
            if(g.z==0){Item(23,new V(0,2.8f),4.1f);Item(22,new V(-6,1),3);}
            for(int i=0;i<26;i++){
                var pt=new V(Repeat(i*13.2f,30)-15,Repeat(i*7.6f,16.4f)-8.2f);
                int spr=g.z==4?21:g.z==3?18:g.z==2?27:24+i%3;
                float r=.35f+(i%5)*.13f;
                Draw(prop[spr],pt,r,r,-1850,Color.white);
            }
            if(g.z>0&&g.s.chest[g.z]==0)Item(2,g.chest,1.42f);
            for(int i=0;i<4;i++)if((g.s.harvest[g.z]&(1<<i))==0)Item(4,g.plants[i],1.06f+.06f*Sin(t*3+i));
            if(g.z<4)Item(3,g.gate,1.64f);
            if(g.z>0)Draw(prop[3],g.west+V.up*.65f,-1.55f,1.55f,Layer(g.west),Color.white);
            Shade(g.fox,1.55f);
            Draw(actor[11],g.fox,1.75f,1.64f+Sin(t*3)*.046f,Layer(g.fox),Color.white);
        }
        if(g.Rescue||g.Bloom||g.shield){
            V goal=g.Flower;
            if(!g.Rescue){
                Draw(disc,goal,4.2f,4.2f,-1620,new Color(.05f,.89f,.77f,.85f));
                for(int i=0;i<10;i++){
                    float r=i*PI*.2f;
                    Draw(prop[24],goal+new V(Cos(r),Sin(r))*1.9f,.72f,.72f,-1619,Color.white);
                }
            }
            V pet=g.escort?g.pos+V.left:goal;
            Draw(prop[31],pet+new V(.27f*Sin(t*3),1.13f+.2f*Sin(t*5)),1.1f+.31f*Sin(t*14),1.22f,1043,Color.white);
        }
        foreach(var m in g.mobs){
            if(!m.Alive)continue;
            float pulse=Sin(t*5+m.phase);
            float size=m.Boss?3.45f:m.Elite?2.15f:1.32f;
            int index=m.Boss?11+g.z:8+Min(2,m.kind);
            Sprite pet=m.warden>=0?wardens[m.warden]:m.Boss?actor[index]:animal[(g.z-1)*4+m.kind];
            float h=size*pet.rect.height/pet.rect.width;
            Shade(m.pos,size);
            if(m.root){Item(41,m.pos,2.24f);h=0;}
            if(m.stun>0)Item(45,m.pos+V.up*size,.7f);
            if(m==g.marked)Draw(ring,m.pos,4.5f,2,-1600,new Color(1,.79f,.12f));
            if(m.wind>0){
                float x=m.wind/m.total;
                Color risk=new Color(1,.13f,.16f,1-.42f*x);
                if(m.pattern==1||m.pattern==4){
                    V end=m.pattern==1?m.mark:m.pos+m.face*5;
                    float width=m.pattern==4?.12f:m.Elite?1.88f:1.36f;
                    Draw(TextureLine,(end+m.pos)*.5f,(end-m.pos).magnitude,width,-1599,new Color(1,.17f,.1f,.46f),Angle(end-m.pos));
                    Draw(disc,end,width,width,-1598,risk);
                    if(m.pattern==1)Draw(disc,m.pos,width,width,-1598,risk);
                }else{
                    Draw(m.pattern==2?cone:m.pattern==3?donut:disc,m.mark,m.Reach*2,m.Reach*2,-1598,risk,Angle(m.face));
                    if(m.pattern==3)Draw(ring,m.mark,3.4f,3.4f,-1597,new Color(.48f,1,.72f));
                }
                h*=.8f+.2f*x;
            }
            if(m.Elite)Draw(ring,m.pos,2,.75f,-1601,new Color(1,.77f,.13f));
            if(m.Boss&&g.shield)Draw(disc,m.pos+V.up*1.46f,4,4,979,new Color(.28f,.73f,1,.9f));
            Color col=m.flash>0?new Color(1,.53f,.57f):Color.white;
            if(!m.root)Draw(pet,m.pos+V.up*(m.kind==1||index==14?.13f*(1+pulse):0),
                ((g.pos.x<m.pos.x)^m.Elite?-1:1)*size*(1-.035f*pulse),h*(1+.045f*pulse),Layer(m.pos),col,m.flash>0?8:0);
            if(m.warden>=0||!m.Boss&&(m.hp<m.max||m.wind>0||m.Elite)){
                V p=m.pos+V.up*(size*.98f+.13f);
                Draw(TextureLine,p,1.14f,.129f,999,new Color(.19f,.14f,.16f));
                float bar=m.hp/m.max;
                Draw(TextureLine,p+V.left*(1-bar)*.53f,bar*1.06f,.07f,1000,new Color(1,.42f,.32f));
            }
        }
        Shade(g.pos,1.38f);
        int pose=g.dead?6:g.hurt>0?4:g.dash>0?1:g.cast>0?7:g.swing>0?3:g.joy>0?5:g.motion.sqrMagnitude>.01f?g.motion.y>.6f?2:1:0;
        float bounce=pose==1||pose==2?Abs(Sin(t*11)):0;
        float lean=pose==1||pose==2?Sin(t*11)*6:Sin(t*3)*1.4f;
        float scale=pose==0?.0073f:pose==6?.0072f:.0081f;
        hero.position=g.pos+V.up*(g.dash>0?.27f:bounce*.145f+(pose==5?.26f:0));
        hero.rotation=Quaternion.Euler(0,0,g.dash>0?-20*Sign(g.face.x):lean);
        float landSquash=Clamp01(1+g.dash*8)*(g.dash<=0&&g.elapsed>.3f?.15f:0);
        hero.localScale=new Vector3(scale*100*(1+landSquash),scale*100*(1-landSquash+.04f*bounce),1);
        body.sprite=pose<3?breeze[pose,4+RoundToInt(Sin(t*(pose==0?3:11)-1.3f)*(pose==0?2:4))]:actor[pose];
        int form=g.s.FormIndex;
        if(form>0){
            int column=pose==1?1:pose==2?2:pose==3||pose==7||pose==4?3:0;
            body.sprite=column==3?forms[(form-1)*4+column]:breeze[form*3+column,4+RoundToInt(Sin(t*(column==0?3:11)-1.3f)*(column==0?2:4))];
            float zoom=(1.83f+form*.095f)/body.sprite.bounds.size.y;
            hero.localScale=new Vector3(zoom*(1+landSquash),zoom*(1-landSquash+.04f*bounce+(pose==0?.018f*Sin(t*4):0))*(g.dead?.45f:1),1);
            if(g.hurt>0)hero.Rotate(0,0,12);
            if(!g.dead){
                var color=GrowthBook.Data.spells[g.s.Form.special].color;
                for(int j=0;j<=form;j++){
                    float a=t*2+j*PI*2/(form+1);
                    float r=.25f+.07f*Sin(a*4);
                    Draw(prop[form==1?24:form==2?44:form==3?42:46],g.pos+new V(Cos(a)*1.13f,.36f+Sin(a)*.33f),r,r,Layer(g.pos)+2,color,a*50);
                }
            }
        }
        body.sortingOrder=Layer(g.pos)+1;body.flipX=g.face.x<0;
        if(g.s.companion>0){
            if(snap)buddy=g.pos+V.left*1.75f;
            float dist=V.Distance(buddy,g.pos);
            if(dist>1.72f)buddy=V.MoveTowards(buddy,g.pos,Time.unscaledDeltaTime*(g.book.speed+.89f*dist));
            else if(dist<1.46f)buddy=Field.Limit(V.MoveTowards(buddy,g.pos+V.left*1.67f,Time.unscaledDeltaTime*3));
            var friend=animal[g.s.companion-1];
            Shade(buddy,.77f);
            Draw(friend,buddy+V.up*.14f*Abs(Sin(t*9)),(buddy.x>g.pos.x?-1:1)*.86f,.86f*friend.rect.height/ friend.rect.width,Layer(buddy),Color.white);
        }
        body.color=g.hurt>0&&form>0?new Color(1,.65f,.62f):new Color(1,1,1,g.safe>.01f&&g.hurt<=0&&g.elapsed>1.2f?.83f+.15f*Sin(t*28):1);
        if(g.swing>0&&!g.dead){
            float ang=Angle(g.face)+g.swing*380-60;
            Draw(prop[8],g.pos+V.up*.52f+g.face*1.4f,-1.65f,1.88f,1036,new Color(1,1,1,Min(1,g.swing*7)),ang);
        }
        foreach(var b in g.seeds){
            if(b.friendly)Draw(prop[b.art],b.pos+V.up*.45f,1.6f,1.6f,1040,b.tint,Angle(b.dir));
            else{
                V p=b.pos+V.up*.26f;
                Draw(dot,p,.48f,.48f,1040,new Color(.66f,.15f,.29f));
                Draw(dot,p,.38f,.38f,1041,new Color(1,.42f,.45f));
                Draw(dot,p+V.up*.04f,.19f,.19f,1042,new Color(1,.96f,.67f));
            }
        }
        foreach(var b in g.fx)if(b.art>=0){
            float k=b.life/b.span;Color color=b.tint;color.a*=Min(1,2*k);
            float sz=b.size>0?b.size*(1-.24f*k):b.art==9?7.9f-2*k:b.art==6?.75f:b.art==8?2:.75f;
            Draw(prop[b.art],b.pos+b.dir*(1-k)*1.9f+V.up*(b.art==6?1.7f-k:.48f),sz,sz,1030,color,b.art==6?0:k*300);
        }
        for(int i=0;i<32;i++){
            float x=Repeat(i*17.3f+t*.45f,34)-17;
            float y=Repeat(i*7.2f+t*.34f,22)-11;
            float r=.065f+.032f*Sin(t*2+i);
            Draw(dot,new V(x,y),r,r,1100,new Color(1,1,.85f,.72f));
        }
        for(int i=used;i<old;i++)pool[i].enabled=false;
        old=used;
    }
    void TrailArt(Field g,float t){
        if(g.shield)return;
        V p=g.guide;
        if(g.Event!=TaskKind.Pack&&g.Event!=TaskKind.Twins&&g.Event!=TaskKind.Sentinel)
            Draw(disc,p,4.4f,4.4f,-1630,new Color(.04f,.86f,.95f,.8f));
        switch(g.Event){
            case TaskKind.Beacon:Item(40,p,1.5f);break;
            case TaskKind.Courier:Item(g.load==0?38:43,p,1.7f);if(g.load==1)Item(38,g.pos+V.up*2.22f,.7f);break;
            case TaskKind.Caravan:Item(43,g.Way(g.score),1.5f);Shade(p,1.6f);Draw(wardens[2],p,1.6f,1.6f,Layer(p),Color.white);break;
            case TaskKind.Echo:for(int i=0;i<3;i++)Item(42,g.Way(g.score+i),1.67f);break;
            case TaskKind.Chase:Item(31,p,1.6f+.3f*Sin(t*14));break;
            case TaskKind.Squall:Draw(ring,p,4.4f*(1-g.meter),4.4f*(1-g.meter),-1629,Color.white);Item(45,p,1.24f);break;
            case TaskKind.Sanctuary:Item(47,p,1.78f);break;
            case TaskKind.Harvest:
                for(int i=0;i<3;i++)if((g.taken&(1<<i))==0)Item(39,g.drops[i],1.5f);
                Item(47,V.zero,2);break;
        }
    }
    Sprite line;
    Sprite TextureLine=>line??(line=Shape(4,(x,y)=>1));
}
