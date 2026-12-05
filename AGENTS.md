# PuzleBattleGame - Codex 작업 가이드라인

Unity URP 기반 퍼즐 배틀 게임 프레임워크. 에디터 버전은 [프로젝트 설정](ProjectSettings/ProjectVersion.txt)을 따른다.
모든 에이전트는 작업 전에 [문서 지도](docs/MAP.md)에서 [최상위 게임 사양서](docs/SPEC.md)로 들어가 **전체 흐름 → 담당 영역 → 해당 기능의 상세 사양** 순서로 읽는다. 여러 영역에 걸친 작업은 연결된 각 사양서의 관련 절에서 확정 규칙과 미정 항목을 확인한 뒤 진행한다.

기능별 구현 파일은 [docs/MAP.md](docs/MAP.md)의 작업별 빠른 경로와 각 영역 문서의 **콘텐츠와 C# 매핑** 표에서 확인한다. C# 파일 추가·이동·책임 변경 시 해당 매핑도 함께 갱신한다.

---

## Codex 작업 원칙

- 작업 전 `Assets/06_Markdown/MAP.md`와 변경 대상 영역 문서를 읽고, 기존 구조와 패턴을 우선 따른다.
- 사용자 변경사항을 되돌리지 않는다. 작업 중 발견한 unrelated 변경은 그대로 둔다.
- `.meta`, 자동 생성 파일(`*Generated.cs`), 외부 DLL(`Plugins/*.dll`)은 요청 없이는 수정하지 않는다.
- 구현 후 가능한 범위에서 Unity 컴파일/테스트 또는 관련 정적 확인을 수행하고, 실행하지 못한 검증은 보고한다.
- 스테이징·커밋·푸시는 사용자가 요청한 범위에서 수행한다.
- 파일 검색은 `rg`/`rg --files`를 우선 사용한다.
- 이 프로젝트에서 쓸 Codex 스킬은 저장소의 `.agents/skills/<스킬명>/`에 두고, `SKILL.md`와 실행에 필요한 템플릿을 함께 버전 관리한다.
- 작업 규모에 따라 단독 진행 또는 팀 에이전트 진행을 선택한다. 상세는 `Assets/06_Markdown/07_Agents/AGENT_TEAM.md` 참고.

### 이미지 생성과 시안 선택

- 프로젝트용 이미지를 생성하거나 다시 생성할 때는 먼저 [아트 스타일](docs/ART-STYLE.md)의 해당 화면·에셋 절을 읽는다. 문서에서 연결한 최신 프로젝트 원본을 직접 열어 확인하고 이미지 생성 도구에 레퍼런스로 첨부한다. 로비 배경은 실제 로비 아이콘과 전장 유닛 원화를 함께 사용한다.
- 각 시안의 생성 프롬프트에 확인한 색·형태·광원과 실제 표시 크기·구도를 반영한다. 사용자 레퍼런스와 요청 용도를 유지하며 서로 다른 시안을 **최소 5개** 제작한다. 생성 후에는 대상 화면 크기에서 원본과 대조한다. 로비 배경은 800×1422 화면에서 아이콘과 유닛을 겹쳐 가독성과 좌우 통로를 확인한다.
- 같은 대상을 비교할 수 있도록 용도와 핵심 요소를 유지하고, 색감·형태·재질·구도 등에서 차이가 보이게 한다. 모든 시안이 완성되면 [시안 보여주기 스킬](.agents/skills/present-design-options/SKILL.md)로 **실제 이미지와 시안 폴더를 열고 사용자의 선택을 기다린다**.
- 사용자가 고른 뒤에는 그 시안을 기준으로 요청 범위 안에서 최종 제작과 적용을 진행한다. 사용자가 앞서 보여 준 시안을 직접 지목하면 그 응답을 선택으로 인정한다.

---

## 문서와 코드 동기화 (매 작업 필수)

- 작업 시작 시 [docs/MAP.md](docs/MAP.md)와 대상 영역 문서의 **콘텐츠와 C# 매핑**을 확인한다.
- 매 작업 완료 전, 이번 작업에서 변경한 코드와 문서를 대조하여 매핑과 설명의 갱신 필요 여부를 반드시 점검한다. 커밋 요청이 없어도 수행한다.
- C# 파일 추가·삭제·이동·이름 변경, 주요 타입/메서드 변경, 기능 책임·동작·데이터 구조 변경으로 문서가 달라져야 하면 **같은 작업 안에서** 담당 영역의 매핑 표와 관련 본문을 함께 갱신한다. 삭제된 파일/심볼 참조는 제거하거나 대체한다.
- 기능의 시작 파일이나 문서 구성이 달라지면 `docs/MAP.md`의 빠른 경로와 `docs/README.md` 등 영향을 받는 진입 링크도 갱신한다.
- 수정한 링크의 대상 파일, 문서 앵커, 표에 기재한 타입/메서드가 실제로 존재하고 설명이 구현과 일치하는지 확인한다. 다른 작업의 변경사항은 되돌리지 않는다.
- 문서에 영향이 없는 변경은 불필요하게 문서를 수정하지 않는다. 완료 보고에는 문서 반영 결과 또는 갱신 불필요 사유와 검증하지 못한 항목을 짧게 남긴다.

