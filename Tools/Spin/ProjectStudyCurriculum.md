# S.P.I.N. 실제 구현 학습 커리큘럼

작성·파일 확인일: 2026-11-15  
프로젝트: `D:\Unity\S.P.I.N`  
대상: Unity 에디터와 C# 기초를 알고, 바이브 코딩으로 만든 프로토타입의 구조와 동작을 직접 설명하고 수정하려는 개발자.

## 이 문서를 읽는 Work 튜터에게

- 프로젝트의 `AGENTS.md`와 `Tools/Skills/ponytail/SKILL.md`를 따른다. Unity 실행과 Unity 안에서의 검증은 사용자가 한다.
- 아래 8개 단원은 합의된 학습 순서다. 기초 문법 강의보다 현재 프로젝트의 파일·참조·호출 흐름을 교재로 사용한다.
- 이 문서는 전체 소스 분석 완료 보고서가 아니라, 확인한 진입점에 근거한 학습 지도다. 해당 회차를 시작할 때 필요한 메서드와 직접 호출부만 다시 확인한다.
- 한 번에 한 소주제를 다룬다. **짧은 설명 → 사용자의 확인·예측 → 함께 직접 탐색 → 작은 실습·점검 → 사용자의 말로 정리** 순서로 진행하고, 답변을 기다린다.
- 매 회차 코드와 Unity 구성을 함께 연결한다. Scene/Hierarchy, GameObject/Component/Inspector, Prefab·ScriptableObject·직렬화, 실행 흐름, 설계 트레이드오프 중 관련 증거를 기록한다. 사용하지 않는 요소도 근거를 들어 구분한다.
- 사실은 출처 파일과 심벌로 설명한다. 설계의 장단점은 분석임을 밝히고, 작성자의 의도라고 단정하지 않는다. 과거 문서와 현재 코드가 다르면 현재 코드와 현재 연결된 데이터부터 확인한다.
- 파일은 요청과 관련된 범위에서만 읽는다. Assets·Packages·ProjectSettings 전체 탐색, 모든 스크립트 읽기, 불필요한 `.meta` 읽기를 하지 않는다. `.meta`는 필요한 GUID 참조를 해석할 때만 확인한다.
- 학습을 이유로 자동 리팩터링하거나 생성 도구를 실행하지 않는다. 첫 실습은 읽기·예측·기록으로 시작한다. 코드나 에셋 수정 실습은 사용자가 직접 수행할 작은 변경으로 안내한다.
- 다음 대화에서는 아래 진행표를 먼저 확인한다. 사용자 답변이나 에디터 관찰이 없는 항목을 완료 처리하지 않는다.

### 현재 진행 상태

| 항목 | 상태 |
| --- | --- |
| 기존 대화의 8개 주제·학습 방식 인계 | 확인 |
| 주요 폴더·씬·데이터·호출 경로를 통한 초기 매핑 | 파일 기준 확인 |
| Unity 에디터의 현재 열린 씬·Inspector·실제 동작 | 미확인, 사용자 확인 필요 |
| 1단원 1-1: 데이터·진행·판정의 책임 구분 | 시작, 사용자 예측·실습 대기 |
| 1단원의 나머지 소주제와 2~8단원 | 미진행 |

**이어서 시작할 위치:** `1단원 → 첫 회차 1-1`. 먼저 `SpinTrack`, `RhythmSession`, `RhythmJudgement`의 책임을 짧게 설명하고, 사용자의 예측을 받은 다음 `Gameplay Systems`의 실제 구성과 대조한다.

## 파일로 확인한 현재 프로젝트

### 처음부터 구분할 사실

