<!--
  채운 예시: 가상의 게임 「꼭대기 깃발」
  게임 개념 라이브러리 「미니 잼 · 2D 점프」 페이지의 예시 게임을 다듬어 Web으로 공개했다고 보고 채웠습니다.
  - 물리 값(Gravity Scale 2.5 · jumpSpeed 10 → 점프 높이 약 1.94유닛, 마찰 0 재질)과 Unity 버전 · 패키지 · Web 기본값은 Unity 6000.0.57f1에서 확인한 값입니다.
  - 플레이 주소 · 빌드 크기 · 기록 · 한 판 시간 · 시험한 브라우저는 쓰는 법을 보여 주려고 정한 예시 값입니다.
  - 그림은 캡처가 아니라 그린 예시 그림입니다.
-->

# 꼭대기 깃발

**점프 하나로 발판 열 개를 올라 꼭대기 깃발에 닿는 짧은 등반 게임**

![꼭대기 깃발 대표 그림](docs/images/cover.png)

**▶ 플레이:** [itch.io](https://your-id.itch.io/top-flag) · [Unity Play](https://play.unity.com/)
<!-- 예시 주소입니다. 실제 문서에는 올린 뒤 받은 주소를 넣습니다. -->

| 한눈에 보기 | |
| --- | --- |
| 장르 | Platformer |
| 플레이 | PC 브라우저 (키보드) — 휴대전화는 지원하지 않음 |
| 한 판 | 처음에는 2–3분, 익숙해지면 1분 안쪽 |
| 인원 · 언어 | 1인 · 한국어 |
| 버전 | v1.1 |
| 만든 도구 | Unity 6000.0.57f1 |
| 태그 | 2D · Short · Singleplayer · Minimalist · Unity · Game Jam |
| 가격 | 무료 |

<!-- ▼▼▼ 스토어 구역 시작 — 여기부터 "스토어 구역 끝"까지 itch.io Description에 붙여 넣습니다 ▼▼▼ -->

## 이런 게임입니다

← →로 움직이고 Space로 뛰어, 좌우로 번갈아 놓인 발판 열 개를 올라갑니다. 맨 위 깃발에 닿으면 클리어입니다. 점프는 언제나 같은 높이인데, 위로 갈수록 발판이 멀어지고 좁아져서 언제 뛸지가 점점 빠듯해집니다.

짧은 도전을 여러 번 반복하며 기록을 줄여 가는 것을 좋아하는 사람에게 맞습니다.

## 특징

**점프 하나, 발판 열 개** — 쓰는 것은 이동과 점프뿐입니다. 누르면 늘 같은 높이로 뛰므로, 언제 어디서 뛸지만 판단하면 됩니다.

![1층에서 2층으로 뛰는 장면](docs/images/screenshot-1.png)

**위로 갈수록 멀어지고 좁아지는 발판** — 아래쪽 발판은 넓고 가깝지만, 올라갈수록 간격이 벌어지고 발판이 좁아집니다. 꼭대기 가까이의 두 곳은 점프로 겨우 닿는 거리입니다. 떨어지면 아래 발판에 내려앉아 거기서 다시 오릅니다.

![8층에서 9층으로 빠듯한 간격을 건너는 장면](docs/images/screenshot-2.png)

**시간과 떨어진 횟수로 겨루는 기록** — 걸린 시간과 떨어진 횟수가 늘 화면에 보이고, 깃발에 닿으면 최고 기록과 비교해 줍니다. R을 누르면 바로 처음부터 다시 합니다.

![깃발에 닿아 새 최고 기록이 나온 장면](docs/images/screenshot-3.png)

## 조작법

- **이동:** ← → 또는 A D
- **점프:** Space
- **다시 시작:** R
- 키보드만 됩니다 (패드 · 터치 없음).

## 플레이 환경

- **어디서:** PC 브라우저 — Chrome · Edge · Firefox에서 시험했습니다. 휴대전화에서는 조작할 수 없습니다.
- **화면:** 960 × 600. itch.io에서는 게임 오른쪽 아래의 버튼으로 전체 화면이 됩니다.
- **처음 받는 양:** 약 12 MB
- **저장:** 최고 기록만 이 브라우저에 저장됩니다. 브라우저의 사이트 데이터를 지우거나 다른 브라우저로 열면 기록이 없습니다. itch.io와 Unity Play의 기록도 따로입니다.
- **소리:** 없음 (다음 판에 효과음을 넣을 계획입니다)

## 바뀐 내용

- **v1.1** — 최고 기록을 저장하고, 깃발에 닿으면 최고 기록과 비교해 보여 줍니다. 벽 쪽으로 방향키를 누르고 있으면 벽에 붙어 떨어지지 않던 문제를 고쳤습니다.
- **v1.0** — Web으로 처음 공개한 판입니다. 꼭대기 가까이에 점프로 닿을 수 없던 간격 한 곳을 닿을 수 있는 거리로 줄였습니다. 걸린 시간 · 떨어진 횟수 표시, R로 다시 시작, 첫 화면의 조작 안내를 넣었습니다.
- **v0.1** — 하루짜리 미니 잼에서 만든 시연판입니다. 발판 열 개와 깃발, 클리어 표시까지.

## 만든 사람과 출처

- **만든 사람:** 예시 작성자 — 기획 · 프로그래밍 · 그림
- **그림:** 직접 만듦 (플레이어 · 발판 · 벽 · 깃발)
- **소리 · 음악:** 없음
- **글꼴:** Noto Sans KR — SIL Open Font License 1.1 (TextMeshPro 글꼴 에셋으로 바꿔 씀)
- **생성형 AI:** 코드 — 점프와 깃발 스크립트의 첫 판을 AI에게 요청해 받고, 점검표로 시험해 고쳐 썼습니다. 그림 · 소리 · 글에는 쓰지 않았습니다.
- **의견 보내기:** itch.io 페이지의 댓글 또는 GitHub Issues

## In English

**Flag at the Top — climb ten platforms with a single jump button and touch the flag at the top.**

- One jump, always the same height: you only decide when to jump.
- Platforms get farther apart and narrower as you climb. If you fall, you climb again from a lower platform.
- Beat your best time and fall count. Press R to restart instantly.
- **Controls:** ← → or A D to move, Space to jump, R to restart (keyboard only)
- **Plays in:** desktop browsers. Not playable on phones.

<!-- ▲▲▲ 스토어 구역 끝 ▲▲▲ -->

## 개발 정보

### 만든 환경

| 항목 | 값 |
| --- | --- |
| Unity 버전 | 6000.0.57f1 (Unity 6.0 LTS) |
| 처음 고른 템플릿 | Universal 2D |
| 더한 패키지 | 템플릿 그대로 — Input System 1.14.2 · Universal RP 17.0.4 · uGUI 2.0.0(TextMeshPro 포함)이 들어 있음 |
| 입력 방식 | Both (템플릿 기본값). 코드는 Input System의 `Keyboard.current`로 읽음 |
| 시작 씬 | `Assets/Scenes/Game.unity` |

### 폴더 구조

```text
top-flag/
├─ Assets/
│  ├─ Fonts/           Noto Sans KR 글꼴 에셋 · OFL.txt (글꼴 라이선스 전문)
│  ├─ Physics/         NoFriction.physicsMaterial2D (마찰 0)
│  ├─ Scenes/          Game.unity
│  ├─ Scripts/         PlayerJump.cs · Flag.cs · RunRecord.cs · RecordView.cs
│  └─ Sprites/         플레이어 · 발판 · 벽 · 깃발
├─ Packages/
├─ ProjectSettings/
├─ docs/images/        이 문서의 그림
├─ .gitignore
└─ README.md
```

### 열어 보기

1. 저장소를 내려받습니다 (GitHub의 **Code ▸ Download ZIP** 또는 `git clone`).
2. Unity Hub ▸ **Projects ▸ Add ▸ Add project from disk**에서 `top-flag` 폴더를 고릅니다.
3. Unity 6000.0.57f1로 엽니다. 처음 열 때는 `Library` 폴더를 새로 만드느라 시간이 걸립니다.
4. `Assets/Scenes/Game.unity`를 열고 Play를 누릅니다.

### 코드 둘러보기

| 스크립트 | 붙는 곳 | 하는 일 |
| --- | --- | --- |
| `PlayerJump.cs` | Player | ← → 이동과 Space 점프. Ground 태그 발판에 위쪽 면으로 닿아 있을 때만 뛴다 |
| `Flag.cs` | Flag (Is Trigger) | Player 태그가 닿으면 RunRecord에 클리어를 알린다 |
| `RunRecord.cs` | GameManager | 걸린 시간 · 떨어진 횟수를 세고, 최고 기록을 PlayerPrefs에 저장한다. R로 다시 시작 |
| `RecordView.cs` | Canvas | 높이 · 시간 · 떨어짐 · 최고 기록과 클리어 창을 화면 글자로 보여 준다 |

### 주요 값

| 무엇 | 값 | 어디서 바꾸나 |
| --- | --- | --- |
| Player 몸 | Rigidbody 2D Dynamic · Gravity Scale 2.5 · Freeze Rotation Z | Player ▸ Rigidbody 2D |
| Player 충돌 | Box Collider 2D 1 × 1 + 마찰 0 재질 (벽에 매달리지 않게) | Player ▸ Box Collider 2D ▸ Material |
| 이동 · 점프 속도 | moveSpeed 5 · jumpSpeed 10 → 점프 높이 약 1.94유닛 | Player ▸ PlayerJump |
| 발판 | 열 개, 한 층 1.5유닛, 좌우로 번갈아. 위로 갈수록 옆 발판과의 가로 간격 1.1 → 3.4, 너비 3.6 → 1.2 (점프로 닿는 가로 거리는 약 3.85) | Game 씬의 Platform 오브젝트들 |
| 깃발 | 10층 발판 위, Box Collider 2D Is Trigger | Flag |

### Web 빌드와 올린 설정

| 항목 | 값 |
| --- | --- |
| 빌드 대상 | Web (File ▸ Build Profiles) |
| 게임 화면 크기 | 960 × 600 (Default Canvas 기본값 그대로) |
| 압축 | Brotli (기본값) · Decompression Fallback 끔 — itch.io · Unity Play 모두에서 열리는 것을 확인 |
| 빌드 폴더 크기 · 파일 수 | 약 12 MB · 15개 |
| itch.io | Kind of project: HTML · Embed in page 960 × 600 · Fullscreen Button 켬 · Mobile Friendly 끔 |
| Unity Play | Build Profiles ▸ Publish to Play로 올림, 고친 판은 Update existing game · Visibility: Public |
| 빌드 파일 | GitHub Releases의 `top-flag-web-v1.1.zip` (저장소에는 넣지 않음) |

## 알려진 문제와 다음 계획

**알려진 문제**

- 휴대전화 브라우저에서는 조작할 수 없습니다 (터치 버튼 없음). itch.io에서는 Mobile Friendly를 꺼 두어, 휴대전화로 열면 잘 안 될 수 있다는 안내가 보입니다.
- Safari에서는 시험하지 않았습니다.

**다음 계획**

- [ ] 점프 · 착지 · 클리어 효과음
- [ ] 휴대전화용 터치 버튼 (← → · 점프)
- [ ] 난관 세기 고르기 (쉬움 · 보통)

## 라이선스

- **코드:** MIT — 저장소의 LICENSE 파일
- **그림:** 직접 만듦 — 코드와 같은 MIT
- **글꼴:** Noto Sans KR — SIL Open Font License 1.1, 전문은 `Assets/Fonts/OFL.txt`
