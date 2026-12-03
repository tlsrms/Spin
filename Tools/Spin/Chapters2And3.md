# 2·3챕터 · 1-5의 고조감과 입력 조합

초반 3곡씩은 유지하고 각 첫 레벨의 종합곡 및 2·3레벨, 총 18곡을 고조되는 댄스 편곡으로 바꿨다. 난이도를 과도하게 올리지 않고 후반의 음악·배치·전개가 신나도록 만드는 것이 목표다. 2챕터는 I와 동시 입력, 3챕터는 홀드와 홀드 중 보조 입력을 익힌다. 각 챕터는 3레벨·12스테이지다.

## 1-5-5에서 가져온 음악적 기준

- GRAVITY DRIVE의 실제 악기·드럼 뱅크를 재사용한다. 기존 기준곡의 파일·채보·저장 ID는 수정하지 않는다.
- 쉬는 구간 → 빌드업과 상승음 → 드럼·베이스가 들어오는 드롭 → 선율의 옥타브 상승 → 마지막 후렴 → 정리의 흐름을 만든다.
- 리듬 베이스, 코드 스탭, 드럼 필, 열린 하이햇, 킥에 반응하는 백킹 감쇄를 후반으로 갈수록 더한다. 펑크·디스코·브레이크·칩 댄스·트랜스·신스 록·앤섬 계열로 리듬과 편성을 구별한다.
- 각 곡의 조성·선율·코드 진행을 유지해 기준곡을 그대로 복제하지 않는다. 각 챕터 마지막 곡은 두 차례 드롭, 브리지, 피크와 마지막 후렴을 거쳐 아웃트로로 끝난다.
- 음악의 강세에 F+J나 J+I를 맞추고, 후렴에서 F↔J 교대와 짧은 8분 응답을 사용한다. J 홀드 중 I 반복은 그대로 유지한다.

## 난이도 상한

기준은 **1-5-5 GRAVITY DRIVE**다. 148 BPM, 곡 전체 평균 약 3.62회/초, 1초 최고 7개다. 새 곡은 BPM·평균·순간 밀도와 홀드 부담을 함께 제한한다.

- 평균 입력 밀도 상한은 기준곡의 85%, 1초 최고는 5개, 2초 최고는 초당 4.5개로 제한한다. 실제 생성된 곡의 평균 최고는 약 2.61회/초다.
- 16분 연타와 겹치는 양손 홀드는 사용하지 않는다. 서로 다른 노트 시각 사이에 최소 반 박을 둔다. 동시 입력은 별도 두 판정으로 센다.
- `difficulty`는 홀드 및 보조 입력 부담을 더한 회귀 검증용 지표다. 수치가 체감 난도를 대신하지 않으며 실제 플레이 평가는 별도로 필요하다.

| 레벨 | BPM | 본편 평균 입력 밀도 | 중점 |
| --- | --- | --- | --- |
| 2-1 DUAL HORIZON | 100–112 | 1.04–1.36회/초 | 100-112 BPM. Read rare I taps, then finish with a brighter first chorus. |
| 2-2 CRIMSON CURRENT | 118–124 | 2.06–2.27회/초 | 118-124 BPM. Hit J+I answers and F+J downbeats as the groove opens up. |
| 2-3 TWIN SIGNAL FINALE | 128–138 | 2.40–2.61회/초 | 128-138 BPM. Trade main-key relays and chord accents through builds, drops and a final reprise. |
| 3-1 FIRST SUSTAIN | 98–110 | 1.02–1.32회/초 | 98-110 BPM. Learn short F/J holds, then carry them into a first upbeat chorus. |
| 3-2 LINKED ORBITS | 116–122 | 1.72–2.13회/초 | 116-122 BPM. Keep J held while I answers, then resolve into main-key chord accents. |
| 3-3 SUSTAINED DAWN | 126–134 | 2.08–2.21회/초 | 126-134 BPM. Ride long J sustains and I responses through a full two-drop finale. |

## 24곡 구성

