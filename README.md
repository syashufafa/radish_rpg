# 무의 모험 — 초록 숲의 심장

Windows용 한국어 싱글 액션 RPG. 이 저장소에는 Unity 프로젝트 소스가 들어 있다. Unity Hub에서 복제한 폴더를 Unity 6000.7.0f1로 열고 `Assets/Garden.unity` 씬에서 Play를 누르면 된다.

Windows 빌드 후에는 `Builds/Windows/Radish.exe`를 실행한다. 배포 파일을 옮길 때는 EXE와 나머지 폴더를 함께 복사해야 한다. 저장 파일은 Windows 기준 %USERPROFILE%\AppData\LocalLow\SproutGarden\Radish\garden.json이다. 저장 중단 대비 임시 파일과 이전 저장본 .bak을 사용한다.

## 첫 모험

1. 모험 시작을 누르고 보리 옆에서 F를 눌러 의뢰를 받는다. 동쪽으로 가면 말랑콩이 따라온다. 무는 가까이 있는 친구에게 자동으로 잎날을 날린다. 위험한 빨간 영역은 뛰어서 빠져나온다.
2. I로 첫 지팡이를 장착한다. B로 친구 수첩을 열어 달랜 친구를 선택하면 함께 다닌다. 동행은 외형 효과다.
3. 길을 잃은 나비는 가까이 가면 따라온다. 서쪽 보리에게 데려다주자. 황금 가시를 달래고 파란 나비 표시를 따라가 꽃밭에 머문다. 꽃밭 밖으로 나갔다가 다시 들어와도 채운 시간은 유지된다.
4. 동쪽의 모루를 깨우자. 푸른 방패가 생기면 꽃밭으로 가서 방패를 풀어야 한다. 악몽이 사라지면 보리에게 돌아가 보상을 받고 M으로 다음 지역을 선택한다. 마을로 이동하면 체력과 마나가 회복된다.

| 기능 | PC |
| --- | --- |
| 이동 | WASD / 방향키 |
| 자동 공격 | 근처에 있는 적을 향해 자동 발동 |
| 회피 | Space |
| 소용돌이, 파동 | Q, E (레벨 3 해금) |
| 물약, 대화와 채집 | 1, F |
| 가방, 친구 수첩, 지도 | I, B, M |
| 일시정지와 설정 | Esc 또는 오른쪽 위 II |
| 메뉴 선택 | 마우스 클릭 |

설정에서 터치 조작을 켜면 왼쪽 스틱을 마우스로도 쓸 수 있다. 모바일에서는 오른쪽 아래 행동 버튼과 화면 하단 상호작용 버튼을 사용한다. 효과음, 화면 흔들기, 30 / 60프레임 전환을 지원한다. 배경음악은 없다.

## 개발

Unity 프로젝트는 URP 2D, UI Canvas, Input System과 Tilemap을 사용한다. 씬의 GardenGame이 월드와 UI를 준비한다. 설정을 재생성하려면 Radish > Prepare 메뉴를 사용한다.

- Assets/Resources/Book.asset에서 지역, 대사, 스킬 비용, 공격 속도, 쿨타임 등 기본값을 조절한다.
- Assets/Scripts/Field.cs가 전투와 이동, Ritual.cs가 나비와 소원꽃, Almanac.cs가 정의와 저장을 담당한다.
- GardenArt.cs는 스프라이트와 화면 연출, Pages.cs와 Paper.cs는 HUD와 메뉴, GardenGame.cs는 입력과 게임 진행을 담당한다.
- 스프라이트 및 배경은 Assets/Resources/Art에 있다. 그림 생성 기록은 Docs/Art.md 및 Docs/ArtExpansion.md를 참고한다. 원본 참고 자료와 로컬 테스트 출력은 저장소에서 제외한다.
- Tests는 Unity Test Runner에서 EditMode와 PlayMode로 실행한다. Windows 빌드는 에디터 종료 후 프로젝트 루트의 PowerShell에서 아래 명령을 실행한다.

~~~powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe' -batchmode -nographics -projectPath $PWD.Path -executeMethod BuildGarden.Windows -quit -logFile windows.log
~~~

실행 옵션과 결과는 Docs/QA.md 참조. 주아체의 라이선스는 Docs/Jua-OFL.txt에 있다.
