using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

public partial class GardenGame {
    static readonly Color mint=C(0xdeefdb),paper=C(0xf1edde),muted=C(0x837b6a);
    static int Bits(int n){
        int count=0;while(n>0){n&=n-1;count++;}return count;
    }
    void Skills(float x,float y){
        Card("성장과 기술    ·    Lv. "+s.level,1118,748);
        var cfg=GrowthBook.Data;
        pop.Panel(x-329,y-77,397,387,mint);
        pop.T((s.FormIndex+1)+"차   "+s.Form.name,x-329,y-238,28,teal);
        pop.Icon(art.Portrait(s.FormIndex),x-329,y-127,177);
        pop.T(s.FormIndex==4?"마지막 진화":"다음 진화   Lv. "+cfg.forms[s.FormIndex+1].level,x-329,y-12,20,teal);
        pop.T("공격 "+s.Attack+"    방어 "+s.Defense,x-329,y+35,24,ink);
        pop.T("체력 "+s.Life+"    마나 "+s.Mana,x-329,y+73,22,ink);
        pop.T("환생 "+s.rebirths+"회    ·    영구 증가",x-330,y+157,23,teal);
        pop.T("공격 +"+s.rebirths*cfg.rebirthAttack+"   방어 +"+s.rebirths*cfg.rebirthDefense+"   체력 +"+s.rebirths*cfg.rebirthLife,x-330,y+194,20,ink);
        pop.Button(s.CanRebirth?503:0,s.CanRebirth?"환생 안내":"설산 의뢰 완료 후 환생",x-330,y+264,336,63,s.CanRebirth,23);
        for(int i=0;i<8;i++){
            int id=i<7?i:s.slots[4];var spell=cfg.spells[id];float yy=y-244+61*i;
            bool known=s.Known(id);bool selected=selection==id;int at=System.Array.IndexOf(s.slots,id);
            pop.Panel(x+212,yy,627,56,i==7?C(0xf2e2f2):selected?C(0xffe499):known?mint:paper);
            pop.Icon(art.prop[spell.icon],x-66,yy,49);
            pop.T(spell.name,x+61,yy-11,21,known?teal:muted);
            pop.T(spell.cost+" MP   "+spell.cd+"초",x+61,yy+13,17,ink);
            pop.T(spell.detail,x+299,yy,17,known?ink:muted);
            pop.T(i==7?"V 고정":!known?"Lv."+spell.level:at<0?"대기":keys[at],x+480,yy,20,known?teal:muted);
            if(known&&i<7)pop.Touch(520+i,x+212,yy,627,56);
        }
        pop.T(cfg.spells[selection].name+" 선택 중   ·   아래 칸을 누르면 장착 또는 맞교환",x+212,y+228,20,teal);
        for(int i=0;i<4;i++){
            int id=s.slots[i];
            float xx=x-20+i*154;
            pop.Button(530+i,keys[i],xx,y+286,141,58,id==selection,22);
            if(id>=0)pop.Icon(art.prop[cfg.spells[id].icon],xx-41,y+286,42);
        }
    }
    void RebirthPage(float x,float y){
        Card("새싹으로 돌아갈까요?",790,558);
        var cfg=GrowthBook.Data;
        pop.Icon(art.actor[0],x-219,y-87,158);
        pop.T("환생 "+(s.rebirths+1)+"회째의 선물",x+91,y-145,27,teal);
        pop.T("기본 공격 +"+cfg.rebirthAttack+"     방어 +"+cfg.rebirthDefense+"     체력 +"+cfg.rebirthLife,x+91,y-94,23,ink);
        pop.T("경험치 "+(100+Min(3,s.rebirths+1)*90)+"%    ·    지역당 필수 탐험길 4개",x+91,y-50,21,leaf);
        pop.T("유지    모든 도감과 수집 보너스, 동행 친구, 누적 시간",x,y+37,22,teal);
        pop.T("초기화    레벨과 진화, 모든 기술과 슬롯, 의뢰와 탐험길",x,y+84,22,ink);
        pop.T("가방과 착용 장비, 재화도 처음으로 돌아가요. 기술은 다시 배워요.",x,y+122,21,ink);
        pop.Button(500,"돌아가기",x-151,y+204,255,59);
        pop.Button(504,"저장하고 환생",x+151,y+204,255,59,true);
    }
    void Collection(float x,float y){
        bool pets=page==Page.Friends;
        int count=0;foreach(int n in s.wardrobe)count+=Bits(n);
        Card("수집 도감     "+(count+Bits(s.album)+Bits(s.formsSeen))+" / 56",1080,752);
        pop.Button(28,"동행 친구   "+Bits(s.album)+"/16",x-243,y-254,340,46,pets,21);
        pop.Button(502,"장비   "+count+"/35      진화   "+Bits(s.formsSeen)+"/5",x+170,y-254,435,46,!pets,21);
        var cfg=GrowthBook.Data;
        if(pets){
            for(int i=0;i<16;i++){
                int zone=i/4;float xx=x-242+i%4*209,yy=y-151+zone*127;
                bool found=(s.album&(1<<i))!=0,active=i+1==s.companion;
                if(i%4==0){
                    pop.T(book.areas[zone+1],x-425,yy-30,21,teal);
                    pop.T(Bits((s.album>>(zone*4))&15)+" / 4",x-425,yy,20,ink);
                    pop.T("체력 +"+cfg.packLife[zone],x-425,yy+29,19,s.Pack(zone)?leaf:muted);
                }
                pop.Panel(xx,yy,195,116,active?gold:found?mint:paper);
                pop.Pic(art.animal[i],xx,yy-21,72,64,found?white:C(0x504e48,.48f));
                pop.T(found?(active?"동행  ":"")+names[i]:"미발견",xx,yy+19,18,found?teal:muted);
                pop.T(cfg.pets[i%4],xx,yy+42,16,found?ink:muted);
                if(found)pop.Touch(400+i,xx,yy,195,116);
            }
        }else{
            for(int i=0;i<5;i++){
                float yy=y-178+i*72;
                pop.T(book.grades[i],x-451,yy-9,20,C(rarity[i]));
                pop.T(Bits(s.wardrobe[i])+" / 7",x-451,yy+16,17,ink);
                for(int j=0;j<7;j++){
                    float xx=x-344+j*98;bool found=(s.wardrobe[i]&(1<<j))!=0;
                    pop.Panel(xx,yy,90,63,found?mint:paper);
                    pop.Pic(art.prop[gearArt[j]],xx,yy,52,52,found?white:C(0x635e57,.38f));
                }
                pop.Pill(x+390,yy,175,44,s.Set(i)?leaf:paper);
                pop.T("공격 +"+cfg.setAttack[i]+(s.Set(i)?" 적용":" 대기"),x+390,yy,19,s.Set(i)?white:muted);
                bool seen=(s.formsSeen&(1<<i))!=0;
                float cx=x-386+i*193;
                pop.Panel(cx,y+216,177,119,seen?mint:paper);
                pop.Pic(art.Portrait(i),cx,y+196,61,75,seen?white:C(0x4a4542,.4f));
                pop.T(i==0?"첫걸음":(i+1)+"차   방어 +"+cfg.evolutionArmor[i],cx,y+253,18,seen?teal:muted);
            }
        }
        pop.Pill(x,y+326,953,49,teal);
        pop.T("영구 보너스      공격 +"+s.CollectionAttack+"      체력 +"+s.CollectionLife+"      방어 +"+s.CollectionArmor+"      5차 달성 마나 +"+s.CollectionMana,x,y+327,21,light);
    }
    void MerchantPage(float x,float y){
        Card("비밀 상인   ·   "+g.Trader.name,960,676);
        pop.Icon(art.prop[32+z],x-315,y-49,228);
        pop.T(book.areas[z]+"의 "+book.grades[g.Trader.rank]+" 장비",x-315,y+117,24,C(rarity[g.Trader.rank]));
        pop.Icon(art.prop[6],x-371,y+178,43);pop.T(s.gold+" G",x-284,y+178,26,teal);
        pop.T("분홍색 점은 비밀 상인이에요.",x-315,y+251,19,muted);
        for(int i=0;i<7;i++){
            Gear item=g.Stock(i);int cost=g.Cost(i);float yy=y-205+i*77;
            bool found=(s.wardrobe[item.rank]&(1<<i))!=0;
            pop.Panel(x+140,yy,598,69,found?paper:mint);
            pop.Icon(art.prop[gearArt[i]],x-115,yy,55);
            pop.T(item.Name+" +"+item.Value,x+43,yy-12,21,ink);
            pop.T(Delta(item,s.Bonus(i)),x+43,yy+14,18,teal);
            pop.T(found?"수집 완료":"미수집",x+206,yy,17,found?muted:teal);
            pop.Button(s.gold>=cost?550+i:0,cost+" G "+(s.gold>=cost?"구매":"부족"),x+342,yy,157,48,s.gold>=cost,19);
        }
    }
    void Routes(float x,float y){
        Card("사계절 편지    ·    "+book.areas[z],1110,748);
        pop.T("이번 여행  "+TimeLabel(s.seconds)+"      누적  "+TimeLabel(s.allSeconds)+"       완료  "+s.Done(z)+"개    ·    목표  "+s.Required+"개",x,y-255,22,teal);
        if(z==0||s.stage[z]==0){
            pop.Icon(art.actor[11],x,y-44,218);
            pop.T(z==0?"지도에서 모험 지역을 골라 줘!":"먼저 여우 보리에게 의뢰를 받아 줘!",x,y+140,29,teal);
            pop.Button(z==0?7:5,z==0?"지도 열기":"돌아가기",x,y+244,240,55,true);return;
        }
        for(int i=0;i<8;i++){
            int id=Trails.Start(z)+i;var route=Trails.all[id];int stop=s.routes[id];
            float xx=x+(i%2==0?-264:264),yy=y-167+i/2*127;
            bool active=id==s.active,done=stop==4,open=s.Open(id);
            pop.Panel(xx,yy,510,116,active?C(0xffe7a2):done?mint:open?C(0xf6e8c9):paper);
            pop.Icon(art.wardens[route.guardian],xx-199,yy,86);
            pop.T((i+1)+"   "+route.title,xx-45,yy-29,22,open?teal:ink);
            pop.T(route.story,xx+35,yy+9,16,open?ink:muted);
            pop.T(done?"완료":!open?"앞의 두 길 완료 후":(stop+1)+"/4   "+Trails.names[(int)route.events[stop]],xx-51,yy+35,17,open?teal:muted);
            if(active)pop.Button(5,"진행 중",xx+177,yy-28,107,36,false,18);
            else if(open&&!g.InTrail)pop.Button(600+id,stop>0?"이어 가기":"출발",xx+177,yy-28,107,36,true,18);
        }
        if(g.InTrail){
            pop.T("이번 정거장부터 다시 시작해요.",x-168,y+312,21,ink);
            pop.Button(507,"탐험길 나가기",x+188,y+312,224,49,true,20);
        }else pop.T("두 길씩 순서를 골라 떠나요. 각 정거장을 마치면 저장하고, 마지막에는 친구와 장비를 얻어요.",x,y+310,21,teal);
    }
}
