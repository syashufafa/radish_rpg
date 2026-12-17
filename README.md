# 무의 모험 — 사계절의 편지

Windows용 한국어 싱글 액션 RPG. 이 저장소에는 Unity 프로젝트 소스가 들어 있다. Unity Hub에서 복제한 폴더를 Unity 6000.7.0f1로 열고 `Assets/Garden.unity` 씬에서 Play를 누르면 된다.

Windows 빌드 후에는 `Builds/Windows/Radish.exe`를 실행한다. 배포 파일을 옮길 때는 EXE와 나머지 폴더를 함께 복사해야 한다. 저장 파일은 Windows 기준 %USERPROFILE%\AppData\LocalLow\SproutGarden\Radish\garden.json이다. 저장 중단 대비 임시 파일과 이전 저장본 .bak을 사용한다.

## 첫 모험

1. 모험 시작을 누르고 보리 옆에서 F를 눌러 의뢰를 받는다. 동쪽으로 가면 말랑콩이 따라온다. 무는 가까이 있는 친구에게 자동으로 잎날을 날린다. 위험한 빨간 영역은 뛰어서 빠져나온다.
2. 새 장비가 현재 장비보다 좋으면 우측 하단의 바로 장착 또는 Z를 누른다. I로 가방을 열어 직접 장착하고 판매할 수도 있다. B에서 동행 친구를 선택하면 회복, 마나, 공격, 피해 감소 중 하나를 얻는다. 분홍색 점으로 표시된 각 지역 비밀 상인에게 F로 장비를 살 수 있다.
3. 길을 잃은 나비는 가까이 가면 따라온다. 서쪽 보리에게 데려다주자. 황금 가시를 달래고 파란 나비 표시를 따라가 꽃밭에 머문다. 꽃밭 밖으로 나갔다가 다시 들어와도 채운 시간은 유지된다.
4. J로 탐험길을 열고 두 길 중 하나를 고른다. 지역마다 8개 경로가 있고 경로마다 4개 정거장이 있다. 나가기나 사망 후에는 현재 정거장부터 다시 시작한다. 의뢰와 탐험길을 완료하면 동쪽의 수호자가 깨어난다.
5. 푸른 방패가 생기면 꽃밭으로 가서 방패를 풀자. 악몽이 사라지면 보리에게 돌아가 보상을 받고 M으로 다음 지역을 선택한다. 마을로 이동하면 체력과 마나가 회복된다.
6. Lv.1, 12, 24, 36, 48에 진화하고 60까지 성장한다. K에서 배운 일반기를 고르고 장착할 칸을 누른다. 이미 장착한 기술이면 맞바꾼다. 설산 의뢰 완료 후 K에서 환생할 수 있다. [초기화 항목과 누적 보너스](Docs/Expansion.md)를 확인하자.

| 기능 | PC |
| --- | --- |
| 이동 | WASD / 방향키 |
| 자동 공격 | 근처에 있는 적을 향해 자동 발동 |
| 회피 | Space |
| 일반기 네 칸, 진화 전용기 | Q, E, R, T / V |
| 성장·기술, 탐험길, 바로 장착 | K, J, Z |
| 물약, 대화와 채집 | 1, F |
| 가방, 수집 도감, 지도 | I, B, M |
| 일시정지와 설정 | Esc 또는 오른쪽 위 II |
| 메뉴 선택 | 마우스 클릭 |

설정에서 터치 조작을 켜면 왼쪽 스틱을 마우스로도 쓸 수 있다. 모바일에서는 오른쪽 아래 행동 버튼과 화면 하단 상호작용 버튼을 사용한다. 효과음, 화면 흔들기, 30 / 60프레임 전환을 지원한다. 배경음악은 없다.

## 개발

Unity 프로젝트는 URP 2D, UI Canvas, Input System과 Tilemap을 사용한다. 씬의 GardenGame이 월드와 UI를 준비한다. 설정을 재생성하려면 Radish > Prepare 메뉴를 사용한다.

- Assets/Resources/Book.asset에서 지역, 대사, 스킬 비용, 공격 속도, 쿨타임 등 기본값을 조절한다.
- Assets/Resources/Growth.asset에서 진화, 일반기와 전용기, 상인 상품, 수집·환생 보너스, 탐험 순서와 지역별 난도를 조절한다. 기존 두 스킬 비용과 계수는 Book.asset 기준이다.
- Progression.cs, Powers.cs, Commerce.cs, Expedition.cs가 성장, 기술, 장비 알림과 거래, 탐험 과제를 담당한다. AdventurePages.cs와 AdventureHud.cs는 추가 화면을 그린다.
- Assets/Scripts/Field.cs가 전투와 이동, Ritual.cs가 나비와 소원꽃, Almanac.cs가 정의와 저장을 담당한다.
- GardenArt.cs는 스프라이트와 화면 연출, Pages.cs와 Paper.cs는 HUD와 메뉴, GardenGame.cs는 입력과 게임 진행을 담당한다.
- 스프라이트 및 배경은 Assets/Resources/Art에 있다. 그림 생성 기록은 Docs/Art.md, Docs/ArtExpansion.md, Docs/ExpansionArt.md를 참고한다. 원본 참고 자료와 로컬 테스트 출력은 저장소에서 제외한다.
- Tests는 Unity Test Runner에서 EditMode와 PlayMode로 실행한다. Windows 빌드는 에디터 종료 후 프로젝트 루트의 PowerShell에서 아래 명령을 실행한다.

~~~powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe' -batchmode -nographics -projectPath $PWD.Path -executeMethod BuildGarden.Windows -quit -logFile windows.log
~~~

실행 옵션과 결과는 Docs/QA.md 참조. 주아체의 라이선스는 Docs/Jua-OFL.txt에 있다.
