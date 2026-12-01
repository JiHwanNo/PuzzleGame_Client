# 구현 현황

[프로젝트 문서](README.md) / 구현 현황 · [대응하는 게임 사양서](SPEC.md)

아래 상태는 현재 클라이언트 작업본의 실행 경로를 기준으로 한다. **구현**은 해당 동작이 게임 코드에 연결된 경우, **부분 구현**은 항목 중 일부만 연결된 경우, **기획**은 사양이나 제안이 있는 단계다.

## 게임 플로우

| 기능 | 상태 | 코드에서 확인할 수 있는 범위 |
|---|---|---|
| 타이틀·로딩·로비 전환 | 구현 | 타이틀 연출이 끝나면 로비 이동을 요청한다. 씬을 전환할 때 로딩 씬을 띄우고 목적 씬을 비동기로 연다. [TitleMain](../Assets/02_Scripts/Title/TitleMain.cs) · [Main](../Assets/02_Scripts/Manager/Main.cs) |
| 접속 환경과 로비 진입 준비 | 기획 | 계정 조회와 개별 에셋 로드 경로는 있다. 스플래시에서 서버·CDN·일정을 받고 로딩에서 유저 데이터·필수 다운로드·운영 상태를 함께 확인한 뒤 로비를 여는 절차는 후속 작업이다. [게임 플로우 사양서](GAME-FLOW.md) · [서버 연동](SERVER.md) · [씬과 리소스](SCENE.md) |

## 로비