1. [EditorBuildSettings.asset](../../ProjectSettings/EditorBuildSettings.asset)에 활성으로 저장된 씬은 [StageSelect.unity](../../Assets/Scenes/StageSelect.unity), [SpinPrototype.unity](../../Assets/Scenes/SpinPrototype.unity) 두 개다. `SampleScene` 항목은 비활성이다. 현재 에디터의 활성 Build Profile이나 실행 시작 씬은 확인하지 않았다.
2. 타이틀·은하 선택·스테이지 선택은 별도 씬들이 아니다. [SelectionJourney.cs](../../Assets/Scripts/UI/StageSelection/SelectionJourney.cs)의 `Page { Title, Chapters, Stages }`가 선택 씬 내부의 화면 상태를 관리한다. 레벨·곡 탐색은 `StageSelectView`와 `StageSelectionNavigator`에서 이어진다.
3. [StageCatalog.asset](../../Assets/GameData/Catalogs/StageCatalog.asset)은 `Chapter1Galaxy.asset`과 `Chapter3Galaxy.asset`을 참조한다. 후자의 실제 `number`는 **2**, 표시 이름은 **SUSTAINED LIGHT**다. 파일명의 숫자만 보고 현재 챕터를 판단하면 안 된다. 연결은 필요한 `.meta` GUID로 대조했다.
4. 게임플레이 씬의 `RhythmSession.track` 기본 참조는 [NeonOrbit.asset](../../Assets/GameData/Tracks/NeonOrbit.asset)이다. 선택 화면에서 들어오면 `GameplayStageFlow.Start()`가 선택한 트랙을 다시 로드하고 시작한다. 씬을 직접 여는 경우와 선택 화면을 거친 경우를 구분한다.
5. 현재 [RhythmTypes.cs](../../Assets/Scripts/Gameplay/RhythmTypes.cs)의 `NoteKind`는 **Tap, Hold**다. 안쪽 F/E, 바깥 J/I의 고정 궤도를 사용하며, 같은 궤도의 두 키는 해당 궤도 노트의 입력 쌍이다. `SpinTrack.Note.Key`가 입력을 특정 키로 강제한다고 가정하지 않는다.
6. 플릭과 주·보조 역할 전환은 현재 확인한 데이터·입력·판정 경로에 없다. [ChapterTwoCampaign.md](ChapterTwoCampaign.md)는 삭제 사실을 설명하며, [RhythmNotes.md](RhythmNotes.md)는 첫머리 이후가 과거 구현 기록이라고 명시한다. 7단원에서는 이 차이도 배운다.
7. `HitGrade`에는 `Great`가 남아 있지만, 현재 `RhythmJudgement.Grade()`의 성공 판정 출력은 **Perfect 또는 Good**이다. Miss는 만료·홀드 실패 경로에서 발생한다. enum에 있다는 사실과 실제 생성되는 결과를 구분한다.
8. `ScheduledNote`는 일반 C# 객체다. 노트는 [OrbitBoardGraphic.cs](../../Assets/Scripts/Rendering/Orbit/OrbitBoardGraphic.cs)의 `OnPopulateMesh()`에서 그린다. 확인한 두 씬에는 `PrefabInstance` 항목이 없으며, 이 노트 표시 경로에도 노트별 Prefab 생성은 없다. 프로젝트 전체에 Prefab이 없다는 뜻은 아니다.
9. 일부 HUD는 실행 중 코드로 생성된다. 저장된 씬 Hierarchy에 없다고 기능이 없다고 판단하지 않는다. 실제 실행 화면·청음·입력 지연은 아직 검증하지 않았다.

### 폴더와 책임 지도

경로는 프로젝트 루트 기준이다. 아래는 학습에 필요한 폴더만 표시한다.

| 위치 | 현재 확인한 역할 | 대표 진입점 |
| --- | --- | --- |
| `Assets/Scenes` | 선택 화면과 게임플레이 오브젝트·참조 저장 | `StageSelect`, `SpinPrototype` |
| `Assets/Scripts/Data` | 카탈로그·챕터·레벨·곡의 ScriptableObject 정의 | `SpinStageCatalog`, `SpinChapter`, `SpinLevel`, `SpinTrack` |
| `Assets/GameData` | 위 데이터의 실제 `.asset` 인스턴스 | `Catalogs/StageCatalog`, `Levels/Level1`, `Tracks/FirstSignal` |
| `Assets/Scripts/StageSelection` | 선택용 데이터 모델 구성, 탐색 상태, 씬 간 선택 정보 | `StageCatalogBuilder`, `StageSelectionNavigator`, `StageSelectionState` |
| `Assets/Scripts/Gameplay` | 세션·판정·입력 상태·통계·공통 타입·회전 계산·복귀 흐름 | `RhythmSession`, `RhythmJudgement`, `RunStatistics`, `GameplayStageFlow` |
| `Assets/Scripts/Input` | InputAction과 키 배정, 입력 시각 전달 | `RhythmKeyboardInput`, `LaneKeyBindings` |
| `Assets/Scripts/UI` | 선택 화면과 플레이 HUD, 결과 표시 | `SelectionJourney`, `StageSelectView`, `RhythmGameView` |
| `Assets/Scripts/Rendering/Orbit` | 궤도·노트·판정선의 메시 표시와 피드백 | `OrbitBoardGraphic`, `SweepGeometry`를 사용하는 표시 경로 |
| `Assets/Scripts/Progress` | 플레이 기록의 저장·유효성·클리어 기준 | `StageProgressStore`, `StageProgressRecord` |
| `Tools/Spin` | 프로젝트 설명과 콘텐츠 생성·검증 도구의 위치 | 이 문서, `ChapterTwoCampaign.md`; 도구는 이번에 실행하지 않음 |

[Spin.Rhythm.asmdef](../../Assets/Scripts/Spin.Rhythm.asmdef)는 `Unity.InputSystem`, `Unity.ugui`를 참조한다. 이 폴더 구분 자체가 별도 어셈블리 경계를 뜻하지는 않는다. 예를 들어 Data의 `SpinTrack`도 Gameplay에 정의된 `NoteKind`를 사용한다.

### Unity에서 찾아볼 실제 연결

아래는 저장된 씬의 GameObject·컴포넌트와 `fileID`/GUID를 대조한 결과다. 현재 열린 에디터의 상태와 같다고 아직 확인한 것은 아니다. Inspector 표시명은 직렬화 필드명이 보기 좋게 변환되어 나타날 수 있다.

