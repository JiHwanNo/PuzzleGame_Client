# PuzleBattleGame 변경 이력 (Changelog)

최근 변경만 기록. 아키텍처/구조 정보는 각 참고 문서(`INGAME.md`, `DATA.md`, `SCENE.md`, `UI.md`) 참고.

---

## 2026-12-05 — 타이틀에서 첫 로비까지

| 화면 | 이번 작업으로 적용한 동작 |
|---|---|
| 타이틀 | 기존 배경과 중앙의 `NEVER LAND` 텍스트만 사용한다. 검정 배경이 1초 동안 짙은 초록색(`#1A5C2D`)으로 밝아지면서 로고가 나타나고, 완성된 화면을 1초 유지한다. 이때 공용 씬은 실행 플랫폼·앱 버전·빌드 종류를 확인한다. [타이틀 커밋](https://github.com/JiHwanNo/PuzzleGame_Client/commit/07e0b712acf388fd7bda7674df5cb0c9e652c8b1) |
| 로딩 일러스트 | 빌드에 포함한 캐릭터 원화 5종에서 로딩마다 한 장을 고른다. 같은 세션에서는 직전 원화를 제외한다. 장면당 3072×3072 원본 한 장을 사용하며, 접거나 회전해도 그림은 유지된다. 세로에서는 좌우를 같은 폭으로 자르고, 가로에서는 캐릭터 머리 위 여백을 살려 위아래를 자른다. [원화 폴더](../Assets/Resources/Texture/Loading) · [로딩 커밋](https://github.com/JiHwanNo/PuzzleGame_Client/commit/8d8ff0c2ebaeca5063508d835a184a04b379e142) |
| 첫 로비 진입 | 하단 안전 영역에 게이지를 두고 바로 아래에 현재 작업을 표시한다. 이전 화면 정리 → Addressables 카탈로그 확인 → 소비 비용표 → 카드 정보 → 로비 씬 로드·활성화 순서로 진행한다. 데이터 준비에 실패하면 같은 그림과 진행 위치에서 재시도할 수 있다. 같은 세션에서 로비로 돌아올 때는 준비한 데이터 표를 재사용한다. [씬 전환 구현](SCENE.md#씬-전환-mainmovescene) |

**검증 결과.** Windows의 Unity 6000.3.28f1에서 게임 시간 배율이 1일 때와 0일 때 모두 타이틀 첫 프레임이 검정이었고, 초록 로고 화면으로 넘어갈 때 밝은 청록색 점멸이 관찰되지 않았다. 로딩은 2448×1848의 펼친 화면과 1080×2640의 긴 세로 화면을 포함한 해상도 8개에서 같은 텍스처를 유지했다. 무작위 선택 12회에서 연속 중복이 없었다. 로비·퍼즐 진입 모두 게이지 100%와 완료 문구를 확인했고, 카드 데이터 오류를 주입해 재시도 버튼 입력을 확인했다. 모바일 빌드의 첫 프레임과 실기기의 접힘·노치 대응은 후속 검증 대상이다.

**후속 연동.** 현재 타이틀은 로컬 빌드 정보를 확인하고, 로딩은 빌드에 포함된 데이터로 첫 로비를 준비한다. 기존 계정 조회는 로비 상단 바에서 시작한다. 서버·CDN 도입 시 타이틀에서 접속 주소·점검·최소 지원 버전을 확인하고, 로딩에서 계정 정보·유저 설정을 적용하고 로비 필수 이미지를 받도록 사양에 남겼다. [타이틀 환경 설정 사양](GAME-FLOW.md#스플래시) · [계정·콘텐츠 로딩 사양](GAME-FLOW.md#로딩)

## 2026-11-27 — UI 파티클 기본 설정 공유

설치된 ParticleEffectForUGUI 4.14.2의 [기본 설정 에셋](../Assets/ProjectSettings/UIParticleProjectSettings.asset)과 사전 로드 참조를 함께 저장했다. 새 체크아웃에서도 Unity가 같은 GUID로 설정을 찾아 사용한다. 격리된 Unity 6000.3.20f1 프로젝트에서 재임포트해 설정 에셋과 사전 로드 항목이 각각 하나인지 확인했다.

## 2026-11-27 — 로비 전장에서 캐릭터 자동 전투 표시

배치 확정 뒤에는 격자가 숲 공터로 바뀌고 아군이 배치한 흙 발판에서 대기한다. 정찰·병사·호위는 걸어가는 캐릭터로 표시한다. 지나가는 적을 향한 사수의 공격 자세, 투사체, 착탄, 체력 감소와 처치가 모델의 교전 기록에 맞춰 이어진다. [전장 사양](LOBBY-DEFENSE.md#배치-캐릭터와-등불유령) · [자동 공격 화면](art/lobby-field/2026-11-27-combat.jpg)

Unity 6000.3.20f1에서 배치 확정, 적의 보행, 발사 자세와 방향, 화살·마법탄, 체력 감소, 처치·골드 지급, 저장본 복귀를 확인했다. 실제 로비 씬을 1배속으로 녹화하고 720×1280, 24fps의 441프레임을 디코딩했다.

## 2026-11-27 — 로비 전장 축소와 방어 카드 배치 모드

- 전장을 100열에서 20열로 줄였다. 10행 200칸과 입·출구를 한눈에 볼 수 있다. 빈 전장의 최단 경로는 19걸음이다.
- 플레이 오른쪽 카드 아이콘이 배치 모드를 연다. 카드와 셀을 고른 뒤 확정하거나 취소하면 기본 화면으로 돌아간다. 인벤토리에서 고른 카드로 바로 배치할 수도 있다.
- 푸른 숲 배경에 잔디 셀과 흙 셀을 구분했다. 전장 아래 공터에 캐릭터를 크게 표시하고, 배치된 셀을 누르면 해당 캐릭터를 볼 수 있다.
- 기존 저장본에서 새 전장 밖과 출구에 놓인 카드는 인벤토리로 돌리고, 나머지 배치와 스테이지·골드·진행 중인 적을 이어받는다. [세부 사양](LOBBY-DEFENSE.md#3-보드와-배치-규칙)

Unity 6000.3.20f1 플레이 모드에서 마지막 셀 선택, 취소와 확정, 인벤토리 진입, 일반 화면의 캐릭터 선택, 전투 후 무료 이동, 흙·잔디 전환과 스테이지 결과 버튼을 검증했다. 100열 저장본의 카드·적 좌표 변환과 재로딩 시 중복 변환 방지도 확인했다. [기본 로비 화면](art/lobby-field/2026-11-27-field.jpg) · [배치 미리보기 화면](art/lobby-field/2026-11-27-placement.jpg)

검증 로그에는 이전 실행과 같은 공용 씬의 누락 스크립트 경고와 Unity Editor 검색 인덱스 예외가 기록됐다. 로비 조작 검증은 끝까지 통과했다.

## 2026-04-13 — 버그 수정 및 안전성 강화

### Null 안전성
- **LinkPuzzleBoard.Input()**: 링크 경로 마지막 셀 null 체크 + `Log()` 에러 출력
- **StageInjection.MakeGameSpec()**: JSON 파싱 결과 null 검증 (실패 시 `false` 반환)
- **PuzzleGameController.SaveReplay()**: `GetGameSpec()` null 체크
- **ThreeMatchPuzzleBoard.ProcessSwapInput()**: 스왑 대상 블럭 null 시 `Log()` 출력
- **AssetManager.LoadAsset\<T\>()**: 빈 주소 시 `LogError` 출력
- **ReplayStorage.Load()**: 파싱 결과/입력 기록/주소 누락 검증

### 최적화
- **FetchActions()**: 리스트 복사 → 참조 스왑으로 GC 제거 (3개 보드 전체)
- **AssetManager.ReleaseAll()**: LINQ → `_releaseBuffer` 재사용 루프
- **HasEmptyCell()**: `.Any()` → 수동 foreach
- **LinkPuzzleBoard**: `.Last()` → `[Count - 1]` 인덱스 접근
- **ExecuteBatchMovement**: Dictionary → `_batchActions`/`_batchViews` 병렬 리스트
- `using System.Linq` 제거 (LinkPuzzleBoard, ThreeMatchPuzzleBoard, AssetManager)

### 생명주기
- **PuzzleBoardView.OnDestroy()**: `StopAllCoroutines()` 추가

---

## 이전 이력 (요약)

- **인프라**: SharedScene 영구 상주, 씬 전환 파이프라인, 매니저 싱글톤 시스템
- **에셋**: AssetManager (Addressables 래핑, 캐싱, MarkPersistent/ReleaseAll), PoolManager
- **도메인 UI**: DomainManager 팝업/탭 스택, PopupBase/TabBase 생명주기
- **퍼즐 Model**: IPuzzleBoard 3종 (ThreeMatch/Link/TapMatch), 블럭 팩토리, 콤보/피버, 자동 셔플
- **퍼즐 View**: BatchMovement 처리 순서 보장, 애니메이션 (0.075s), LineRenderer 링크 경로
- **리플레이**: InputRecord/InputEndRecord 프레임 기록, ReplayController 축소 배치 재생
- **최적화**: LINQ 전면 제거, FloodFill/FindMatches 버퍼 재사용, ContactFilter2D 캐싱, LineRenderer 변경 감지
- **버그 수정**: ExecuteBatchMovement 블럭 미씽, GetPointerPosition null 크래시, ReplayStorage 모바일 경로, Main.cs 이벤트 릭, StageInjection 반환값 등