| 기능 | 상태 | 코드에서 확인할 수 있는 범위 |
|---|---|---|
| 로비 탭·재화·프로필 | 부분 구현 | 상점·인벤토리·메인·옵션, 라이프·골드·잼 표시와 닉네임 프로필이 연결돼 있다. 미확정 탭은 예비 화면이며 리그 티어는 기획 단계다. [LobbyNavigation](../Assets/02_Scripts/Lobby/LobbyNavigation.cs) |
| 방어 전투와 배치 | 구현 | 방패 또는 인벤토리 상세에서 배치를 열면 하단 탭이 전체 너비 카드 스크롤로 바뀌고 전장은 정사각형 셀 10행이 보이도록 확대된다. 전장을 좌우로 밀어 20열을 탐색하고 탭으로 배치할 수 있다. 완료하면 탭이 돌아온다. 배치한 유닛은 이동하는 적을 공격한다. 스테이지 처치 보상·다음 스테이지 판정·저장 복구 경로가 있다. [방어 보드](../Assets/02_Scripts/Lobby/LobbyDefenseBoard.cs) · [전장 표시와 저장](../Assets/02_Scripts/Lobby/LobbyDefenseView.cs) |
| 라이프와 퍼즐 진입 | 구현 | 라이프 회복 시각을 저장하고 로비에서 진입 준비에 성공하면 한 개를 차감한다. 결과 화면에서 재도전할 때는 추가 차감 없이 게임 씬을 다시 연다. [PlayerLives](../Assets/02_Scripts/Lobby/PlayerLives.cs) · [LobbyMain](../Assets/02_Scripts/Lobby/LobbyMain.cs) · [경기 재도전](../Assets/02_Scripts/PuzzleCore/Controller/PuzzleGameController.cs) |
| 웨이브 진행·실패 시점 | 부분 구현 | 현재 보드는 적 처치 때마다 5골드를 지급하고, 전체 편성이 소진되고 남은 적이 없어지면 탈출 수로 성패를 판정한다. 웨이브별 진행과 첫 적의 출구 도달 즉시 실패는 후속 구현 대상이다. [방어 보드](../Assets/02_Scripts/Lobby/LobbyDefenseBoard.cs) |
| 자리 비움 수익 및 사이드 스테이지 해금 보상 | 기획 | 로비 밖에서는 방어 전투 시간이 멈춘다. 최고 클리어 스테이지를 기준으로 복귀 시 방치 골드를 정산하는 기능과 사이드 스테이지 별 보상·해금은 설계 항목이다. [자리 비움](LOBBY-DEFENSE.md#5-자리-비움과-복귀) · [해금과 재화 초기안](LOBBY-DEFENSE.md#사이드-퍼즐-해금과-재화에-관한-초기안) |

## 인게임

| 기능 | 상태 | 코드에서 확인할 수 있는 범위 |
|---|---|---|
| 퍼즐과 대전 시간 | 구현 | 링크·3매치·탭 매치 입력을 보드가 처리한다. 개별 퍼즐 스테이지에는 목표와 제한 시간을, 배틀에는 90초 제한을 적용한다. [보드별 C# 매핑](INGAME.md#콘텐츠와-c-매핑) · [GameSpec](../Assets/02_Scripts/PuzzleCore/Module/GameSpec.cs) |
| 득점·피버·피벗 | 구현 | 파괴 점수·콤보·피버를 계산한다. 배틀에서는 보드마다 300점 충전 시 피벗이 발동한다. 활성 중 빠른 연속 매칭으로 게이지의 15%p를 회복한다. [ObjectiveManager](../Assets/02_Scripts/PuzzleCore/Module/ObjectiveManager.cs) · [피벗 구현](INGAME-VIEW-AND-BATTLE.md#대전-전용-피벗-모드) |
| 리플레이 상대·승패 | 구현 | 로컬 완주 기록을 골라 같은 시드로 재생한다. 기록이 없으면 첫 기록 도전으로 진입한다. 결과 화면에서 승패·무승부를 표시하고 저장·재도전·로비 복귀를 처리한다. [LobbyMain](../Assets/02_Scripts/Lobby/LobbyMain.cs) · [경기 종료 처리](../Assets/02_Scripts/PuzzleCore/Controller/PuzzleGameController.cs) · [상대 재생](../Assets/02_Scripts/PuzzleCore/Controller/ReplayController.cs) |
| 배틀 방어선 | 기획 | 로비 배치 반영, 매칭·콤보·연쇄에 따른 몬스터 소환과 순환, 카드별 피벗 효과, 85초 소환 종료와 90초 생존 수 감점은 후속 구현 대상이다. [방어선 연동안](INGAME-BATTLE.md#방어선-연동안) |
| 배틀 리그·시즌 정산 | 기획 | 현재는 로컬 한 판의 승패를 표시한다. 3개월 시즌 집계·등급별 정산·이전 성적 기반 재배치는 후속 기능이다. 카드 전용 의상은 시즌 보상 확장 후보다. [리그 규칙](INGAME-BATTLE.md#배틀-리그) · [등급 정산](ITEMS-AND-CURRENCIES.md#시즌-등급-정산) |

## 카드

| 기능 | 상태 | 코드에서 확인할 수 있는 범위 |
|---|---|---|
| 기존 골드 단일 뽑기·개별 능력치·별 | 구현 | 무작위 한 장을 즉시 지급한다. 세 보너스의 합으로 은별 1~3성과 금별 3성을 표시하며 전투는 배치한 장의 합산 능력치를 읽는다. [카드 모델](../Assets/02_Scripts/Lobby/LobbyUnit.cs) · [뽑기와 전투](../Assets/02_Scripts/Lobby/LobbyDefenseBoard.cs) |
| 유닛·시설 분류와 카드별 전투 | 기획 | 현재는 토끼 사수(3칸)와 다른 원거리 캐릭터 5종(2칸)이 사거리 내 적을 먼저 공격한다. 열린 길에서는 나머지 14종 옆을 적이 지나도 이들의 기본 공격이 실행되지 않는다. 이 14종의 접촉 피해는 출구까지 길이 끊겨 일반 적이 길을 막은 유닛을 칠 때만 처리한다. 마비 트랩은 밟을 때 발동한다. 토끼 사수의 미리보기와 전투는 상하좌우 거리 합 3칸을 쓴다. 유닛 후보 20종 전체의 자동 공격, 카드별 셀 모양·공격 간격·특성은 후속 사양이다. [후보별 사거리와 특성](LOBBY-CARDS.md#유닛-카드-후보-20종과-시설-카드) · [현재 전투 판정](../Assets/02_Scripts/Lobby/LobbyDefenseBoard.cs) |
| 상점 도감·인벤토리·카드 상세 | 구현 | 상점은 종류 기본값을, 보유·배치 목록은 합산 능력치와 별을 표시한다. 상세 표에서 기본·보너스·합계를 비교한다. [상점](../Assets/02_Scripts/Lobby/LobbyNavigation.cs) · [카드 상세](../Assets/02_Scripts/Lobby/LobbyNavigation.Inventory.cs) |
| 상점 1·5·10팩 개봉 | 기획 | 뒷면 후보 다섯 장 중 한 장 선택, 묶음 자동 선택과 결과 모음, 3성 반짝이·4성 강조 연출은 후속 구현 대상이다. [상점 개봉 사양](LOBBY-CARDS.md#상점-카드-팩-개봉) |
| 분해·모래 강화·합성 | 기획 | 카드 종류별 전용 모래, 모든 카드에 대체 사용할 황금 별의 모래, 별 등급별 강화 상한과 합성 계승은 후속 기능이다. [모래 강화](LOBBY-CARDS.md#별의-모래와-능력치-강화) · [능력치 계승](LOBBY-CARDS.md#합성을-통한-능력치-계승) |

## 구현 참고 문서

| 확인할 내용 | 문서 |
|---|---|
| 코드 구조와 실행 진입점 | [작업별 코드 지도](MAP.md#작업별-빠른-경로) · [아키텍처](ARCHITECTURE.md) · [씬과 리소스](SCENE.md) |
| 보드·연출·저장 | [인게임 모델](INGAME.md) · [뷰와 리플레이](INGAME-VIEW-AND-BATTLE.md) · [데이터 구조](DATA.md) · [규칙·스테이지 JSON](RULES-AND-STAGES.md) |
| 화면·스타일·서버 | [UI](UI.md) · [스타일 가이드와 PNG 원본](ART-STYLE.md) · [서버 연동](SERVER.md) |
| 개발 도구와 기록 | [Unity 프로젝트 기술 문서](../Assets/06_Markdown/README.md) · [변경 이력](CHANGELOG.md) |