---

## Markdown 문서 관리

- 사양은 [최상위 게임 사양서](docs/SPEC.md) → 영역 사양서 → 기능별 상세 사양서 순서로 작성한다. 먼저 상위 문서에 플레이 목표와 결과를 적고, 세부 규칙·수치·예외는 담당 하위 문서에 한 번만 적는다. 상위 문서에서 하위 문서를 연결하고 하위 문서 첫머리에 상위 문서 링크를 둔다.
- 실제로 연결된 동작과 코드 근거는 [구현 현황](docs/IMPLEMENTATION.md)에 갱신한다. 기술 문서에서는 해당 사양서 원문을 링크한다.
- 사양과 구현 현황은 Markdown으로 관리한다. 문서용 PNG는 [스타일 가이드](docs/ART-STYLE.md)의 시각 자료로 보관하며, 적용 아이콘은 PNG 모음과 게임 원본 경로를 함께 연결한다.
- 사양서가 빈 줄과 코드 블록을 포함해 **200줄 이상**이면 같은 작업에서 주제별 상세 사양서로 분리한다. 원문에는 핵심 규칙과 상세 링크를 남기고 옮긴 절을 가리키던 링크도 갱신한다. 상위·하위 사양서 각각 199줄 이하인지 확인한다.
- 그 밖의 프로젝트 Markdown 문서는 빈 줄과 코드 블록을 포함해 파일당 200줄 이하로 유지한다. 초과하면 중복을 줄이거나 주제별로 분리해 연결한다.

## Git 커밋과 푸시

- 커밋 검증 요청에는 [review-commit 스킬](.agents/skills/review-commit/SKILL.md)을 사용한다.
- 커밋 제목은 대표 이모지 하나와 공백 한 칸으로 시작하고, 변경 대상과 결과를 한글로 적어 의도가 드러나게 한다. 본문이 필요하면 변경 이유와 검증 결과를 한글로 적는다.
- ✨ 신규 기능 · 🔧 기존 기능 수정 · 🐛 버그 수정 · ♻️ 리팩토링 · 🔥 삭제 · 📝 문서 · ✅ 테스트 · ⚙️ 빌드 및 설정
- 한 커밋에는 목적이 같은 변경을 묶고, 여러 유형이 섞이면 주된 목적의 이모지를 고른다.
- 예시 — `🐛 리플레이 일시 정지 중 콤보 시간이 흐르는 오류 수정`

## 코딩 규칙

### 파일 및 인코딩
- 새 C# 소스 파일은 **UTF-8 (BOM 포함)** 형식.
- 코드 내 모든 설명 및 주석은 **한글**로 작성.
- 모든 클래스와 함수(생성자·메서드·지역 함수 포함)에 한글 XML 주석(`///`)을 작성한다. 클래스의 책임은 4줄 이하, 함수의 동작은 2줄 이하로 설명한다. 선언 위의 XML 주석 전체를 센다.
- 함수 설명에는 매개변수의 의미를 함께 담는다. 예시 — `/// <summary><paramref name="pos"/> 위치의 블럭을 제거한다.</summary>`
- 복잡한 로직이나 데이터 구조를 수정할 때는 의도를 명확히 설명하는 주석을 추가.

### 명명 규칙
| 대상 | 규칙 | 예시 |
|------|------|------|
| 클래스/메서드/공개 필드/구조체/열거형 | `PascalCase` | `PuzzleGameController` |
| 인터페이스 | `I` + `PascalCase` | `IPuzzleBoard` |
| 비공개 필드 | `_camelCase` | `_board`, `_frameCount` |
| 지역 변수/매개변수 | `camelCase` | `targetPos`, `stageData` |

