using System;
using static UnityEngine.Mathf;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName="Radish/Almanac")]
public sealed class Almanac : ScriptableObject {
    public string[] areas={"새싹 마을","초록 숲","노을 폐허","보랏빛 동굴","눈꽃 산맥"};
    public string[] bosses={"","꽃잠지기 모루","노을 석냥이","별빛 날개 루루","눈구름 두부"};
    public string[] errands={"","숲에 잠든 봄","부서진 해시계","어둠 속 작은 빛","마지막 눈송이"};
    public string[] story={"오늘도 포근한 바람이 부네.\n마을에서는 천천히 쉬어 가!",
        "꽃잠지기 모루가 깊은 악몽에 빠졌어.\n숲 친구들을 달래고 황금 가시를 찾아 줘!",
        "해시계가 멈추자 석냥이도 돌이 됐어.\n노란 꽃 두 송이와 황금 가시의 힘이 필요해.",
        "동굴에서 별빛이 사라졌어!\n상자에 든 빛을 찾아 황금 가시를 잠재워 줘.",
        "눈이 그치면 두부도 집에 올 수 있을 거야.\n꽃 세 송이를 모으고 황금 가시를 달래 줘."};
    public int[] levels={1,1,16,31,46};
    public int[] goal={0,6,5,7,8};
    public string[] slots={"꽃봉오리 지팡이","도토리 모자","풀잎 조끼","밤송이 장갑","산책 신발","이슬 반지","햇살 목걸이"};
    public string[] grades={"일반","고급","희귀","영웅","전설"};
    public float speed=5.1f, range=2.1f, attackPeriod=.62f, dodgeTime=.27f, invulnerability=.39f;
    public float[] cooldown={1.45f,4.2f,3.2f,8};
    public int[] cost={0,18,12,0};
    public float[] power={1,3.15f,2.6f};
}
[Serializable] public class Gear {
    public int slot,rank,level;
    public string Name=>GrowthBook.Data.themes[rank]+" "+GrowthBook.Data.pieces[slot];
    public int Value=>2+level+rank*4;
    public int Price=>6+rank*8+level;
    static readonly string[] statNames={"공격","방어","체력","공격","회피 속도","치명타","마나"};
    public string Stat=>statNames[slot];
    public bool Better(int current)=>Value>current&&(slot!=4||current<59);
}
[Serializable] public partial class Journey : ISerializationCallbackReceiver {
    public int version=2,zone=1,level=1,xp,gold=22,potions=4,herbs;
    public float hp=120,mp=60,x=-11,y=0;
    public int[] stage=new int[5], kills=new int[5], flowers=new int[5], chest=new int[5], elite=new int[5], harvest=new int[5];
    public int visited=2,album,companion;
    public int butterflies;
    public int[] blooms=new int[5];
    public List<Gear> bag=new List<Gear>();
    [NonSerialized] public Gear[] worn=new Gear[7];
    [SerializeField] List<Gear> equipped=new List<Gear>();
    // Only serialize occupied slots. Unity expands null entries in inline arrays.
    public void OnBeforeSerialize(){
        equipped.Clear();
        foreach(var item in worn)if(item!=null)equipped.Add(item);
    }
    public void OnAfterDeserialize(){
        worn=new Gear[7];
        if(equipped!=null)foreach(var item in equipped)worn[item.slot]=item;
    }
    public int Bonus(int slot)=>worn[slot]?.Value??0;
    public float Crit=>.09f+Bonus(5)*.006f+(level>=10?.06f:0);
    public bool Gain(int amount){
        int before=level; xp+=RoundToInt(amount*(1+Min(3,rebirths)*.9f));
        while(level<Limit && xp>=Need){xp-=Need;level++;Refresh();hp=Life;mp=Mana;}
        if(level==Limit)xp=0;
        return before!=level;
    }
    public bool Claim(){
        if(active>=0||stage[zone]!=3)return false;
        stage[zone]=4;gold+=100*zone;potions+=3;
        var item=new Gear{slot=zone+2,rank=zone,level=level};
        Register(item);bag.Add(item);Gain(Need/2);
        return true;
    }
    public void Equip(int i){
        Gear g=bag[i];bag.RemoveAt(i);
        if(worn[g.slot]!=null)bag.Add(worn[g.slot]);
        worn[g.slot]=g;Register(g);hp=Min(hp,Life);mp=Min(mp,Mana);
    }
    public void Unequip(int slot){
        if(worn[slot]!=null)bag.Add(worn[slot]);
        worn[slot]=null;hp=Mathf.Min(hp,Life);mp=Mathf.Min(mp,Mana);
    }
    public bool Valid(){
        if(version!=2||!ValidGrowth()||zone<0||zone>4||level<1||level>Limit||bag==null||worn?.Length!=7||blooms?.Length!=5||companion<0||companion>16||butterflies<0||butterflies>3||
            stage?.Length!=5||kills?.Length!=5||flowers?.Length!=5||chest?.Length!=5||harvest?.Length!=5||elite?.Length!=5||
            !(Mathf.Abs(x)<=16&&Mathf.Abs(y)<=10&&hp>=0&&mp>=0))return false;
        foreach(var g in bag)if(g==null||g.slot<0||g.slot>6||g.rank<0||g.rank>4)return false;
        for(int i=0;i<7;i++)if(worn[i]!=null&&(worn[i].slot!=i||worn[i].rank<0||worn[i].rank>4))return false;
        return true;
    }
}
public static class Journal {
    [Serializable] class Envelope { public string body,hash; }
    static string Digest(string s)=>Hash128.Compute(s).ToString();
    public static void Store(string path,Journey data){
        string json=JsonUtility.ToJson(data);
        File.WriteAllText(path+".tmp",JsonUtility.ToJson(new Envelope{body=json,hash=Digest(json)}));
        if(!File.Exists(path)){File.Move(path+".tmp",path);File.Copy(path,path+".bak",true);}
        else if(Read(path)!=null) File.Replace(path+".tmp",path,path+".bak");
        else {File.Delete(path);File.Move(path+".tmp",path);}
    }
    static Journey Read(string path){
        try{
            if(!File.Exists(path))return null;
            var v=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if(v==null||string.IsNullOrEmpty(v.body)||Digest(v.body)!=v.hash)return null;
            var s=JsonUtility.FromJson<Journey>(v.body);
            bool legacy=s!=null&&s.version==1;
            s?.Upgrade();
            if(s==null||!s.Valid())return null;
            if(legacy&&path.EndsWith(".json")&&!File.Exists(path+".v1")){
                try{File.Copy(path,path+".v1");}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            return s;
        }catch(Exception){return null;}
    }
    public static Journey Load(string path)=>Read(path)??Read(path+".tmp")??Read(path+".bak");
}