| 씬 / Hierarchy 경로 | 컴포넌트 | 확인할 Inspector 연결 |
| --- | --- | --- |
| `StageSelect / Stage Select Canvas` | `SelectionJourney` | `catalog`, `menuInput`, `title`, `space`, `stages`, `levelMap` |
| 같은 오브젝트 | `StageSelectView` | `catalog` → StageCatalog, `screen`·`content` → Orbital Selection, `previewSource` → Stage Preview Audio |
| 같은 오브젝트 | `TitleScreenView` | `design` → Title and Galaxy Layout 1600x900, `content` → Title Overlay, `menuEvents` → Selection EventSystem |
| `SpinPrototype / Gameplay Systems` | `RhythmSession` | `track` → NeonOrbit, `musicSource` → 자식 Music - DSP scheduled, `cueSource` → 자식 Count-in cues |
| 같은 오브젝트 | `RhythmKeyboardInput` | `session` → 같은 오브젝트의 RhythmSession, `allowRebinding` → 0 |
| 같은 오브젝트 | `GameplayStageFlow` | 같은 `session`·`keyboardInput`, `catalog` → StageCatalog |
| `SpinPrototype / Gameplay Canvas` | `RhythmGameView` | 위 세션·입력, `board`, `centerLabel`, `feedbackLabel` |
| `Gameplay Canvas / Layout - 1440 x 900 / Orbit Board` | `OrbitBoardGraphic` | `Graphic` 기반 표시. `session`은 이 컴포넌트의 직렬화 필드가 아니라 `RhythmGameView.Awake()`의 `board.Initialize(session)`으로 전달됨 |
| 위 Orbit Board 아래 | `Combo and state`, `Hit feedback`의 Text | `RhythmGameView`의 `centerLabel`, `feedbackLabel`이 참조하는 대상 |

`RhythmSession`의 직렬화된 `onTrackCompleted`·`onExitRequested`에는 현재 영구 리스너가 없다. 동작 연결은 `+=`로 구독하는 C# 이벤트도 함께 찾아야 한다. 예를 들어 `GameplayStageFlow.OnEnable()`은 `session.ExitRequested`를 구독한다.

### 핵심 관계도

화살표는 주로 호출·참조 방향이며, 모든 의존성을 담은 그림은 아니다. `RhythmJudgement`와 `RunStatistics`는 Hierarchy에 붙이는 컴포넌트가 아니다.

```mermaid
flowchart LR
    Input[RhythmKeyboardInput] -->|입력 시각 전달| Session[RhythmSession]
    Session -->|노트 판정 요청| Judge[RhythmJudgement]
    Judge -->|결과 집계| Stats[RunStatistics]
    Session -->|곡 데이터 읽기| Track[SpinTrack asset]
    View[RhythmGameView] -->|상태 읽기·이벤트 구독| Session
    View -->|Initialize| Board[OrbitBoardGraphic]
    Board -->|시간·노트 상태 읽기| Session
    Session -->|완료 기록| Store[StageProgressStore]
    Store -->|직렬화 저장| Prefs[PlayerPrefs]
```

## 회차 운영과 기록 방법

한 회차는 보통 15~25분을 기준으로 하되 사용자의 이해 속도에 맞춘다. 한 단원이 여러 회차로 나뉘어도 된다.

1. **설명:** 오늘 답할 질문 하나와 관련 파일 2~3개를 제시한다.
2. **예측:** 코드를 모두 해설하기 전에 사용자가 책임·호출 순서·화면 변화를 예상한다.
3. **직접 탐색:** 파일의 해당 심벌과 Unity 오브젝트를 함께 찾는다. 에디터에서의 조작·실행은 사용자가 한다.
4. **작은 점검:** 메서드 호출 화살표, 시간 계산, Inspector 참조 표, 조건 경계 사례 중 하나를 직접 작성한다.
5. **정리:** 사용자가 자기 말로 설명하고, 확인한 사실과 남은 의문을 분리한다.

회차 기록은 이 문서 마지막에 짧게 추가한다. 첫 회차에 답안을 미리 채우지 않는다.

| 회차 | 사용자의 예측 | 파일·심벌 근거 | Unity에서 확인한 것 | 점검 결과·다음 질문 |
| --- | --- | --- | --- | --- |
| 1-1 | 대기 | 아래 첫 회차 참조 | 대기 | 대기 |

## 1단원. 프로젝트 아키텍처 — 폴더·책임·의존성

**목표:** 기능 하나가 데이터·컴포넌트·일반 C# 객체·화면 사이를 어떻게 통과하는지 설명한다.

