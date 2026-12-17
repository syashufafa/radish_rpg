using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using V=UnityEngine.Vector2;

public partial class GardenGame {
    static readonly string[] keys={"Q","E","R","T","V"};
    static readonly string[] cooldownLabels=new string[31];
    static GardenGame(){for(int i=0;i<cooldownLabels.Length;i++)cooldownLabels[i]=i.ToString();}
    readonly string[] cached=new string[9];
    readonly int[] counters=new int[9];
    string Value(int i,int n,string prefix=""){
        if(cached[i]==null||counters[i]!=n){cached[i]=prefix+n;counters[i]=n;}
        return cached[i];
    }
    string Ratio(int i,int n,int max,string prefix=""){
        int key=n*65536+max;
        if(cached[i]==null||counters[i]!=key){cached[i]=prefix+n+" / "+max;counters[i]=key;}
        return cached[i];
    }
    static readonly string[] hints={"","보리와 대화","상자 열기","다음 지역","이전 지역","햇살꽃 채집","햇살꽃 채집","햇살꽃 채집","햇살꽃 채집","비밀 상인"};
    static readonly int[] rarity={0x746558,0x218454,0x1972a9,0x9354bc,0xb46219};
    static readonly int[] gearArt={12,13,14,28,15,29,30};
    static readonly string[] names={"말랑콩","딸기송이","밤토리","꽃관 가시","콩도토리","단풍꼬리","줄무늬 멧콩","단풍 가시","포도날개","소다송이","돌돌이","수정 가시","눈뭉치","목도리 퐁","설탕여우","눈꽃 가시"};
    void Title(){
        float w=ui.W,h=ui.H,x=w*.265f,y=h*.43f;
        float dx=Max(Screen.width/ui.scale,Screen.height/ui.scale*art.title.rect.width/art.title.rect.height);
        ui.Pic(art.title,w/2,h/2,dx+2,dx*art.title.rect.height/art.title.rect.width+2,white);
        float lift=Sin(Time.unscaledTime*1.75f)*4;
        ui.Bold("무의 모험",x,y-88+lift,122,teal,light,6);
        ui.T("사 계 절 의  편 지",x,y+8+lift,37,teal);
        ui.Icon(art.prop[4],x-162,y+3+lift,44);ui.Icon(art.prop[4],x+162,y+3+lift,44);
        ui.Button(saved?2:1,saved?"이어 하기":"모험 시작",x,y+135,310,76,true,34);
        if(saved)ui.Button(1,"새 게임",x-81,y+220,145,55);
        ui.Button(3,"설정",x+(saved?81:-81),y+220,145,55);
        if(!saved)ui.Button(4,"종료",x+81,y+220,145,55);
        if(saved)ui.Button(4,"종료",w-70,42,100,47);
    }
    string Goal(){
        if(g.InTrail)return Trails.names[(int)g.Event]+"   "+g.score+" / "+g.goal;
        if(z==0)return "보리의 상점에서 쉬어 가자";
        if(g.Rescue)return g.escort?"보리에게 나비 데려가기":"길 잃은 나비 찾기   "+s.butterflies+" / 3";
        if(g.shield)return "꽃밭 안에서 방패 풀기";
        if(g.Bloom)return "꽃밭 지키기   "+s.blooms[z]+" / "+g.BloomsNeeded;
        switch(s.stage[z]){
            case 0:return "여우 보리에게 말 걸기";
            case 1:
                if(s.kills[z]<book.goal[z])return Ratio(6,s.kills[z],book.goal[z],"친구 달래기   ");
                if(g.NeedChest)return "북쪽에서 빛의 상자 찾기";
                if(s.flowers[z]<g.FlowersNeeded)return "햇살꽃 모으기   "+s.flowers[z]+" / "+g.FlowersNeeded;
                if(s.elite[z]==0)return "황금 가시를 찾아 달래기";
                return "J 탐험길 완료   "+s.Done(z)+" / "+s.Required;
            case 2:return book.bosses[z]+" 깨우기";
            case 3:return "보리에게 돌아가 보상 받기";
            default:return z==4?"여정 완료! 자유롭게 탐험하기":"지도에서 "+book.areas[z+1]+" 이동";
        }
    }
    V ScreenPos(V world)=>ui.Convert(cam.WorldToScreenPoint(world));
    void Pin(V p,float width,Color color){
        float x=ui.W-128+p.x*5.5f,y=106-p.y*5.5f;
        ui.Circle(x,y,width+3,ink);ui.Circle(x,y,width,color);
    }
    void Hud(){
        float w=ui.W,h=ui.H,x=w/2;
        var fox=ScreenPos(g.fox+V.up*2.05f);
        if(!g.InTrail&&fox.x>0&&fox.x<w&&fox.y>122){
            ui.Pill(fox.x,fox.y,87,34,shade);
            ui.T(z>0&&(s.stage[z]==0||s.stage[z]==3)?"보리 !":"보리",fox.x,fox.y,22,gold);
        }
        ui.Pill(191,76,333,100,shade);
        ui.Bar(235,61,188,26,s.hp/s.Life,C(0xf76b68));ui.T(Ratio(0,(int)s.hp,s.Life),235,61,18,white);
        ui.Bar(235,89,188,21,s.mp/s.Mana,C(0x49bdea));ui.T(Ratio(1,(int)s.mp,s.Mana),235,89,16,white);
        ui.Bar(235,109,187,11,s.level==Journey.Limit?1:s.xp/(float)s.Need,gold);
        ui.Circle(79,76,110,ink);ui.Circle(79,76,103,C(0xffe1a0));ui.Circle(79,76,95,C(0x75b88a));
        ui.Icon(art.Portrait(s.FormIndex),79,71,84);ui.Pill(79,119,78,30,teal);ui.T(Value(2,s.level,"Lv. "),79,119,19,light);
        ui.Pill(109,165,152,41,shade);ui.Icon(art.prop[6],57,165,34);ui.T(Value(3,s.gold),121,165,22,light);
        ui.Pill(274,165,159,42,teal);ui.Icon(art.animal[s.companion>0?s.companion-1:0],221,164,38);
        ui.T(touch?"수집 도감":"수집 도감  B",291,166,19,light);ui.Touch(28,274,165,159,46);
        ui.Panel(w-128,106,214,148,teal);ui.Pic(art.land[g.Landscape],w-128,106,204,136,white);
        foreach(var m in g.mobs)if(m.Alive)Pin(m.pos,m.Boss?15:m.Elite?11:6,m.Boss||m.Elite?gold:C(0xfc695b));
        if(g.InTrail)TrailHud(w,h);
        else{
        Pin(g.Trader.pos,10,C(0xf5a6ff));
        V merchant=ScreenPos(g.Trader.pos+V.up*2.28f);
        if(merchant.x>70&&merchant.x<w-70&&merchant.y>206&&merchant.y<h-148){
            ui.Pill(merchant.x,merchant.y,123,34,shade);ui.T("비밀 상인",merchant.x,merchant.y,20,gold);
        }
        for(int i=0;i<4;i++)if((s.harvest[z]&(1<<i))==0)Pin(g.plants[i],5,gold);
        if(z>0&&s.chest[z]==0)Pin(g.chest,8,C(0xf6b367));
        Pin(g.fox,10,C(0x57e4cd));}
        Pin(g.pos,11,white);
        if(g.Rescue||g.Bloom||g.shield){
            Pin(g.Flower,14,C(0x5996ff));
            V p=ScreenPos(g.Flower+V.up*2);
            float px=Clamp(p.x,70,w-70),py=Clamp(p.y,123,h-122);
            if(px>w-343&&py<330)py=330;
            if(px<360&&py<260)py=260;
            if(py>h-226&&(px>w-464||px<320))py=h-226;
            if(px!=p.x||py!=p.y){
                ui.Circle(px,py,62,teal);ui.Circle(px,py,55,light);
                ui.Icon(g.escort?art.actor[11]:art.prop[31],px,py,49);
            }
            if(!g.Rescue){
                ui.Pill(x,h-230,276,63,shade);
                ui.T("꽃밭 안에 머물러 줘",x,h-244,21,light);
                ui.Bar(x,h-219,225,16,g.charge/g.Duration,gold);
            }
        }
        ui.Pill(w-128,179,204,37,teal);ui.T(book.areas[z],w-128,180,21,white);
        ui.Touch(7,w-128,112,215,182);
        ui.Button(5,"II",w-284,60,touch?83:62,touch?67:56,false,26);
        ui.Button(6,"",w-284,140,touch?83:62,touch?74:57);ui.Icon(art.prop[7],w-284,140,touch?60:47);
        if(!touch)ui.Bold("I",w-256,152,19,light,ink);
        ui.Panel(w-176,252,308,87,shade);
        ui.T(g.InTrail?g.Path.title+"  "+(g.Stop+1)+"/4":z==0?"새싹 마을":book.errands[z],w-176,234,22,gold);
        ui.T(Goal(),w-176,267,21,white);
        if(g.boss!=null){
            ui.Pill(x,62,490,83,shade);
            ui.T(g.boss.warden>=0?Trails.keepers[g.boss.warden]:book.bosses[z],x,44,25,white);
            ui.Bar(x,77,430,21,g.boss.hp/g.boss.max,C(0xf56566));
            if(g.boss.wind>0&&g.boss.pattern==3)ui.Bold("안쪽 초록 원으로!",x,139,26,light,teal);
        }else if(travel>0){
            ui.Bold(g.InTrail?g.Path.title:book.areas[z],x,79,44,light,teal,3);
        }
        if(notice>0){
            float nx=touch&&g.Offer!=null?Min(x-80,w-834):x-80;
            ui.Pill(nx,h-175,576,48,shade);ui.T(note,nx,h-175,22,light);
        }
        int n=g.Nearby();
        if(n>0&&!(n==3&&z==4)){
            ui.Button(8,(touch?"":"F    ")+hints[n],x-160,h-96,245,58,true,24);
        }
        if(touch){
            ui.Circle(145,h-146,194,C(0x22413b,.4f));ui.Circle(145,h-146,167,C(0xfffdea,.32f));
            ui.Circle(145+motion.x*52,h-146-motion.y*52,87,C(0xfffdea,.83f));
        }else{
            ui.Pill(222,h-53,386,47,shade);ui.T("WASD  이동     자동 공격     I  가방     M  지도",222,h-53,20,light);
        }
        SkillHud(w,h);
        foreach(var e in g.fx)if(e.art<0){
            var p=ScreenPos(e.pos);
            if(e.art==-2)ui.Bold("레벨 업!",x,194,41,gold,teal,3);
            else if(p.y>125&&p.y<h-65&&p.x>0&&p.x<w){
                V hero=ScreenPos(g.pos);
                if(p.x>w-(touch?540:430)&&p.y>h-300&&g.Offer!=null)continue;
                if(Abs(p.x-hero.x)<62&&Abs(p.y-hero.y)<120)p.x=hero.x+(p.x<hero.x?-75:75);
                ui.Bold(e.text,p.x,p.y-70*(1-e.life/e.span),29,e.tint,C(0x512d24));
            }
        }
    }
    void Card(string heading,float w,float h,bool close=true){
        float x=pop.W/2,y=pop.H/2;
        pop.Panel(x,y+7,w+10,h+10,C(0x203834,.67f));
        pop.Panel(x,y,w,h,C(0xfffbec));pop.Panel(x,y-h/2+42,w-10,74,teal);
        pop.T(heading,x,y-h/2+43,32,light);
        if(close)pop.Button(5,"닫기",x+w/2-65,y-h/2+40,90,42,false,20);
    }
    void Bag(float x,float y){
        Card("무의 가방",1030,670);
        pop.T("Lv. "+s.level+"    공격 "+s.Attack+"    방어 "+s.Defense+"    치명타 "+RoundToInt(s.Crit*100)+"%    경험치 "+s.xp+" / "+s.Need+"    "+s.gold+" G",x,y-224,24,ink);
        pop.T("장비   ·   눌러서 해제",x-319,y-171,23,teal);
        pop.T("발견한 장비   ·   장착 시 변화",x+166,y-171,23,teal);
        for(int i=0;i<7;i++){
            Gear eq=s.worn[i];float yy=y-117+i*52;
            pop.Panel(x-320,yy,314,46,eq==null?C(0xeeeada):C(0xe0efdc));
            pop.Icon(art.prop[gearArt[i]],x-446,yy,42);
            pop.T((eq==null?book.slots[i]+"   -":eq.Name+"   +"+eq.Value),x-298,yy,20,eq==null?C(0x867a68):C(rarity[eq.rank]));
            if(eq!=null)pop.Touch(100+i,x-320,yy,314,48);
        }
        int last=Max(0,(s.bag.Count-1)/6);bagPage=Clamp(bagPage,0,last);
        for(int i=0;i<6&&bagPage*6+i<s.bag.Count;i++){
            var item=s.bag[bagPage*6+i];float yy=y-111+i*62;
            pop.Panel(x+168,yy,615,57,C(0xf3edda));
            pop.Icon(art.prop[gearArt[item.slot]],x-101,yy,49);
            pop.T(book.grades[item.rank]+"  "+item.Name+" +"+item.Value,x+49,yy-11,19,C(rarity[item.rank]));
            pop.T(Delta(item,s.Bonus(item.slot)),x+49,yy+12,17,ink);
            pop.Button(200+i,"장착",x+250,yy,114,42,true,20);
            pop.Button(300+i,"판매 "+item.Price+" G",x+388,yy,135,42,false,19);
        }
        if(s.bag.Count==0)pop.T("숲을 탐험해서 장비를 모아 보자!",x+164,y+20,24,ink);
        if(bagPage>0)pop.Button(17,"이전",x+44,y+279,100,42);
        if(bagPage<last)pop.Button(18,"다음",x+344,y+279,100,42);
        pop.T((bagPage+1)+" / "+(last+1),x+196,y+279,21,teal);
        pop.T("체력 "+s.Life+"    마나 "+s.Mana+"    햇살꽃 "+s.herbs,x-320,y+278,20,ink);
    }
    void Modal(){
        float x=pop.W/2,y=pop.H/2;
        pop.Pic(null,x,y,pop.W+600,pop.H+600,C(0x122e30,.61f));
        switch(page){
        case Page.Friends:case Page.Catalog:Collection(x,y);break;
        case Page.Routes:Routes(x,y);break;
        case Page.Merchant:MerchantPage(x,y);break;
        case Page.Skills:Skills(x,y);break;
        case Page.Rebirth:RebirthPage(x,y);break;
        case Page.Confirm:
            Card("새로운 모험",612,308);
            pop.T("기존 모험 기록을 덮어쓸까요?",x,y,28,ink);
            pop.Button(16,"새로 시작",x,y+83,226,56,true);break;
        case Page.Pause:
            Card("잠깐 쉬어 가기",550,574);
            pop.Button(5,"돌아가기",x,y-148,324,56,true);
            pop.Button(6,"가방",x,y-77,324);
            pop.Button(7,"세계 지도",x,y-8,324);
            pop.Button(3,"설정과 조작법",x,y+61,324);
            pop.Button(14,"저장 후 첫 화면",x,y+130,324);
            pop.Button(4,"저장 후 종료",x,y+199,324);break;
        case Page.Settings:
            Card("설정과 조작법",770,578);
            pop.Button(24,"효과음   "+(sfx?"켜짐":"꺼짐"),x-160,y-135,278);
            pop.Button(25,"화면 흔들림   "+(shake?"켜짐":"꺼짐"),x+160,y-135,278);
            pop.Button(26,"프레임   "+(eco?"30":"60"),x-160,y-55,278);
            if(Application.isMobilePlatform)pop.T("터치 조작",x+160,y-55,23,teal);
            else pop.Button(27,touch?"터치 조작":"키보드 조작",x+160,y-55,278);
            pop.T(touch?"왼쪽 스틱으로 이동하며 오른쪽 기술과 회피를 눌러요.":"이동  WASD / 방향키       회피  Space       대화 · 채집  F",x,y+25,23,teal);
            pop.T(touch?"공격을 누르면 가까운 적 중 다음 적에게 집중해요.":"일반기  Q E R T       진화기  V       물약  1       빠른 장착  Z",x,y+70,23,teal);
            pop.T(touch?"가방은 오른쪽 위, 지도는 작은 지도를 눌러요.":"가방 I    지도 M    기술 K    도감 B    탐험 J    정지 Esc",x,y+115,23,teal);
            pop.T("공격은 자동!   붉은 범위가 보이면 빠르게 회피해 줘.",x,y+192,24,ink);break;
        case Page.Bag:Bag(x,y);break;
        case Page.Map:
            Card("세계 지도",1144,467);
            for(int i=0;i<5;i++){
                float xx=x+(i-2)*216;
                bool open=i<=1||s.stage[i-1]==4;
                pop.Pic(art.land[i],xx,y-47,200,134,open?white:C(0x6f7975));
                pop.T(book.areas[i],xx,y+54,24,ink);
                pop.T(i==0?"회복 · 상점":"권장 Lv. "+book.levels[i],xx,y+89,19,teal);
                if(open&&(z!=i||g.InTrail))pop.Button(40+i,(s.visited&(1<<i))!=0?"다시 가기":"출발",xx,y+155,165,55,true);
                else pop.T(i==z?"현재 위치":"이전 의뢰 완료 후",xx,y+155,20,ink);
            }break;
        case Page.Talk:
            Card("숲길 안내자  ·  보리",808,412);
            pop.Icon(art.actor[11],x-262,y-10,216);
            pop.T(z==0||s.stage[z]==0?book.story[z]:s.stage[z]==3?"무야, 우리 숲을 지켜 줘서 고마워!\n이건 네가 피워 낸 작은 기적이야.":Goal(),x+99,y-12,24,ink);
            pop.Button(9,z==0?"상점 열기":s.stage[z]==0?"의뢰 받기":s.stage[z]==3?"보상 받기":"계속 탐험",x+119,y+117,235,63,true,26);
            if(z>0)pop.Button(10,"상점",x-164,y+117,191,63);break;
        case Page.Shop:
            Card("보리의 잡화점",720,486);
            pop.T("보유 골드  "+s.gold+"      햇살꽃  "+s.herbs+"      물약  "+s.potions,x,y-109,26,ink);
            pop.Button(11,s.gold<15?"물약 1개    ·    골드 부족":"물약 1개    ·    15 골드",x,y-33,468,60,s.gold>=15);
            pop.Button(12,s.herbs<2?"물약 3개    ·    햇살꽃 2개 필요":"물약 3개    ·    햇살꽃 2개",x,y+50,468,60,s.herbs>=2);
            pop.Button(13,s.gold<BundleCost?"장비 꾸러미    ·    골드 부족":"장비 꾸러미    ·    "+BundleCost+" 골드",x,y+133,468,60,s.gold>=BundleCost);break;
        case Page.Dead:
            Card("잠깐, 숨을 고르자",620,418,false);
            pop.Icon(art.actor[6],x,y-32,171);
            pop.T("획득한 보상은 그대로 남아 있어.",x,y+61,23,ink);
            pop.Button(15,"다시 도전",x,y+133,280,60,true);break;
        case Page.End:
            Card("봄을 되찾은 날",750,472);
            pop.Icon(art.Portrait(s.FormIndex),x,y-53,187);
            pop.T("초록 숲의 심장이 다시 뛰기 시작했어요.",x,y+76,29,teal);
            pop.T("이번 여행   "+TimeLabel(s.seconds)+"     ·     환생 "+s.rebirths+"회",x,y+117,23,ink);
            pop.Button(7,"다시 모험하기",x-148,y+179,257,54,true);
            pop.Button(500,"성장과 환생",x+148,y+179,257,54);break;
        }
    }
}