| 스테이지 | 곡 | BPM | 편곡 | 노트 / F+J / J+I / 홀드 중 I |
| --- | --- | --- | --- | --- |
| 2-1-1 | CYAN ECHO | 100 | piano | 40 / 0 / 0 / 0 |
| 2-1-2 | CRIMSON ANSWER | 102 | bossa | 48 / 0 / 0 / 0 |
| 2-1-3 | PARALLEL STEPS | 104 | chip | 56 / 0 / 0 / 0 |
| 2-1-4 | DUAL HORIZON | 112 | drive_pop | 93 / 0 / 1 / 0 |
| 2-2-1 | RED THREAD | 118 | drive_funk | 107 / 2 / 5 / 0 |
| 2-2-2 | AMBER RELAY | 120 | drive_disco | 99 / 2 / 5 / 0 |
| 2-2-3 | SIGNAL WEAVE | 122 | drive_breaks | 107 / 2 / 5 / 0 |
| 2-2-4 | CRIMSON CURRENT | 124 | drive_anthem | 177 / 3 / 8 / 0 |
| 2-3-1 | RUBY STEPS | 128 | drive_funk | 126 / 2 / 8 / 0 |
| 2-3-2 | SCARLET FLOW | 130 | drive_chip | 127 / 2 / 9 / 0 |
| 2-3-3 | SIGNAL BLOOM | 132 | drive_breaks | 127 / 2 / 7 / 0 |
| 2-3-4 | TWIN SIGNAL FINALE | 138 | drive_anthem | 218 / 4 / 14 / 0 |
| 3-1-1 | FIRST SUSTAIN | 98 | musicbox | 40 / 0 / 0 / 0 |
| 3-1-2 | AMBER SUSTAIN | 100 | guitar | 48 / 0 / 0 / 0 |
| 3-1-3 | ALTERNATING ARCS | 102 | strings | 53 / 0 / 0 / 0 |
| 3-1-4 | HELD HORIZON | 110 | drive_pop | 92 / 0 / 0 / 0 |
| 3-2-1 | LONGER LIGHT | 116 | drive_trance | 106 / 2 / 0 / 12 |
| 3-2-2 | AMBER ANCHOR | 118 | drive_funk | 84 / 2 / 0 / 10 |
| 3-2-3 | ORBIT COMPANION | 120 | drive_rock | 92 / 2 / 0 / 12 |
| 3-2-4 | LINKED ORBITS | 122 | drive_trance | 153 / 3 / 0 / 18 |
| 3-3-1 | WIDE ARC | 126 | drive_rock | 111 / 2 / 0 / 18 |
| 3-3-2 | FULL REVOLUTION | 128 | drive_chip | 110 / 2 / 0 / 18 |
| 3-3-3 | BALANCED ORBIT | 130 | drive_trance | 113 / 2 / 3 / 18 |
| 3-3-4 | SUSTAINED DAWN | 134 | drive_anthem | 190 / 4 / 4 / 30 |

## 판정과 검증

- J+I / F+E 동시 입력은 각각 독립 판정하며 주 키를 전환하지 않는다. J를 유지하면서 I를 누르고 떼어도 홀드가 끊기지 않는다.
- 기존 GUID·저장 ID·정적 선택 객체는 유지하고 선택 화면 설명과 곡에 맞춘 연출 큐만 갱신한다.
- 각 곡의 음악 길이·타격 시작·무음 종료·클리핑·재현성, 채보 전체 클리어, 1-5-5 상한을 검사한다. 조용한 구간 뒤 후렴의 실제 파형 RMS가 최소 1.3배로 증가하는지도 확인한다.

```powershell
python -B Tools/Spin/rework_chapters_two_three.py
python -B Tools/Spin/test_chapter_arrangements.py
python -B Tools/Spin/test_stage_selection_scene.py
pwsh -NoProfile -File Tools/Spin/Test-RhythmJudgement.ps1
```

기존 개별 생성 명령도 같은 데이터를 사용한다. 재생성하면 음악·채보·연출의 수작업 수정분을 덮어쓴다. Unity 실행과 실제 플레이·청취는 별도로 검증해야 한다.