- **Script:** [SpinTrack.cs](../../Assets/Scripts/Data/SpinTrack.cs), [RhythmSession.cs](../../Assets/Scripts/Gameplay/RhythmSession.cs), [RhythmJudgement.cs](../../Assets/Scripts/Gameplay/RhythmJudgement.cs)를 먼저 읽는다. 이어 `RhythmKeyboardInput`, `RhythmGameView`, `RunStatistics`로 범위를 넓힌다.
- **Scene/Hierarchy:** `SpinPrototype`의 `Gameplay Systems`와 `Gameplay Canvas`를 찾는다. 두 오브젝트의 역할을 구분한다.
- **GameObject/Component/Inspector:** `Gameplay Systems`의 Session·Input·StageFlow와 Canvas의 View를 연결해 본다. `RhythmJudgement` 컴포넌트를 찾으려 하지 말고 Session의 `new RhythmJudgement()`를 찾는다.
- **Prefab/ScriptableObject/직렬화:** Track은 `.asset`으로 저장된 ScriptableObject, Session은 씬 컴포넌트, Judgement는 코드에서 소유하는 일반 객체다. 노트 Prefab 생성 구조와 실제 메시 표시 구조의 차이를 확인한다.
- **실행 흐름:** 입력 → Session의 시간 변환·호출 → Judgement → Statistics → 이벤트를 구독한 View/Board를 추적한다.
- **설계 분석:** 판정 로직을 컴포넌트 밖에 둔 장점과 Session이 오디오·상태·저장 호출까지 조정하는 비용을 비교한다. 폴더의 분리와 컴파일 의존성의 분리를 구분한다.
- **사용자 예측:** “입력 시각과 노트 시각을 비교해 등급을 고르는 책임은 Track, Session, Judgement 중 어디에 있을까?”
- **작은 실습:** 세 클래스의 `저장하는 것 / 하는 일 / 참조하는 것`을 한 줄씩 적는다. 코드나 씬을 바꾸지 않는다.
- **완료 기준:** Inspector로 연결되는 참조와 코드에서 `new`로 만드는 객체를 각각 한 개 이상 찾아 근거를 설명한다.

### 첫 회차 1-1: 오늘은 이 세 가지부터

처음부터 파일 전체를 읽지 않는다.

| 대상 | 먼저 볼 곳 | 알아낼 것 |
| --- | --- | --- |
| `SpinTrack.cs` | 클래스 선언, `Lane`, `Note`, 직렬화 필드, `TimeAtBeat()` | 곡 설정과 채보를 어디에 저장하는가 |
| `RhythmSession.cs` | 직렬화 필드, `new RhythmJudgement()`, `LoadTrack()`, `JudgeKey()` | 씬·오디오·판정을 누가 연결하는가 |
| `RhythmJudgement.cs` | 클래스 선언, `LoadTrack()`, `PressKey()`, `Grade()` | 입력과 노트의 시간 차이를 누가 평가하는가 |

**짧은 설명:** `SpinTrack`은 곡과 채보의 데이터, `RhythmSession`은 실행 중 음악·시간·상태의 조정자, `RhythmJudgement`는 전달받은 시각으로 노트를 판정하는 객체다. 셋을 같은 “매니저”로 묶어 이해하지 않는 것이 첫 목표다.

**진행 순서:**

1. 위 사용자 예측에 먼저 답한다. 정답보다 책임을 고른 이유가 중요하다.
2. 사용자가 Unity에서 `SpinPrototype`을 열고, Play를 누르기 전에 `Gameplay Systems`를 선택한다.
3. `RhythmSession`의 Track·Music Source·Cue Source와 `RhythmKeyboardInput`의 Session을 찾는다. 실제 보이는 값과 위 연결 표가 일치하는지 기록한다.
4. Track 참조를 따라 `NeonOrbit`의 BPM·Notes·Lanes를 본다. 이 값들이 Session 코드 안의 상수인지 별도 에셋의 값인지 설명한다.
5. 코드에서 `private readonly RhythmJudgement judgement = new RhythmJudgement();`를 찾아, 왜 같은 이름의 컴포넌트가 Inspector에 없는지 설명한다.
6. 아래 표를 채운 뒤 다음 소주제로 넘어간다. 이번 회차에서는 실행·수정을 요구하지 않는다.

| 대상 | 저장하는 것 | 하는 일 | 연결·생성되는 곳 |
| --- | --- | --- | --- |
| SpinTrack | 사용자 작성 | 사용자 작성 | 사용자 작성 |
| RhythmSession | 사용자 작성 | 사용자 작성 | 사용자 작성 |
| RhythmJudgement | 사용자 작성 | 사용자 작성 | 사용자 작성 |

**다음 소주제:** 1-2 입력·표시의 의존 방향 → 1-3 폴더·어셈블리·데이터 경계. 첫 회차 답변 전에 이어서 강의하지 않는다.

## 2단원. 씬 및 게임 흐름 — 타이틀에서 플레이까지

**목표:** 화면 상태 변경과 `SceneManager`를 통한 씬 변경을 분리해 그린다.

