using System;
using UnityEngine;
using static UnityEngine.Mathf;

[Serializable] public class Spell {
    public string name,detail;
    public int level,cost,icon;
    public float cd,power;
    public Color color;
    public Spell(string name,string detail,int level,int cost,float cd,float power,int icon,int color){
        this.name=name;this.detail=detail;this.level=level;this.cost=cost;this.cd=cd;this.power=power;this.icon=icon;this.color=Paper.C(color);
    }
}
[Serializable] public class Form {
    public string name;
    public int level,attack,armor,life,mana,special;
    public Form(string n,int l,int atk,int def,int hp,int mp,int spell){
        name=n;level=l;attack=atk;armor=def;life=hp;mana=mp;special=spell;
    }
}
[Serializable] public class Merchant {
    public string name;public Vector2 pos;public int rank,price,level;
    public Merchant(string n,int x,int y,int r,int p,int l){name=n;pos=new Vector2(x,y);rank=r;price=p;level=l;}
}
[CreateAssetMenu(menuName="Radish/Growth")]
public class GrowthBook:ScriptableObject {
    static GrowthBook data;
    public static GrowthBook Data {
        get{
            if(!data)data=Resources.Load<GrowthBook>("Growth");
            if(!data)data=CreateInstance<GrowthBook>();
            return data;
        }
    }
    public Route[] routes=Trails.Build();
    public float[] guardianPower={0,205,375,490,590};
    public float[] rootPower={0,24,44,56,64};
    public float[] encounterPower={0,7,9,11,14};
    public Form[] forms={
        new Form("새싹 무",1,0,0,0,0,7),new Form("꽃비 무",12,13,9,75,24,8),
        new Form("단풍 기사",24,32,23,190,50,9),new Form("별빛 마법사",36,58,40,335,84,10),
        new Form("봄의 수호자",48,94,64,520,125,11)};
    public Spell[] spells={
        new Spell("잎사귀 소용돌이","가까운 적 모두에게 잎날 피해",1,18,4.2f,3.15f,9,0xa3ff81),
        new Spell("새싹 파동","앞으로 발사 · 20레벨부터 세 갈래",3,12,3.2f,2.6f,10,0xc1ff54),
        new Spell("이슬비","최대 체력 28% 회복 · 둔화 해제",5,21,14,0,39,0x67efff),
        new Spell("서리별","주변을 얼려 공격을 끊고 2초 정지",9,26,9,2.4f,45,0x78cfff),
        new Spell("가시 덩굴","전방 직선의 모든 적을 관통",16,23,6,5.1f,41,0xcd89ff),
        new Spell("반딧불 떼","가까운 적 최대 네 마리에 연쇄 피해",27,32,8,4.6f,40,0xffe963),
        new Spell("햇살 갑옷","3초 무적과 주변 반격",40,44,21,5.8f,46,0xffbd57),
        new Spell("풀잎 부채","바라보는 쪽으로 잎날 다섯 발",1,20,12,2.25f,8,0xa7fe69),
        new Spell("꽃비 정원","원형 꽃비 공격 · 최대 체력 20% 회복",12,26,13,7.4f,47,0xff96ae),
        new Spell("단풍 폭발","사방 두 겹 불씨 · 주변 적 기절",24,32,15,3.8f,44,0xff803f),
        new Spell("은하수","가까운 적 위치에 별빛 폭발 세 번",36,39,16,5.6f,42,0xae72ff),
        new Spell("봄의 기적","넓은 빛의 파동 · 4초 무적 · 회복",48,50,19,15,46,0xffdf61)};
    public string[] themes={"민들레","연잎","단풍","수정","눈꽃"};
    public string[] pieces={"지팡이","모자","조끼","장갑","신발","반지","목걸이"};
    public int collectionMana=45;
    public Merchant[] merchants={
        new Merchant("우유 토끼",-8,-6,0,35,3),new Merchant("연잎 개굴",12,-5,1,105,10),
        new Merchant("단풍 상단",-7,7,2,240,24),new Merchant("버섯 마녀",9,-7,3,425,39),
        new Merchant("눈꽃 여우",-7,-6,4,690,55)};
    public int rebirthAttack=28,rebirthLife=160,rebirthDefense=12;
    public int[] setAttack={3,6,9,12,18},packLife={35,60,90,125},evolutionArmor={0,3,6,10,15};
    public string[] pets={"5초마다 체력 3%","마나 회복 +3/초","공격력 +8%","받는 피해 -15%"};
    public int[] petPower={3,3,8,15};
    public int Index(int level){int n=0;while(n<4&&level>=forms[n+1].level)n++;return n;}
    public void Sync(Almanac b){
        for(int i=0;i<2;i++){spells[i].cost=b.cost[i+1];spells[i].cd=b.cooldown[i+1];spells[i].power=b.power[i+1];}
    }
}
