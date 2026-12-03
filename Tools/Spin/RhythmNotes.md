# 4키 입력 구현 기록

현재 규칙은 [고정 궤도와 2챕터 구성](ChapterTwoCampaign.md)을 따른다. F/E는 파란 안쪽 궤도, J/I는 주황색 바깥 궤도다. 플릭·역할 전환·접근 연출은 삭제했고 홀드와 기본 실선 원만 사용한다. 아래 내용은 이전 구현의 기록이다.

## 입력과 색상

| 궤도 | 초기 주 키 | 초기 보조 키 | 색상 |
| --- | --- | --- | --- |
| 안쪽 | F | E | F는 기존 채보 색상 유지(대부분 파랑, 일부 입문곡 아이보리), E는 청록 `(0.12, 0.82, 0.90)` |
| 바깥 | J | I | J는 기존 주황 `(0.95, 0.73, 0.38)`, I는 진홍 `(0.85, 0.08, 0.15)` |

- 네 키 모두 키보드 InputAction의 누름·해제 시간으로 처리한다. 노트 입력에는 마우스나 슬라이드를 사용하지 않는다.
- 기존 키 재설정 기능은 두 키 슬롯으로 확장했다. 주 키 저장 키는 유지하고 보조 슬롯은 `.Secondary`로 구분한다. 역할 교체는 저장된 키 배정을 변경하지 않는다.
- 기존 채보의 `beat`, `lane`, 기본 키와 색상은 그대로 읽는다. 추가 필드가 없으면 주 키 탭이며 E/I와 보조 색상은 기본값을 사용한다.

## 노트와 판정 규칙

- `kind`: `Tap=0`, `Hold=1`, `Flick=2`.
- `keyRole`: `Primary=0`, `Secondary=1`. 실제 입력 키는 해당 궤도의 현재 역할에 따라 결정한다. 플릭 실패 후에도 이후 노트는 실제 상태를 따른다.
- 탭: 지정 역할의 키를 한 번 새로 누른다. 기존 Perfect/Good 구간과 가까운 노트 우선 판정을 유지한다.
- 홀드: `keyRole=Primary`, `durationBeats>0`이며 길이는 Good 판정 구간보다 길어야 한다. 시작을 판정한 뒤 끝 시각까지 유지하면 성공, 도중 해제하면 Miss다. 끝에서 정확히 손을 떼는 별도 판정은 없다.
- 플릭: `keyRole`에 해당하는 첫 키를 기존 판정 구간에 누르고, `flickWindowMs`(기본 120ms) 안에 같은 궤도의 반대 키를 새로 누른다. 같은 시간의 동시 입력, 첫 키 반복, 미리 누른 채 유지한 반대 키는 완성 입력이 아니다. 첫 키는 두 번째 입력 전에 떼어도 된다.
- 플릭의 성공·실패가 확정되면 해당 궤도만 주·보조 역할을 한 번 교환하고 새 주 키 색상으로 궤도를 표시한다. 첫 입력 누락과 두 번째 입력 시간 초과도 Miss 판정과 함께 전환한다. 별도 Flip 동작은 없다. 기본 Primary 플릭을 연속 배치하면 판정 등급과 관계없이 F→E→F, J→I→J가 된다.
- 홀드·플릭의 등급과 타이밍 오차는 첫 입력을 기준으로 한다. 완성 시 노트당 한 번 기존 통계·점수·콤보·기록에 반영한다. Perfect 100점, Good 50점, Miss 0점이다.
- 일시정지 중에는 노래 시간과 진행 중 플릭이 보존된다. 홀드는 재개 후 같은 키를 다시 눌러 이어갈 수 있다. 재개 후 유지하던 키를 먼저 떼어도 재입력 전이면 실패로 처리하지 않는다. 재입력 없이 끝에 도달하면 Miss다.
- 재시작과 트랙 변경 시 주 키는 F/J로 돌아가며 입력·진행 상태와 통계가 초기화된다.
- 홀드는 같은 물리 키의 후속 노트와 겹치지 않도록 검증하며, 반대 키 탭은 홀드 중에도 허용한다. 플릭은 두 키를 모두 점유한다. 홀드 뒤에는 끝 시각 + Good, 플릭 뒤에는 시작 시각 + Good + 플릭 제한시간 + 후속 Good보다 넓은 간격을 둔다. 다른 궤도와의 동시 입력은 지원한다.

## 화면과 책임