- **Script:** [SelectionJourney.cs](../../Assets/Scripts/UI/StageSelection/SelectionJourney.cs)의 `Start/Update/GoTo`, [StageSelectView.cs](../../Assets/Scripts/UI/StageSelection/StageSelectView.cs)의 `OpenChapter/PlaySelected/EnterStage`, [StageSelectionState.cs](../../Assets/Scripts/StageSelection/StageSelectionState.cs), [GameplayStageFlow.cs](../../Assets/Scripts/Gameplay/GameplayStageFlow.cs)의 `Start/ReturnToSelection`을 순서대로 탐색한다. 레벨 안팎 이동은 [StageSelectionNavigator.cs](../../Assets/Scripts/StageSelection/StageSelectionNavigator.cs)를 해당 회차에서 자세히 읽는다.
- **Scene/Hierarchy:** `Stage Select Canvas`, `Title and Galaxy Layout 1600x900/Title Overlay`, `Supercluster and Chapter Galaxies`, `Orbital Selection`을 찾고 플레이 씬과 구분한다.
- **GameObject/Component/Inspector:** Journey의 `title/space/stages/levelMap`, StageSelectView의 `content/screen/previewSource`를 따라간다. 화면이 전환될 때 CanvasGroup과 입력 허용 상태가 어떻게 바뀌는지 확인한다.
- **Prefab/ScriptableObject/직렬화:** `StageCatalog`의 `selectionScene/gameplayScene`과 빌드 씬 목록을 비교한다. 씬 사이에는 `StageSelectionState`로 선택 데이터가 전달되며 카메라·UI 오브젝트를 넘기는 경로와 구분한다.
- **실행 흐름:** `Page.Title → Chapters → Stages → QueuePlay → LoadSceneAsync → ConsumePlay → LoadTrack → StartRun`; 복귀는 `RequestExit → ExitRequested → ReturnToSelection → RequestReturn → 선택 씬 로드`를 추적한다.
- **설계 분석:** 한 씬 안의 화면 상태·애니메이션 관리와 별도 씬의 수명 관리, 정적 선택 상태의 간편함과 초기화 필요성을 비교한다.
- **사용자 예측:** “타이틀에서 은하가 나타날 때와 곡을 시작할 때, 어느 쪽에서 실제 씬 로드가 일어날까?”
- **작은 실습:** 흐름도에 `화면 상태 변경`과 `씬 변경`을 다른 표시로 구분한다. 사용자가 선택 씬에서 직접 이동하며 관찰하고, 자동 검증 결과라고 기록하지 않는다.
- **완료 기준:** 왕복 흐름의 호출부와 데이터 전달 지점을 찾아 설명한다. 씬 직접 실행과 메뉴 경유 실행의 시작 방식 차이를 말할 수 있다.

## 3단원. 게임 초기화 — 데이터와 오브젝트의 준비 순서

**목표:** 저장된 참조, 검증된 런타임 데이터, 실행 중 생성되는 UI를 구분한다.

- **Script:** `RhythmSession.Awake/LoadTrack`, `RhythmKeyboardInput.OnEnable/ReloadBindings`, `RhythmGameView.Awake/OnEnable`, `GameplayStageFlow.Start`, [StageCatalogBuilder.cs](../../Assets/Scripts/StageSelection/StageCatalogBuilder.cs)의 `Build/BuildSystems`를 읽는다.
- **Scene/Hierarchy:** 플레이 씬의 저장된 오브젝트와 실행 후 나타나는 `Gameplay Canvas` 아래 HUD를 비교한다. 실행은 사용자가 직접 한다.
- **GameObject/Component/Inspector:** Session의 두 AudioSource와 Track 참조가 준비되어 있는지, Canvas의 View 참조가 연결되어 있는지 확인한다. 오류 발생 시 `Invalid`로 가는 코드도 읽는다.
- **Prefab/ScriptableObject/직렬화:** Catalog → Chapter → Level → Track의 저장된 에셋 참조를 따라간다. `judgement.LoadTrack()`의 `new ScheduledNote`와 View에서 생성하는 HUD를 구분한다. 이 경로에서 “로드”는 모두 디스크 비동기 로드를 뜻하지 않는다.
- **실행 흐름:** 저장된 실행 순서는 Session `-200`, Input `-100`, View `100`이다. Session Awake의 기본 트랙 준비, Input의 바인딩 준비, View의 Board/HUD 준비, StageFlow Start의 선택 트랙 소비를 나눈다. 모든 객체의 Awake와 OnEnable이 전역적으로 한 덩어리씩 실행된다고 외우지 않는다.
- **설계 분석:** 명시적인 실행 순서와 이벤트 재연결이 주는 예측 가능성, 씬 참조·수명·생성자 사이의 결합 비용을 검토한다.
- **사용자 예측:** “선택한 곡이 넘어와도 Session Awake에서는 왜 기본 트랙을 먼저 읽는가?”
- **작은 실습:** `저장된 에셋 / 런타임 일반 객체 / 런타임 GameObject` 세 칸에 실제 예를 적고 생성·초기화 메서드를 붙인다. 사용자 실행 관찰 전에는 예상 순서로 표시한다.
- **완료 기준:** `LoadTrack()`의 검증 실패 경로와, 선택 트랙이 기존 데이터를 대체하는 지점을 설명한다.

## 4단원. 음악·시간 관리 — BPM, DSP Time, 판정선 회전

**목표:** 음악 재생 시각·판정 시각·시각 효과 시간을 구분한다.