### 코드 스타일
- 주니어 개발자가 위에서 아래로 읽으며 흐름을 따라갈 수 있게 작성한다. 변수와 함수는 역할이 드러나는 이름을 쓰고, 복잡한 조건은 의미 있는 이름의 변수로 분리한다.
- 중첩 삼항식과 긴 메서드 체인은 간단한 조건문과 중간 변수로 풀어 쓴다.
- **Allman 스타일**: 모든 제어문은 단 한 줄이어도 반드시 중괄호 `{}` 사용, 중괄호는 새 줄에서 시작.
```csharp
if (condition)
{
    DoSomething();
}
```
- 스타일 교정 시 기존 실행 로직/메서드 호출/조건문 결과를 변경하지 않는다.

### 명시적인 변수 타입

- 지역 변수는 `var` 대신 실제 타입을 명시한다. `foreach` 변수와 `out var` 선언에도 동일하게 적용한다.
- 예: `var cell = GetCell(pos);` 대신 `PuzzleCell cell = GetCell(pos);`로 작성한다.
- 기존 코드 수정 시 추론되던 타입과 동일한 타입을 사용하여 오버로드 선택, 값 복사 및 실행 동작을 유지한다.

### 람다 및 null 처리

- 람다는 **본문이 3줄 이하인 경우에만 허용**한다. 그보다 길면 이름 있는 메서드 또는 지역 함수로 분리한다.
- 본문 줄 수는 중괄호만 있는 줄, 빈 줄, 주석만 있는 줄을 제외한 코드 줄로 센다. 여러 문장을 한 줄에 합쳐 기준을 맞추지 않는다.
- 단순 반환 메서드·프로퍼티와 단순 필드 접근자는 `=>` 식 본문으로 간결하게 작성한다. 식 본문은 람다와 구분하며, 분기·null 검사·여러 처리 단계가 필요하면 일반 블록을 유지한다.
- `??`, `?.` 사용은 지양하고 명시적인 null 검사와 `if`문으로 작성한다.
- 변경 시 기존 null 처리, 평가 순서, 콜백의 호출 시점과 캡처 변수의 수명을 유지한다.

### 에셋 및 리소스
- 데이터 에셋(스프라이트·TextAsset 등)은 **Addressables**, **프리팹은 `Resources`**로 관리.
- 에셋 로드 시 반드시 `AssetManager.cs` 경유. 직접 `Addressables.LoadAssetAsync` / `Resources.Load` 호출 금지.
  - 데이터: `LoadAsset<T>` / `LoadAssetAsync<T>` (Addressables 소스는 `Assets/04_Resources/`)
  - 프리팹: `LoadResource<T>` / `LoadGameObjectFromResources(Async)` (실물은 `Assets/Resources/Prefab/` 하위, Addressable 중복 등록 금지)
- `Assets/Resources/` 폴더 구조는 **에셋 타입별**로 분리: `Prefab/`, `Texture/`, `Animation/`(+`Font/`, `Stage/`).
  - **Addressable에 등록되지 않은(직접 참조로 빌드에 포함되는) 텍스처는 `Resources/Texture/`** 하위에 배치. Addressable 텍스처는 `04_Resources/`에 유지.
- 인게임 시각 요소는 **`Ingame` Sorting Layer**에서 렌더링.

### 디버깅
- 씬 뷰/GUI 디버그 정보는 **실제 뷰 객체(View Object) 상태**를 우선 반영.
- 씬 이동/데이터 로드 실패 시 명확한 에러 로그를 남긴다.

---

## 아키텍처 개요

MVC 엄격 분리, 데이터 기반 생성, 결정론적 리플레이, 인터페이스 기반 확장.
상세는 `ARCHITECTURE.md` 참고.

---

## 주의사항 (Known Pitfalls)

### 데이터 타입 (struct vs class)
- JSON 직렬화 데이터 중 **struct**: `RuleData`, `ObjectiveData`, `InputRecord`, `InputEndRecord`, `GridPos`
- JSON 직렬화 데이터 중 **class**: `GameSpec`, `GameRuleContainer`, `BlockData`, `StageData`, `CellData`, `ReplayData`
- struct는 `== null` 비교 불가. 파싱 실패 시 기본값(zero)이 들어가므로, class 컨테이너의 null 체크로 파싱 실패를 감지.
- 실제 사례: `StageInjection`에서 `ruleContainer.rule == null` 비교 시 CS0019 컴파일 에러 발생.

### Model 레이어 로깅
- `PuzzleCore/Module/` 하위 클래스는 `UnityEngine` 종속성 금지이므로 `Debug.LogError` 사용 불가.
- 대신 `Action<string> OnLog` 델리게이트 + `Log()` 메서드로 외부에 로그 전달.