- `SpinTrack`: 노트 종류·역할·길이, 키별 색상, 플릭 제한시간과 채보 검증.
- `OrbitKeyState`: 궤도별 주·보조 역할 및 실제 누름 상태.
- `LaneKeyBindings` / `RhythmKeyboardInput`: 키 배정, 키보드 누름·해제와 입력 시간 전달.
- `RhythmJudgement`: 노트 시작·유지·완료·실패. 기존 `RunStatistics`가 점수와 기록을 계속 담당한다.
- `RhythmSession`: 오디오 시계, 입력 시간 변환, 재시작·일시정지·완료.
- `OrbitBoardGraphic`: 키별 노트 색상, 탭 점(첫 슬롯 1개/둘째 슬롯 2개), 홀드 호와 꼬리, 플릭 화살표 및 현재 주 키 궤도 색상.
- 회전 계산은 기존 `SweepGeometry`에 유지했다. 가속·감속·방향 전환 기능은 추가하지 않았다.

## 챕터별 도입

1은하는 F/J 탭만 사용한다. FIRST CONTACT도 기존 20개 F/J 탭으로 유지하며 최대 점수는 2,000점이다.

2챕터에서는 I만 새 키로 도입한다. 이번 수정은 2-1-1 CYAN ECHO에 반영했으며 F 12개·J 22개·I 2개의 탭으로 구성한다. E·홀드·플릭은 등장하지 않는다. 2-1-2 이후 채보는 후속 수정 대상이며 현재 기존 구성이 남아 있다. 자세한 현황은 `Galaxy2Level1.md`에 기록한다.

3챕터에서 홀드, 4챕터에서 J↔I 플릭, 5챕터에서 E와 F↔E 플릭을 도입한다. 인게임에는 키 목록이나 노트 조작 설명을 표시하지 않는다.

## 변경 파일

- `Assets/Scripts/Data/SpinTrack.cs`
- `Assets/Scripts/Gameplay/RhythmTypes.cs`
- `Assets/Scripts/Gameplay/OrbitKeyState.cs` 및 신규 `.meta`
- `Assets/Scripts/Gameplay/RhythmJudgement.cs`
- `Assets/Scripts/Gameplay/RhythmSession.cs`
- `Assets/Scripts/Input/LaneKeyBindings.cs`
- `Assets/Scripts/Input/RhythmKeyboardInput.cs`
- `Assets/Scripts/Rendering/Orbit/OrbitBoardGraphic.cs`
- `Assets/Scripts/UI/Gameplay/RhythmGameView.cs`
- `Assets/Scripts/UI/Gameplay/TimingHistoryPanel.cs`
- `Assets/GameData/Tracks/FirstContact.asset`
- `Tools/Spin/generate_chapter_two.py`
- `Tools/Spin/Test-RhythmJudgement.ps1`
- `Tools/Spin/Test-RhythmKeyboardInput.ps1`
- `Tools/Spin/Test-OrbitNotePresentation.ps1`
- `Tools/Spin/test_rhythm_notes.py`
- `Tools/Spin/RhythmNotes.md`

## 검증 결과

Unity를 실행하지 않고 실제 C# 코드를 가벼운 외부 서비스 대역과 함께 컴파일하여 검사했다.

| 검증 | 결과 |
| --- | --- |
| `pwsh -NoProfile -File Tools/Spin/Test-RhythmJudgement.ps1` | 613개 검사 및 FIRST CONTACT/2은하 레벨 1의 실제 탭 채보 전체 성공 검증 |
| `pwsh -NoProfile -File Tools/Spin/Test-RhythmKeyboardInput.ps1` | 33개 검사 통과 |
| `pwsh -NoProfile -File Tools/Spin/Test-OrbitNotePresentation.ps1` | 도형·색상·표시 수명·키 안내 및 신규 은하 화면 연결 검사 |
| `pwsh -NoProfile -File Tools/Spin/Test-GameplayStatsHud.ps1` | 기존 HUD/피드백 35개 검사 통과 |
| `pwsh -NoProfile -File Tools/Spin/Test-ConquestProgress.ps1` | 기존 점수 기준·기록 호환성 검사 통과 |
| `python -B Tools/Spin/test_rhythm_notes.py` | 2개 테스트 통과. 임시 파일에서 생성 결과의 반복 일치 및 다른 연습곡 보존 확인 |

Unity Editor의 실제 컴파일, 에셋 임포트, 화면 배치, 하드웨어 입력 지연 및 실제 플레이는 확인하지 않았다. 사용자가 2은하 레벨 1의 E/I 탭, 스테이지 순차 해금과 다양한 해상도의 키 안내 배치를 확인해야 한다. 같은 궤도의 홀드와 보조 키 탭은 함께 지원한다. 같은 키의 중복 입력 및 플릭과 겹치는 입력은 허용하지 않는다.


## 동시 입력·홀드 중 보조 입력

J+I와 F+E는 서로 다른 두 탭으로 독립 판정한다. J 홀드 중 I를 반복해 누르고 떼어도 홀드는 유지되며, I Miss는 해당 탭에만 적용된다. 구체적인 현행 구성과 1-5-5 상한은 [2·3챕터 설계](Chapters2And3.md)에 정리했다.