- **Script:** `SpinTrack.SecondsPerBeat/TimeAtBeat/SecondsPerRevolution`, `RhythmSession.RawSongTime/SongTime/ScheduleFrom/TryInputTime`, [SweepGeometry.cs](../../Assets/Scripts/Gameplay/SweepGeometry.cs)의 `AngleDegrees`, `OrbitBoardGraphic.DrawHand`를 읽는다.
- **Scene/Hierarchy:** `Gameplay Systems/Music - DSP scheduled`, `Count-in cues`, `Orbit Board`를 연결한다.
- **GameObject/Component/Inspector:** AudioSource 참조, Track의 BPM·First Beat Offset·Beats Per Revolution·Count In Beats, Session의 타이밍 오프셋 사용 경로를 찾는다.
- **Prefab/ScriptableObject/직렬화:** `FirstSignal.asset`에는 BPM 108, 오프셋 0, 회전당 4박, 카운트인 4박이 저장되어 있다. 장치별 보정은 Track과 별개로 `Spin.TimingOffsetMs` PlayerPrefs에 저장된다. 판정선은 이 경로에서 별도 회전 Prefab의 Transform을 돌리는 방식이 아니다.
- **실행 흐름:** `AudioSettings.dspTime → RawSongTime → 보정된 SongTime → 판정/표시`; 음악은 `PlayScheduled`, 판정선 각도는 SongTime에서 계산한다. 피드백의 `Time.unscaledTime`과 혼동하지 않는다.
- **설계 분석:** 누적 프레임 시간 대신 기준 시각에서 계산하는 장점, 입력 타임스탬프를 DSP 기준으로 옮기는 필요성, 실제 장치의 청음·지연 검증이 여전히 필요한 이유를 다룬다.
- **사용자 예측:** “일시정지 중 판정 오프셋을 바꾸면 재생 진행률도 움직여야 할까?”
- **작은 실습:** FirstSignal의 1박 길이, beat 2 시각, 한 바퀴 시간을 직접 계산하고 코드 식과 비교한다. `PlaybackProgress`가 `RawSongTime`을 읽는 이유를 찾는다.
- **완료 기준:** BPM·오프셋·DSP 기준점의 역할을 구분하고 pause/resume 시 기준점을 다시 잡는 경로를 설명한다. 수치 계산과 청음 검증을 구분한다.

## 5단원. 채보 시스템 — 데이터, 노트 준비와 배치

**목표:** 에셋의 Note가 런타임 노트가 되고 화면에 그려지는 과정을 연결한다.

- **Script:** `SpinTrack.Note/Lane/TryValidate`, `RhythmJudgement.LoadTrack`, `RhythmTypes.ScheduledNote`, `OrbitBoardGraphic.NotePosition/DrawNotes/OnPopulateMesh`를 읽는다.
- **Scene/Hierarchy:** `Orbit Board`를 찾고, 화면의 노트 수만큼 자식 GameObject가 있어야 한다는 가정을 점검한다.
- **GameObject/Component/Inspector:** Track의 Notes 배열에서 beat·lane·key·kind·durationBeats를 실제 값과 대조한다. `Lane` 인덱스와 궤도 반지름을 연결한다.
- **Prefab/ScriptableObject/직렬화:** [StageCatalog.asset](../../Assets/GameData/Catalogs/StageCatalog.asset) → [Chapter1Galaxy.asset](../../Assets/GameData/Chapters/Chapter1Galaxy.asset) → [Level1.asset](../../Assets/GameData/Levels/Level1.asset) → [FirstSignal.asset](../../Assets/GameData/Tracks/FirstSignal.asset)의 첫 트랙 참조를 추적한다. `ScheduledNote` 생성과 개별 노트 Prefab 생성은 다르다. 파일에 생략된 필드는 C# 타입·기본값과 함께 해석한다.
- **실행 흐름:** `beat → TimeAtBeat → ScheduledNote 생성·정렬·lane별 인덱스 → 시간 범위와 상태로 표시 여부 선택 → 메시 정점 생성`을 추적한다.
- **설계 분석:** Inspector 데이터 편집과 생성 도구의 역할, 개별 오브젝트 대신 메시로 그릴 때의 장점과 개별 노트의 에디터 선택·디버깅 비용을 비교한다.
- **사용자 예측:** “런타임 노트는 화면에 보이기 직전에 처음 생성될까, 트랙을 읽을 때 준비될까?”
- **작은 실습:** FirstSignal의 처음 세 노트를 `beat / lane / 초 / 화면 각도 계산 진입점` 표로 옮긴다. 원본 채보를 수정하거나 재생성하지 않는다.
- **완료 기준:** 데이터 검증 실패 예 하나와 화면 표시 범위 밖인 노트의 데이터 상태를 구분해 설명한다.

## 6단원. 입력·판정 — 키 매핑, 타임스탬프, Perfect/Good/Miss

**목표:** 입력 이벤트 한 번이 특정 노트의 판정 결과가 되는 조건을 설명한다.