### 정렬 안정성
- `List.Sort()`는 **불안정 정렬**. 동일 키 요소의 상대 순서 보장 안 됨.
- 삽입 순서 의존 로직은 **처리 순서 분리** 또는 **명시적 타이브레이커** 필요.
- 사례: `FetchActions()` 정렬 시 Fall/CreateAndFall 순서 뒤바뀜 → `ExecuteBatchMovement` 루프 분리로 해결.

### 뷰 액션 처리 순서
- `ExecuteBatchMovement`는 Move/Fall → CreateAndFall 순서 분리 필수. 상세: `docs/INGAME-VIEW-AND-BATTLE.md` "ExecuteBatchMovement 처리 순서 규칙".

### 기믹 컴포지션 / 연출 책임 분리
- 블럭은 단일 `Block` 클래스 + 기믹 부착(`IGimmick`) 구조. `BaseBlock`/`NormalBlock`/`BombBlock` 서브클래스는 폐기됨 — 새 행동은 상속이 아니라 기믹으로 추가.
- 조작 가능 여부(스왑/링크/터치)는 데이터(`inputType` 플래그)로 보드에서 게이팅. 블럭/기믹에 `return true` 하드코딩 금지.
- **기믹/`Block`은 `frame`/`orderIndex`(연출 데이터)를 다루지 않는다.** 파괴 큐 등록은 `GimmickUtil.DestroyBlock` → `board.AddView`가 담당하며, frame 스탬프/order 부여는 `AddView`의 책임.
- 파괴 연쇄는 `destroyed.FireDestroyed(board, pos)` → 부착 기믹 `OnDestroyed` 경로로만 발화. `GimmickUtil.DestroyBlock`은 빈 칸/막힘·잠금 셀에서 종료하므로 무한 연쇄가 방지됨.
- `inputType`/`gimmickIds`는 JSON 문자열 목록 → `Enum.TryParse`로 enum 변환. 새 값은 `GimmickType` enum + `GimmickFactory` 분기를 함께 갱신. 상세: `docs/INGAME.md`, `docs/DATA.md`.

### 결정론 (Model 레이어)
- `UnityEngine.Random` / `System.Random` / `Time.deltaTime` / `DateTime.Now` / Dictionary 순회 의존 금지.
- 랜덤은 `PuzzleRandom`(시드 주입), 시간은 논리 프레임. 상세: `ARCHITECTURE.md` §5.

### 최적화 체크리스트
- LINQ 제거 시: 정렬 안정성, 지연 평가(Lazy Evaluation) 차이 확인.
- 컬렉션 재사용 시: 반환 참조의 외부 보관 여부 확인 (예: `_connectedBuffer`).
- 코루틴 전달 리스트: yield 중 외부 변경 여부 확인.
- Dictionary foreach 대신 List 기반 병렬 인덱스 (Enumerator GC 방지).
- `using System.Linq` 제거 후 `.Last()`, `.Any()`, `.Where()` 잔존 확인.

### FetchActions() 리스트 스왑 패턴
- 내부 `_views` 리스트를 **참조 스왑** 방식으로 반환 (`var res = _views; _views = new List<>(); return res;`).
- 반환된 리스트는 호출자 소유, 다음 호출/코루틴 yield 중 안전.

### ExecuteBatchMovement 리스트 기반 매핑
- Dictionary 대신 `_batchActions`/`_batchViews` 병렬 인덱스 리스트 사용 (GC 할당 방지, 삽입 순서 보장).

### Pool/Addressable 생명주기
- `PoolManager`는 `DontDestroyOnLoad`로 씬 전환 후에도 유지.
- `AssetManager.ReleaseAll()`은 `MarkPersistent()` 되지 않은 에셋 해제.
- 풀 인스턴스가 해제된 에셋을 참조할 수 있으므로 씬 전환 전후 상태 주의.

---

## 작업별 참고 문서

| 작업 | 문서 |
|------|------|
| **문서 네비게이션** | **`docs/MAP.md`** |
| **커밋 전 코드 리뷰** | **`docs/CONVENTIONS.md`** |
| 아키텍처/게임 흐름/폴더 구조 | `docs/ARCHITECTURE.md` |
| 인게임 퍼즐 (보드, 블럭, 매칭, 뷰, 애니메이션, 리플레이) | `docs/INGAME.md` |
| 데이터/설정 (JSON, GameSpec, 추가 방법, ReplayData) | `docs/DATA.md` |
| UI/팝업/탭 (도메인 시스템, UIButton) | `docs/UI.md` |
| 씬/매니저/인프라 (씬 전환, AssetManager, Pool) | `docs/SCENE.md` |
| 서버 통신/API/공유 DTO/네트워크 레이어 | `docs/SERVER.md` |
| 변경 이력 | `docs/CHANGELOG.md` |
