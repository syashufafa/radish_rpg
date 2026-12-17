using UnityEngine;
using System;

// A chapter opens its routes in pairs. The fourth stop resolves the local story.
public enum TaskKind { Pack, Beacon, Courier, Caravan, Echo, Quarry, Sanctuary, Chase, Sentinel, Twins, Squall, Harvest }
[Serializable] public sealed class Route {
    public string title,story;
    public TaskKind[] events;
    public int guardian;
    public Route(string title,string story,int guardian,params TaskKind[] events){
        this.title=title;this.story=story;this.guardian=guardian;this.events=events;
    }
}
public static class Trails {
    public const int PerZone=8,Count=32,Stops=4;
    public static readonly string[] names={"갈림길 소동","등불 밝히기","우편 배달","달팽이 이사","메아리 돌","가시 뿌리","꽃밭 지키기","별나비 추적","꿈지기","쌍둥이","폭풍 건너기","이슬 채집"};
    public static readonly string[] tips={
        "붉은 점을 따라가 모든 무리를 달래 줘.",
        "하늘색 원을 따라가 등불을 밝히며 버텨 줘.",
        "상자를 받아 깃발까지! 회피하면 짐을 떨어뜨려.",
        "달팽이 곁에서 함께 걸어 줘. 길을 막는 친구를 달래자.",
        "돌 위에 뜨는 숫자 순서대로 밟아 줘. 틀리면 한 칸 뒤로!",
        "보랏빛 뿌리를 찾아 달래 줘. 호위대는 계속 돌아와.",
        "꽃밭에 머물며 몰려오는 친구들을 달래 줘.",
        "푸른 나비를 따라가 가까이에서 빛을 모아 줘.",
        "꿈지기의 방패가 생기면 빛나는 꽃밭을 찾아가자.",
        "두 꿈지기 중 황금 고리가 있는 쪽만 공격할 수 있어.",
        "파란 꽃밭으로 이동! 폭풍이 올 때 원 안에 있어야 해.",
        "흩어진 이슬을 모아 가운데 우물로 가져가자. 한 번에 세 개!"};
    public static readonly string[] keepers={"연꽃 개굴","잎새 부엉","딸기 달팽","꽃뿔 사슴","도토리 대장","태엽 참새","단풍 너구리","계피 바위","별콩 도롱","달빛 나방","유령 냥이","보석 등딱지","눈곰 아기","구름 물범","서리 부엉","봄바람 용"};
    public static Route[] all=>GrowthBook.Data.routes;
    public static Route[] Build(){
        const TaskKind A=TaskKind.Pack,B=TaskKind.Beacon,C=TaskKind.Courier,D=TaskKind.Caravan,
            E=TaskKind.Echo,F=TaskKind.Quarry,G=TaskKind.Sanctuary,H=TaskKind.Chase,
            K=TaskKind.Sentinel,T=TaskKind.Twins,S=TaskKind.Squall,W=TaskKind.Harvest;
        return new Route[]{
            new Route("연못의 첫 소식","개굴이가 물길을 막았어. 물가에 작은 불을 밝혀 볼까?",0,A,W,B,K),
            new Route("분홍빛 이삿날","집을 잃은 달팽이에게 새 터를 찾아 주자.",2,H,F,C,D),
            new Route("숲의 우편함","답장이 오지 않는대. 부엉이에게 편지를 전하자.",1,C,E,A,K),
            new Route("씨앗 정원","꽃밭에 내려앉은 가시를 걷어 내고 새싹을 지켜 줘.",3,W,F,H,G),
            new Route("길을 잃은 별","꽃사슴의 뿔에 걸린 별을 하늘로 돌려보내자.",3,E,S,D,K),
            new Route("봄비의 발자국","비가 그치기 전에 숲길에 이슬을 채워 줘.",0,B,A,W,S),
            new Route("둘만의 소풍","간식을 나누지 못해 토라진 두 친구를 만나자.",1,D,C,G,T),
            new Route("잎사귀 등대","등대 꼭대기에서 모루가 잃은 첫 꿈을 찾자.",2,F,H,B,K),

            new Route("모래 속 태엽","시간을 되돌리려면 멈춘 태엽을 깨워야 해.",5,E,A,F,K),
            new Route("상인의 낡은 수레","모래바람에 흩어진 짐을 되찾아 길을 열어 주자.",4,W,S,C,D),
            new Route("단풍잎 편지","가을 끝에 남은 한 장의 편지를 전해 줘.",6,C,H,B,K),
            new Route("황혼의 성벽","탑 위에 숨은 두 파수꾼이 길을 비켜 주지 않아.",7,A,G,E,T),
            new Route("바람의 방앗간","날개에 얽힌 뿌리를 풀고 곡식을 옮기자.",5,F,W,D,S),
            new Route("주황 지붕 축제","노을빛 축제 등불을 켜고 마지막 손님을 모셔 와.",4,B,C,A,K),
            new Route("모래시계 광장","광장에 드리운 그림자가 둘로 갈라졌어.",6,S,E,H,T),
            new Route("해시계의 바늘","가장 긴 그림자를 따라 석냥이의 시간을 되찾자.",7,D,F,G,K),

            new Route("별을 삼킨 호수","물에 잠긴 별을 도롱이에게 돌려주자.",8,W,H,E,K),
            new Route("달빛 우체국","동굴 깊이 배달되지 못한 편지에 빛을 담아 줘.",9,B,D,C,G),
            new Route("투명한 발자국","사라지는 고양이의 발자국이 가리키는 곳은 어딜까?",10,H,S,A,K),
            new Route("수정의 미로","두 수정 사이로 메아리가 달아나고 있어.",11,F,E,B,T),
            new Route("한밤의 소풍","작은 친구가 혼자 어둠을 건널 수 있게 도와줘.",8,C,G,S,D),
            new Route("꿈꾸는 버섯","버섯을 괴롭히는 가시부터 없애자.",10,A,W,F,K),
            new Route("보름달 조각","하나였던 달빛이 호수와 하늘로 흩어졌어.",9,E,C,H,T),
            new Route("깊은 별의 샘","별빛을 모아 루루의 날개를 다시 밝혀 줘.",11,D,B,G,K),

            new Route("눈 속의 우체통","눈보라 너머 눈곰에게 봄의 소식을 보내 줘.",12,C,S,E,K),
            new Route("얼음 다리","깨지는 얼음 아래로 친구들이 지나갈 거야.",13,F,A,B,D),
            new Route("북극광의 깃털","서리 부엉이에게 오로라 빛을 모아 주자.",14,H,W,G,K),
            new Route("눈사람 형제","같은 꿈을 꾸는 두 친구가 눈 속에 갇혔어.",12,D,E,F,T),
            new Route("마지막 겨울꽃","산을 내려갈 씨앗을 눈보라에서 지켜 줘.",13,B,S,C,G),
            new Route("빙하의 균열","흩어진 얼음을 거두면 거대한 잠이 깨어날 거야.",14,W,F,A,K),
            new Route("하얀 밤의 약속","봄을 기다리는 친구들이 마지막으로 모였어.",15,G,H,D,T),
            new Route("봄으로 가는 문","마지막 봉인을 풀어 두부에게 봄바람을 보내자.",15,E,B,S,K)
        };
    }
    public static int Start(int zone)=>(zone-1)*PerZone;
}