- **Script:** [LaneKeyBindings.cs](../../Assets/Scripts/Input/LaneKeyBindings.cs)는 해당 회차에 상세 확인한다. [RhythmKeyboardInput.cs](../../Assets/Scripts/Input/RhythmKeyboardInput.cs)의 `RebuildLaneActions`, Session의 `TryInputTime/PressKeyAtInputTime/JudgeKey`, Judgement의 `PressKey/Grade/ExpireNotes/Resolve`를 잇는다.
- **Scene/Hierarchy:** `Gameplay Systems`의 Input → Session 참조와 `Gameplay Canvas`의 판정 피드백 대상을 찾는다.
- **GameObject/Component/Inspector:** 현재 씬의 `allowRebinding`은 꺼져 있다. 안쪽 F/E, 바깥 J/I와 Track의 키 설정을 비교한다. 설치된 Input System과 실제로 코드에서 만드는 InputAction을 구분한다.
- **Prefab/ScriptableObject/직렬화:** FirstSignal에 저장된 Perfect 30ms·Good 50ms를 사용한다. InputAction은 이 입력 코드에서 생성하며, 판정 규칙은 노트 Prefab의 Collider 충돌 여부를 검사하는 경로가 아니다. 키 저장·재배정의 상세 동작은 `LaneKeyBindings`를 읽은 뒤 확정한다.
- **실행 흐름:** `performed/canceled(context.time) → 입력 시각 변환 → 같은 lane의 대기 노트 후보·오차 비교 → 성공 등급 또는 만료 Miss → 결과 이벤트`를 추적한다. 헛입력과 노트 Miss를 동일하게 취급한다고 가정하지 않는다.
- **설계 분석:** 수신 프레임 대신 이벤트 시각을 사용하는 이유, 가장 가까운 후보 탐색과 lane cursor의 역할, 논리 시간 판정과 화면 접촉 표현의 관계를 검토한다.
- **사용자 예측:** “노트 근처에서 다른 궤도 키를 누르거나, 아직 노트가 없을 때 누르면 무엇이 바뀔까?”
- **작은 실습:** FirstSignal의 단독 Tap을 가정하고 +20ms, +40ms, 입력 없이 +60ms까지 경과한 경우를 예측한다. 근거가 `Grade`인지 `ExpireNotes`인지도 구분한다. 경계값과 부동소수점 허용 오차는 다음 점검에서 살핀다.
- **완료 기준:** Perfect/Good의 성공 판정과 Miss 발생 경로를 구분한다. `Great` enum이 남아 있다는 이유로 현재 판정 구간을 만들어 설명하지 않는다.

## 7단원. 특수 기믹 — 홀드와 과거 플릭·주보조 전환의 구분

**목표:** 현재 홀드의 상태·실패·재개를 이해하고, 과거 기능을 현재 동작으로 오인하지 않는다.

- **Script:** `RhythmTypes.NoteKind/NoteState/ScheduledNote`, [OrbitKeyState.cs](../../Assets/Scripts/Gameplay/OrbitKeyState.cs), Judgement의 `activeNotes/PressKey/ReleaseKey/SuspendInputs/ExpireNotes`, `SpinTrack.TryValidate`, Board의 홀드 호 표시를 읽는다.
- **Scene/Hierarchy:** 별도 “Hold Manager”를 가정하지 않는다. 기존 `Gameplay Systems`와 `Orbit Board`의 같은 경로로 추적한다.
- **GameObject/Component/Inspector:** [FirstSustain.asset](../../Assets/GameData/Tracks/FirstSustain.asset)의 `kind: 1`, `durationBeats: 1`인 실제 노트부터 확인한다. 현재 `NoteKind` 열거형과 Inspector를 대조한다.
- **Prefab/ScriptableObject/직렬화:** 홀드는 Note 데이터의 종류·길이와 런타임 `Holding/InputKey/NeedsResumePress` 상태로 표현된다. 한 궤도의 두 키 점유 상태가 독립적이며, 별도 홀드 Prefab을 찾는 대신 호와 꼬리의 메시 표시를 본다.
- **실행 흐름:** `Pending → 누른 키의 Holding → EndTime까지 유지하면 시작 오차로 판정 / 중간 해제하면 Miss`; pause에서는 재입력이 필요해지고, resume 이후 같은 키 재입력을 추적한다. 끝 시각의 처리를 코드 순서대로 읽는다.
- **설계 분석:** 궤도별 두 물리 키 상태를 따로 관리하는 이유와 검증의 점유 구간 계산을 검토한다. “안쪽·바깥 궤도”와 과거의 “같은 궤도 안 주·보조 키 역할 전환”을 구분한다.
- **사용자 예측:** “F로 홀드 중 E를 눌렀다 놓으면 F 홀드가 실패할까? pause 후 키를 다시 누르지 않으면 어떻게 될까?”
- **작은 실습:** 정상 유지 / 조기 해제 / pause 후 재입력 / pause 후 미입력 네 경우의 상태 변화를 적는다. 이어 `RhythmNotes.md` 첫 안내와 현재 enum·판정을 비교해, 플릭·역할 전환을 현재 설명에 넣을 수 없는 근거를 적는다. 삭제된 기능을 학습 명목으로 재구현하지 않는다.
- **완료 기준:** 현재 홀드의 성공·실패 조건을 설명하고, 플릭·주보조 전환의 과거 기록과 현재 확인된 기능을 분리한다. 홀드 중 다른 노트 배치의 허용 조건은 실제 검증 분기를 근거로 답한다.

## 8단원. UI·결과 — 점수, 콤보, 클리어와 기록

**목표:** 한 노트의 결과가 HUD, 최종 결과, 다음 선택 화면의 진행 기록에 반영되는 경로를 설명한다.

