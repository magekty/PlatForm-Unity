# DimensionBreaker (차원 탐험가)

**앞을 가로막는 벽과 절벽을 90도로 비틀어 바닥으로 만들고, 가속도를 유지한 채 차원 끝까지 돌파하는 2D 스피드런 게임**

![DimensionBreaker 대표 그림](docs/images/cover.png)

**▶ 저장소:** [GitHub](https://github.com/magekty/PlatForm-Unity/tree/main/Project-P/Docs/%EA%B2%8C%EC%9E%84%EC%9D%B8%ED%8A%B8%EB%A1%9C/JumpGameJam/template)

| 한눈에 보기 | |
| --- | --- |
| 장르 | Action / Platformer (2D 스피드런) |
| 플레이 | PC (Windows · Unity 에디터 실행 / Web 빌드 예정) |
| 한 판 | 약 3~5분 (80개 구간 기준) |
| 인원 · 언어 | 1인 · 한국어 |
| 버전 | v0.3 |
| 만든 도구 | Unity (6000.3.15f1) |
| 태그 | 2d, platformer, speedrun, gravity, rotation, action, singleplayer, prototype, unity |
| 가격 | 무료 |

<!-- ▼▼▼ 스토어 구역 시작 — 여기부터 "스토어 구역 끝"까지 itch.io Description에 붙여 넣습니다 ▼▼▼ -->

## 이런 게임입니다

DimensionBreaker는 뒤틀린 이세계 차원을 달리는 탐험가가 되어 지형 자체를 90도씩 회전시키며 최단 시간 기록을 세우는 2D 스피드런 게임입니다. 앞을 막아서는 수직 벽과 끝없는 절벽을 타이밍에 맞춰 회전시켜 새로운 달리기 길로 바꾸고, 차원 몬스터의 머리를 연속으로 밟아 높은 점수를 노려야 합니다. 속도가 너무 빠르면 벽 충돌과 낙하로 생명을 잃을 수 있어, 가속 유지와 회전 타이밍 사이의 아슬아슬한 판단이 핵심입니다.

빠른 템포의 플랫포머에서 회전 타이밍을 익히며 클리어 기록과 콤보 점수를 갱신하는 것을 좋아하는 사람에게 맞습니다.

## 특징

**90도 차원 회전과 가속도 유지** — 위·아래 화살표를 누르면 플레이어를 중심으로 주변 세계가 90도 회전하며 벽과 절벽이 곧바로 바닥으로 바뀝니다. 회전 직전까지 쌓아 올린 달리기 속도의 75%가 새 방향으로도 이어져, 빠른 속도에서 정확히 회전할수록 끊김 없는 질주감을 느낄 수 있습니다.

![90도 차원 회전 장면](docs/images/screenshot-1.png)

**중력 이탈 몬스터와 머리 밟기 콤보** — 평지를 순찰하는 차원 몬스터의 머리 위를 밟으면 높이 튕겨 오르며 콤보 점수가 누적되지만, 옆면에 부딪히면 이동 속도가 크게 줄어듭니다. 지형을 90도 회전시키는 순간 기존 공간에 있던 몬스터들은 바뀐 중력 방향으로 날아가며 사라집니다.

![몬스터 머리 밟기와 중력 이탈 장면](docs/images/screenshot-2.png)

**속도 비례 시야와 3라이프 긴장감** — 속도가 빨라질수록 카메라 시야가 넓어지고 전방 공간을 더 많이 비춰주어 다가오는 벽과 절벽에 대비할 수 있습니다. 총 3번의 생명이 주어지며, 최대 속도의 절반을 넘긴 상태로 벽에 정면 충돌하거나 절벽에서 너무 늦게 회전해 추락하면 생명을 하나 잃습니다.

![고속 주행 시야 확장 장면](docs/images/screenshot-3.png)

## 조작법

- **가속 이동:** ← → (좌우 화살표)
- **점프:** Space
- **벽을 바닥으로 회전 (시계 방향 90도):** ↑ (위 화살표)
- **절벽을 바닥으로 회전 (반시계 방향 90도):** ↓ (아래 화살표)
- **일시정지 메뉴:** ESC
- **즉시 다시 시작:** R
- **디버그 정보 표시:** F4
- 키보드만 지원합니다.

## 플레이 환경

- **어디서:** 현재 PC(Unity 에디터 환경)에서 실행되며 Web 빌드는 아직 올리지 않았습니다. 휴대전화 브라우저는 지원하지 않습니다.
- **화면:** 1920 × 1080
- **처음 받는 양:** Web 빌드 업로드 후 기재 예정
- **저장:** 최고 스코어 랭킹(이름·점수)을 로컬 저장소(PlayerPrefs)에 저장합니다.
- **소리:** 없음 (프로토타입 단계)

## 바뀐 내용

- **v0.3** — 90도 회전 시 카메라가 함께 기울었다가 복귀하는 중력 전환 연출을 추가하고, 충돌 순간에만 화면이 흔들리도록 개선함. 후반부 구간에도 몬스터가 고르게 등장하도록 코스를 80개 구간(약 3~5분 분량)으로 확장하고, 절벽 추락 시 무한 낙하 대신 안전 지형으로 복귀하도록 수정함.
- **v0.2** — 타이틀·오프닝 나레이션·일시정지 튜토리얼·클리어 랭킹 보드를 추가하고, 회전 시 지형에 끼이는 현상을 자동으로 밀어내도록 보정함.
- **v0.1** — 좌우 가속 이동, 90도 지형 회전, 3라이프 충돌 판정, F4 디버그 모드를 구현한 첫 프로토타입.

## 만든 사람과 출처

- **만든 사람:** 김태영 — 기획 · 레벨 디자인 · 개발
- **그림:** 프로토타입 기본 도형 및 단색 스프라이트 (직접 구성)
- **소리 · 음악:** 없음
- **글꼴:** Unity 내장 LegacyRuntime.ttf
- **생성형 AI:** 그림 · 소리에는 사용하지 않았으며, 기획 문서 정리와 C# 스크립트 코드 작성에 생성형 AI를 활용했습니다.
- **의견 보내기:** [GitHub Issues](https://github.com)

## In English

**DimensionBreaker — Twist walls and cliffs by 90 degrees while keeping your momentum in a high-speed 2D dimension runner.**

- Rotate the surrounding world 90 degrees clockwise or counter-clockwise around the explorer, carrying 75% of your speed into the new floor.
- Stomp dimension monsters from above to build score combos while watching rotated enemies fly off into the altered gravity.
- Survive with 3 lives by avoiding high-speed wall crashes and deep cliff falls across an 80-segment course.
- **Controls:** Left/Right Arrows to accelerate, Space to jump, Up/Down Arrows to rotate 90 degrees, ESC to pause, R to restart.
- **Plays in:** PC (Unity Editor / Windows; Web build planned, keyboard only).

<!-- ▲▲▲ 스토어 구역 끝 ▲▲▲ -->

## 개발 정보

### 만든 환경

| 항목 | 값 |
| --- | --- |
| Unity 버전 | 6000.3.15f1 (Unity 6.3 LTS) |
| 처음 고른 템플릿 | Built-in 2D |
| 더한 패키지 | Input System (`com.unity.inputsystem`) |
| 입력 방식 | Input System Package (New) — C# 코드 내장형 `InputAction` 바인딩 |
| 시작 씬 | `Assets/Scenes/JumpGameJamKTY.unity` |

### 폴더 구조

```text
PlatForm-Unity/
├─ Assets/
│  ├─ Scenes/
│  │  └─ JumpGameJamKTY.unity      시작 씬
│  ├─ Scripts/                     런타임 게임플레이 및 디버그 스크립트
│  ├─ Editor/                      에디터 전용 자동 레벨·UI 생성 툴
│  └─ GeneratedSprites/            에디터에서 생성된 기본 스프라이트 에셋
├─ Packages/
├─ ProjectSettings/
├─ docs/images/                    README 및 스토어 소개용 이미지 (630×500, 960×600)
├─ .gitignore                      Library · Temp · Logs · 빌드 폴더 제외
└─ README.md                       이 문서
```

### 열어 보기

1. 저장소를 내려받습니다 (GitHub의 **Code ▸ Download ZIP** 또는 `git clone`).
2. Unity Hub ▸ **Projects ▸ Add ▸ Add project from disk**에서 프로젝트 폴더를 고릅니다.
3. Unity `6000.3.15f1` 버전으로 엽니다.
4. `Assets/Scenes/JumpGameJamKTY.unity`를 열고 Play를 누릅니다. (맵 재생성이 필요하면 상단 메뉴 **Tools ▸ Generate 90-Degree Speedrun Level**을 실행합니다.)

### 코드 둘러보기

| 스크립트 | 붙는 곳 | 하는 일 |
| --- | --- | --- |
| `LevelDesignManager.cs` | `GameSystemRoot` | 가속도·회전·데미지·점수 밸런스 수치와 이벤트 훅을 통합 관리 |
| `PlayerRotatorController.cs` | `Player` | 좌우 가속, 점프, 90도 지형 회전, 지형 겹침 밀어내기, 벽·낙하·적 충돌 판정 |
| `DimensionGameplaySystems.cs` | `Enemy` / `Main Camera` | 적 좌우 순찰·회전 시 중력 이탈 소멸 및 속도 비례 카메라·반동·쉐이크 연출 |
| `SpeedrunGameManager.cs` | `GameSystemRoot` | 타이틀·나레이션·일시정지 튜토리얼·ESC·클리어 스코어보드 상태 흐름 제어 |
| `SpeedrunDebugOverlay.cs` | `GameSystemRoot` | `F4` 실시간 물리 수치 HUD 및 벽 감지·적 밟기 각도 시각화 |
| `SpeedrunUIBuilder.cs` | `Editor` 전용 | 9개 uGUI 패널과 버튼 영구 이벤트를 자동 생성 및 연결 |
| `SpeedrunLevelEditor.cs` | `Editor` 전용 | 수학적 청크 기반 80개 구간 맵과 카메라·플레이어를 일괄 생성 |

### 주요 값

| 무엇 | 값 | 어디서 바꾸나 |
| --- | --- | --- |
| 최대 속도 (`maxSpeed`) | `18` | `GameSystemRoot` ▸ `LevelDesignManager` |
| 가속도 / 감속도 | `24` / `16` | `GameSystemRoot` ▸ `LevelDesignManager` |
| 점프 힘 (`jumpForce`) | `13.5` | `GameSystemRoot` ▸ `LevelDesignManager` |
| 90도 회전 후 속도 유지율 | `0.75` (75%) | `GameSystemRoot` ▸ `LevelDesignManager` |
| 벽 충돌 데미지 임계 비율 | `0.5` (최대 속도의 50% 초과) | `GameSystemRoot` ▸ `LevelDesignManager` |
| 낙하 데미지 임계 속도 | `20` | `GameSystemRoot` ▸ `LevelDesignManager` |
| 적 머리 밟기 유효 각도 | `60` (±60°) | `GameSystemRoot` ▸ `LevelDesignManager` |
| 콤보 유지 시간 | `4.0`초 | `GameSystemRoot` ▸ `LevelDesignManager` |
| 총 생명 수 (`maxLives`) | `3` | `GameSystemRoot` ▸ `LevelDesignManager` |
| 코스 구간 수 (`segmentCount`) | `80` (약 3~5분 분량) | `GameSystemRoot` ▸ `LevelDesignManager` |

### Web 빌드와 올린 설정

| 항목 | 값 |
| --- | --- |
| 빌드 대상 | Web (빌드 예정 — 현재 미진행) |
| 게임 화면 크기 | `1920 × 1080` |
| 압축 | 미정 (빌드 시 Brotli 또는 Gzip 적용 예정) |
| 빌드 폴더 크기 · 파일 수 | 빌드 후 기재 |
| itch.io | 미등록 |
| Unity Play | 미등록 |
| 빌드 파일 | 빌드 후 GitHub Releases에 zip으로 업로드 예정 |

## 알려진 문제와 다음 계획

**알려진 문제**

- 현재 프로토타입 단계로 배경음악(BGM)과 효과음(SFX)이 포함되어 있지 않습니다.
- Web 빌드가 아직 생성되지 않아 브라우저 환경 테스트가 진행되지 않았습니다.

**다음 계획**

- [ ] 기본 사각형 도형을 캐릭터, 차원 몬스터, 배경 아트 스프라이트로 교체
- [ ] 90도 차원 회전, 머리 밟기, 벽 충돌 시 파티클 및 트레일 이펙트(게임 주스) 추가
- [ ] 주행, 회전, 콤보, 충돌에 맞춘 효과음(SFX) 및 배경음악(BGM) 적용
- [ ] Web 빌드 생성 및 itch.io · Unity Play 업로드

## 라이선스

- **코드:** MIT License
- **그림 · 소리 · 글꼴:** 프로토타입 기본 도형 직접 제작 / Unity 내장 `LegacyRuntime.ttf` 사용
