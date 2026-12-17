using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;
using V=UnityEngine.Vector2;

public partial class GardenGame:MonoBehaviour {
    enum Page{Title,Play,Pause,Map,Bag,Talk,Shop,Dead,Confirm,End,Settings,Friends,Skills,Rebirth,Catalog,Merchant,Routes}
    Page page,back;
    GardenArt art;
    Paper ui,pop;
    Field g;
    Journey s;
    Almanac book;
    Camera cam;
    float notice,travel;
    string note,path;
    bool saved,touch,shake,sfx,eco,snap;
    int bagPage,selection;
    static readonly Key[] hotkeys={Key.Q,Key.E,Key.R,Key.T,Key.V};
    V motion;
    AudioSource speaker;
    AudioClip[] sounds=new AudioClip[4];
    string[] args;
    bool Flag(string flag)=>Array.IndexOf(args,flag)>=0;
    int z=>s.zone;
    int BundleCost=>65+2*(s.level-1);
    public static bool IsolatedTest {get;set;}
    public string CurrentPage=>page.ToString();
    public Vector2 Feet=>g.pos;
    void Awake(){
        args=Environment.GetCommandLineArgs();
        SetupDiagnostics();
        path=IsolatedTest?Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")):
            Path.Combine(Application.persistentDataPath,testing?"test-garden.json":"garden.json");
        saved=Journal.Load(path)!=null;
        cam=Camera.main;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C(0xb6dba1);
        book=Resources.Load<Almanac>("Book");
        quality();
        touch=Application.isMobilePlatform||Flag("-touchDemo");
        sfx=PlayerPrefs.GetInt("effects",1)>0;shake=PlayerPrefs.GetInt("shake",1)>0;
        art=new GardenArt(cam);ui=new Paper(art,1);pop=new Paper(art,2);
        Audio();
        if(bench||Flag("-playDemo"))Begin(false);
        if(Flag("-resumeDemo"))Begin(true);
    }
    void quality(){
        eco=PlayerPrefs.GetInt("eco",0)>0;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=bench?-1:eco?30:60;
    }
    void Audio(){
        speaker=gameObject.AddComponent<AudioSource>();
        var r=new System.Random(24);
        for(int k=0;k<4;k++){
            int n=new[]{3000,5500,4200,3400}[k];float[] buffer=new float[n];float filtered=0;
            for(int i=0;i<n;i++){
                float t=i/(float)n;
                filtered=Lerp(filtered,(float)r.NextDouble()*2-1,k==1?.23f:.54f);
                float env=k==1?Sin(PI*t):Exp(-5*t);
                float impact=k==1?0:Sin((k==2?.042f:k==3?.16f:.078f)*i*(1-t*.46f));
                buffer[i]=env*(filtered*.55f+impact*.36f);
            }
            sounds[k]=AudioClip.Create("Rustle"+k,n,1,24000,false);sounds[k].SetData(buffer,0);
        }
    }
    void Sound(int i){if(sfx)speaker.PlayOneShot(sounds[i],.48f);}
    void Say(string text){note=text;notice=2.6f;}
    void Begin(bool resume){
        s=resume?Journal.Load(path):null;
        if(resume&&s==null){saved=false;page=Page.Title;return;}
        if(s==null)s=new Journey();
        selection=0;
        g=new Field(s,book,bench){say=Say,sound=Sound,save=Save};
        Loaded();Save();
    }
    void Loaded(){art.Landscape(g.Landscape);snap=true;travel=2.5f;notice=0;page=Page.Play;bagPage=0;}
    void Go(int zone){
        if(zone<0||zone>4||zone>1&&s.stage[zone-1]!=4){Say("먼저 보리의 의뢰를 마무리하자");return;}
        g.Enter(zone,zone==0?new V(0,-.8f):new V(-11,0));Loaded();Save();
    }
    void Save(){
        if(g==null||g.dead||bench)return;
        s.x=g.pos.x;s.y=g.pos.y;
        try{Journal.Store(path,s);saved=true;}
        catch(Exception e){Debug.LogError(e.Message);Say("저장하지 못했어. 저장 공간을 확인해 줘.");}
    }
    void Suspend(){
        stickId=-1;mouseStick=false;motion=V.zero;
        Save();PlayerPrefs.Save();if(page==Page.Play)page=Page.Pause;
    }
    void OnApplicationPause(bool paused){if(paused)Suspend();}
    void OnApplicationFocus(bool focused){if(!focused&&Application.isMobilePlatform)Suspend();}
    void OnApplicationQuit()=>Save();
    void Interact(){
        int n=g.Nearby();
        if(n==9)page=Page.Merchant;
        else if(n==1)page=Page.Talk;
        else if(n==3)Go(z+1);
        else if(n==4)Go(z-1);
        else if(n>0)g.Loot(n);
        else Say("보리나 반짝이는 물건에 가까이 다가가자");
    }
    void Respond(){
        if(z==0){page=Page.Shop;return;}
        page=Page.Play;
        if(s.stage[z]==0){s.stage[z]=1;g.Quest();Say("의뢰 시작   ·   "+book.errands[z]);}
        else if(s.Claim()){
            g.NotifyGear(s.bag[s.bag.Count-1]);Sound(3);g.joy=.85f;s.hp=s.Life;s.mp=s.Mana;
            Say("의뢰 완료!   새 장비와 "+(100*z)+" 골드 획득");
            if(z==4)page=Page.End;
        }
        Save();
    }
    void Close(){
        if(page==Page.Settings)page=back;
        else if(page==Page.Confirm)page=Page.Title;
        else if(page==Page.Play){Save();page=Page.Pause;}
        else if(page!=Page.Dead&&page!=Page.Title)page=Page.Play;
    }
    void Action(int code){
        if(code==0)return;
        if(code>=500){ExtraAction(code);return;}
        if(code>=400&&code<416){
            int index=code-400;
            if((s.album&(1<<index))!=0){
                s.companion=s.companion==index+1?0:index+1;
                Sound(3);Save();page=Page.Play;
                Say(s.companion>0?names[index]+" 친구와 함께 출발!":"친구가 집으로 돌아갔어");
            }
            return;
        }
        if(code>=100&&code<107){s.Unequip(code-100);Save();return;}
        if(code>=200&&code<300){
            int i=code-200+bagPage*6;
            if(i<s.bag.Count){s.Equip(i);Sound(3);Save();}return;
        }
        if(code>=300&&code<306){
            int i=code-300+bagPage*6;
            if(i<s.bag.Count){s.gold+=s.bag[i].Price;s.bag.RemoveAt(i);Sound(3);Save();}return;
        }
        if(code>=40&&code<=44){Go(code-40);return;}
        if(code>=20&&code<=23){g.Use(code-20,motion);return;}
        switch(code){
            case 1:if(saved)page=Page.Confirm;else Begin(false);break;
            case 2:Begin(true);break;
            case 3:back=page;page=Page.Settings;break;
            case 4:Save();Application.Quit();break;
            case 5:Close();break;
            case 6:page=Page.Bag;break;
            case 7:page=Page.Map;break;
            case 8:Interact();break;
            case 9:Respond();break;
            case 10:page=Page.Shop;break;
            case 11:if(s.gold>=15){s.gold-=15;s.potions++;Sound(3);Save();}break;
            case 12:if(s.herbs>=2){s.herbs-=2;s.potions+=3;Sound(3);Save();}break;
            case 13:if(s.gold>=BundleCost){s.gold-=BundleCost;g.Acquire(new Gear{slot=(s.bag.Count+s.level)%7,rank=Min(Max(1,z),1+s.level/15),level=s.level});Sound(3);page=Page.Play;}break;
            case 14:Save();page=Page.Title;break;
            case 15:s.hp=s.Life;s.mp=s.Mana;Go(z);break;
            case 16:Begin(false);break;
            case 17:bagPage--;break;
            case 18:bagPage++;break;
            case 24:sfx=!sfx;PlayerPrefs.SetInt("effects",sfx?1:0);Sound(3);break;
            case 25:shake=!shake;PlayerPrefs.SetInt("shake",shake?1:0);break;
            case 26:PlayerPrefs.SetInt("eco",eco?0:1);quality();break;
            case 27:if(!Application.isMobilePlatform)touch=!touch;break;
            case 28:page=Page.Friends;break;
        }
    }
    void ExtraAction(int code){
        if(code>=600&&code<632){
            if(g.StartRoute(code-600))Loaded();return;
        }
        if(code>=550&&code<557){
            if(g.Buy(code-550)){page=Page.Play;Say("구매 완료   ·   가방과 도감에 등록했어");}
            return;
        }
        if(code>=540&&code<545){g.CastSlot(code-540,motion);return;}
        if(code>=530&&code<534){if(s.Assign(code-530,selection)){Sound(3);Save();}return;}
        if(code>=520&&code<527){if(s.Known(code-520))selection=code-520;return;}
        switch(code){
            case 500:page=Page.Skills;break;
            case 501:page=Page.Routes;break;
            case 502:page=Page.Catalog;break;
            case 503:if(s.CanRebirth)page=Page.Rebirth;break;
            case 504:
                if(page!=Page.Rebirth)return;
                Journey next=s.Reborn();if(next==null)return;
                try{Journal.Store(path,next);}
                catch(Exception e){Debug.LogError(e.Message);page=Page.Play;Say("저장 오류로 환생을 취소했어");return;}
                s=next;selection=0;g=new Field(s,book){say=Say,sound=Sound,save=Save};
                Loaded();Say("다시 새싹으로!   환생 "+s.rebirths+"회");Sound(3);break;
            case 505:g.QuickEquip();break;
            case 506:g.Dismiss();break;
            case 507:g.ReturnHome();Loaded();break;
            case 508:g.RequestAttack();break;
        }
    }
    bool Press(Key key)=>Keyboard.current!=null&&Keyboard.current[key].wasPressedThisFrame;
    int Down(Key a,Key b)=>Keyboard.current!=null&&(Keyboard.current[a].isPressed||Keyboard.current[b].isPressed)?1:0;
    int stickId=-1;
    bool mouseStick;
    bool StickArea(V p)=>touch&&page==Page.Play&&p.x>=0&&p.x<310&&p.y>ui.H-300&&p.y<ui.H;
    void Tap(V p){ui.Tap(p);pop.Tap(p);}
    void InputFrame(){
        motion=new V(Down(Key.D,Key.RightArrow)-Down(Key.A,Key.LeftArrow),Down(Key.W,Key.UpArrow)-Down(Key.S,Key.DownArrow));
        if(page!=Page.Play||!touch){stickId=-1;mouseStick=false;}
        var screen=Touchscreen.current;
        bool held=false,anyTouch=false;
        if(screen!=null)foreach(var finger in screen.touches){
            bool began=finger.press.wasPressedThisFrame;
            if(!finger.press.isPressed&&!began)continue;
            anyTouch=true;
            int id=finger.touchId.ReadValue();
            V p=ui.Convert(finger.position.ReadValue());
            if(began&&stickId<0&&StickArea(p))stickId=id;
            if(id==stickId){
                if(finger.press.isPressed){Stick(p);held=true;}
            }else if(began&&!StickArea(p))Tap(p);
        }
        if(!held)stickId=-1;
        if(Mouse.current!=null&&!anyTouch){
            ui.pointer=pop.pointer=ui.Convert(Mouse.current.position.ReadValue());
            if(Mouse.current.leftButton.wasPressedThisFrame){
                mouseStick=StickArea(ui.pointer);if(!mouseStick)Tap(ui.pointer);
            }
            if(!Mouse.current.leftButton.isPressed)mouseStick=false;
            if(mouseStick)Stick(ui.pointer);
        }
        if(Press(Key.Escape)){Close();return;}
        if(Press(Key.Enter)){
            if(page==Page.Title){Begin(saved);return;}
            if(page==Page.Talk){Respond();return;}
            if(page==Page.Dead){Action(15);return;}
        }
        if(Press(Key.I)&&(page==Page.Bag||page==Page.Play))page=page==Page.Play?Page.Bag:Page.Play;
        if(Press(Key.B)&&(page==Page.Friends||page==Page.Catalog||page==Page.Play))page=page==Page.Play?Page.Friends:Page.Play;
        if(Press(Key.M)&&(page==Page.Map||page==Page.Play))page=page==Page.Play?Page.Map:Page.Play;
        if(Press(Key.K)&&(page==Page.Skills||page==Page.Play))page=page==Page.Play?Page.Skills:Page.Play;
        if(Press(Key.J)&&(page==Page.Routes||page==Page.Play))page=page==Page.Play?Page.Routes:Page.Play;
        if(page==Page.Skills){
            for(int i=0;i<4;i++)if(Press(hotkeys[i]))ExtraAction(530+i);
        }
        if(page!=Page.Play)return;
        if(Press(Key.F)){Interact();return;}
        if(Press(Key.Space))g.Use(0,motion);
        if(Press(Key.Z))g.QuickEquip();
        for(int i=0;i<5;i++)if(Press(hotkeys[i]))g.CastSlot(i,motion);
        if(Press(Key.Digit1))g.Use(3,motion);
    }
    void Stick(V p){V d=(p-new V(145,ui.H-146))/72;motion=d.sqrMagnitude<.012f?V.zero:V.ClampMagnitude(new V(d.x,-d.y),1);}
    void Update(){
        ui.Begin();pop.Begin();InputFrame();
        if(testing)Diagnostics();
        if(page==Page.Play){
            float dt=Min(.05f,Time.unscaledDeltaTime);travel-=dt;notice-=dt;
            int land=g.Landscape;
            if(!Flag("-journeyTest"))g.Tick(dt,motion);
            if(g.Landscape!=land){art.Landscape(g.Landscape);snap=true;travel=0;}
            if(g.dead)page=Page.Dead;
        }
        bool menu=page==Page.Title||page==Page.Confirm||page==Page.Settings&&back==Page.Title;
        if(menu)Title();
        else{
            art.Paint(g,shake,snap);snap=false;
            Hud();
        }
        if(page!=Page.Play&&page!=Page.Title)Modal();
        ui.End();pop.End();
        var layer=page==Page.Play||page==Page.Title?ui:pop;
        for(int i=0;i<layer.TapCount;i++){
            int code=layer.ActionAt(i);if(code==0)continue;
            bool combat=code==20||code==23||code==508||code>=540&&code<=544;
            Action(code);
            // A menu choice consumes the frame so another finger cannot buy twice or tap through.
            if(!combat||page!=Page.Play)break;
        }
    }
}