- **Script:** [RunStatistics.cs](../../Assets/Scripts/Gameplay/RunStatistics.cs), `RhythmTypes.RhythmScoring/RunResult`, `RhythmSession.Update/GetResult`, `RhythmGameView.RefreshState/ShowJudgement`, [GameplayStatsHud.cs](../../Assets/Scripts/UI/Gameplay/GameplayStatsHud.cs), [StageProgressRecord.cs](../../Assets/Scripts/Progress/StageProgressRecord.cs), [StageProgressStore.cs](../../Assets/Scripts/Progress/StageProgressStore.cs)를 읽는다. 해금 표시의 상세 규칙은 `StageSelectionModel/StageRecordGraphic`을 해당 회차에서 추가 확인한다.
- **Scene/Hierarchy:** 저장된 `Combo and state`, `Hit feedback`과 실행 중 생성되는 `Score and combo`, `Stage progress`를 비교한다. 결과는 현재 플레이 씬의 Finished 상태 UI에서 표시된다.
- **GameObject/Component/Inspector:** View의 `centerLabel/feedbackLabel`, `showTimingDebug/showTimingHistory`를 찾는다. 후자의 일부 값은 씬 YAML에 명시되지 않았을 수 있으므로 코드 기본값과 실제 Inspector를 함께 본다.
- **Prefab/ScriptableObject/직렬화:** Track의 `progressId`, 기록의 `JsonUtility` 직렬화와 `Spin.Conquest.v1.` PlayerPrefs 키를 연결한다. HUD의 `new GameObject` 생성과 씬 저장 참조를 구분한다. 학습 중 기존 기록을 삭제하지 않는다.
- **실행 흐름:** `Resolve → Statistics.Register → Judged → HUD`, 이어 `곡 끝 + 모든 노트 해결 → RecordCompletion → Finished → CLEAR/FAILED → 선택 씬에서 기록 읽기`를 추적한다. 곡이 끝난 것과 클리어 기준 통과는 다르다.
- **설계 분석:** 집계와 표시를 나눈 효과, 코드 생성 HUD의 편집·탐색 비용, 안정적인 progressId와 저장 버전 호환, 저장 실패가 결과 표시를 막지 않도록 한 처리를 검토한다.
- **사용자 예측:** “최대 점수의 정확히 70%이면 CLEAR일까? 최고 기록과 방금 플레이 결과는 같은 데이터일까?”
- **작은 실습:** Perfect 100점·Good 50점·Miss 0점을 근거로 작은 판정 목록의 Score/Combo/MaxCombo를 손으로 계산한다. `StageProgressRecord.IsConquest()`의 `>`를 확인해 70%와 초과를 비교한다. 기존 세이브를 덮는 실습은 하지 않는다.
- **완료 기준:** 곡 종료·클리어·최고 기록 갱신을 분리하고, 재실행 후 유지되는 데이터와 한 런에서만 유지되는 데이터를 근거와 함께 설명한다.

## 검증 범위와 다음에 확인할 것

### 이번에 확인한 것

- 기존 대화의 합의 내용, 프로젝트 작업 규칙, 제한된 관련 폴더의 파일명.
- 저장된 빌드 씬 목록, 두 씬의 주요 오브젝트·컴포넌트·직렬화 참조, 필요한 스크립트·에셋 GUID 연결.
- 핵심 ScriptableObject 정의와 Catalog/Chapter1/Chapter3/Level1 에셋, NeonOrbit·FirstSignal의 설정·초반 노트, FirstSustain의 홀드 필드.
- 핵심 선택 흐름·세션·입력·판정·회전 표시·통계·저장 코드. HUD 생성 진입점과 일부 생성 코드.
- 현재 고정 궤도 문서와 과거 입력 구현 기록의 구분.

### 아직 확인하지 않은 것

- Unity 실행, 현재 열린 씬·Inspector, 실제 화면·애니메이션·입력 반응·청음·장치별 지연.
- 프로젝트 전체 파일·전체 Prefab 유무, 모든 곡의 채보·오디오, 모든 생성기·테스트의 내부와 실행 결과.
- 각 상세 UI·연출·키 저장·해금 모델의 모든 분기. 해당 단원에서 관련 부분만 추가 확인한다.

현재 내용은 **저장된 파일 기준**이다. 실행 중 생성되는 오브젝트와 에디터에 아직 저장하지 않은 변경은 이 조사만으로 확정할 수 없다. 기존 문서의 과거 규칙을 복사하거나 파일명만으로 챕터·기능을 추정하는 것이 이번 학습에서 주의할 핵심 위험이다.

## 다음 Work 대화에서 사용할 시작 문장

> `D:\Unity\S.P.I.N\Tools\Spin\ProjectStudyCurriculum.md`를 읽고 진행표에서 이어서 튜터링해 주세요. 현재 1-1의 사용자 예측과 Unity 확인은 아직 완료되지 않았습니다. 한 번에 한 소주제만 설명하고 제 답을 기다린 뒤, 실제 코드와 Unity 구성을 함께 확인해 주세요. Unity 조작·실행은 제가 하겠습니다.
