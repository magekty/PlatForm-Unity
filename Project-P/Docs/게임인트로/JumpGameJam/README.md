# 게임 소개 문서 템플릿 (game-intro-template)

유니티로 만든 게임을 **itch.io** 또는 **Unity Play**에 올릴 때 쓰는 **게임 소개 문서**의 틀입니다. 게임을 하나의 제품으로 보고, 무엇을 하는 게임인지 · 왜 해 볼 만한지 · 어디서 어떻게 하는지 · 누가 무엇으로 만들었는지를 한 문서에 씁니다.
이 문서는 `README.md` 한 파일이라서, 그대로 **GitHub 저장소의 첫 화면**도 됩니다.

| 올리는 곳 | 이 문서에서 쓰는 부분 |
| --- | --- |
| GitHub | 문서 전체 — 저장소 첫 화면에 보입니다 |
| itch.io | 가운데 **스토어 구역**을 게임 페이지 설명(Description)에 붙여 넣고, 한 줄 소개 · 대표 그림을 맨 위 칸에 넣습니다 |
| Unity Play | **이런 게임입니다**의 첫 문단과 **조작법**을 설명(Description)에, 썸네일 그림을 Media에 넣습니다 |

## 들어 있는 것

```text
game-intro-template/
├─ README.md            이 파일 (쓰는 법)
├─ template/            내 유니티 프로젝트 맨 위 폴더에 복사하는 것
│  ├─ README.md         게임 소개 문서 — 빈 틀
│  └─ docs/images/      그림 빈 자리 (크기 그대로)
│     ├─ cover.png         대표 그림 630 × 500 — itch.io 커버 · GitHub 맨 위
│     ├─ screenshot-1~3.png  스크린숏 960 × 600 — 특징 하나에 한 장
│     └─ thumbnail.png     Unity Play 썸네일 1280 × 720
└─ example/             채운 예시: 가상의 2D 점프 게임 「꼭대기 깃발」
   ├─ README.md
   └─ docs/images/
```

## 시작하는 법

1. `template` 폴더 **안의** `README.md`와 `docs` 폴더를 내 유니티 프로젝트의 맨 위 폴더(`Assets` · `Packages` · `ProjectSettings`가 있는 곳)에 복사합니다.
   - `Assets` 안에 넣지 않습니다. `Assets` 안의 그림은 유니티가 텍스처로 가져가고 `.meta` 파일을 만듭니다.
   - 저장소에 이미 `README.md`가 있다면, 그 내용을 이 틀로 옮겨 적습니다.
2. 위에서부터 채웁니다. `( )` 안의 안내 문장을 지우고 내 게임의 내용으로 바꾸며, 해당하지 않는 줄은 지웁니다. `<!-- -->` 주석은 GitHub과 미리보기에 보이지 않습니다.
3. 그림은 `docs/images`의 같은 이름 파일을 **같은 크기로** 덮어씁니다. 스크린숏은 에디터 Game 창이 아니라 **브라우저에서 연 Web 빌드**에서 찍습니다.
4. VS Code에서 <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>V</kbd>로 미리보기를 열어 그림까지 확인합니다.
5. **GitHub → itch.io → Unity Play** 순서로 올립니다 (아래 "옮기는 법"). GitHub에 먼저 올려 두면 itch.io에 붙여 넣을 글을 브라우저 화면에서 복사할 수 있습니다.

## 문서의 모양: 세 구역

```text
README.md
├─ 맨 위        제목 · 한 줄 소개 · 대표 그림 · 플레이 주소 · 한눈에 보기 ........ GitHub
├─ 스토어 구역   이런 게임입니다 · 특징 · 조작법 · 플레이 환경 · 바뀐 내용
│               · 만든 사람과 출처 · In English ............................ GitHub + itch.io (+ Unity Play 일부)
└─ 개발 정보     만든 환경 · 폴더 · 열어 보기 · 코드 · 주요 값 · Web 빌드 설정
                · 알려진 문제와 다음 계획 · 라이선스 ............................ GitHub
```

- 플레이어가 궁금한 것(무엇을 하는 게임인가, 어디서 되나)은 **스토어 구역**에, 개발자가 궁금한 것(어떻게 열고 무엇으로 만들었나)은 **개발 정보**에 씁니다. 스토어에는 플레이어에게 필요한 글만 갑니다.
- 맨 위의 **한눈에 보기** 표는 itch.io가 게임 페이지 옆에 따로 보여 주는 정보(장르 · 태그 · 플랫폼 …)와 겹치므로 스토어 구역 밖에 둡니다.
- 구역의 시작과 끝은 `<!-- ▼▼▼ 스토어 구역 시작 … -->` · `<!-- ▲▲▲ 스토어 구역 끝 ▲▲▲ -->` 주석으로 표시돼 있습니다.

## 어느 칸에 무엇을

| 문서의 부분 | itch.io (게임 편집 화면) | Unity Play | GitHub |
| --- | --- | --- | --- |
| 제목 | Title — 페이지 주소(Project URL)가 제목에서 만들어진다 | 이름 (올리는 화면에서) | 맨 위 제목 |
| 한 줄 소개 | Short description or tagline | 설명의 첫 줄 | 제목 아래 |
| 대표 그림 `cover.png` | Cover image (권장 630 × 500, 최소 315 × 250) | — | 맨 위 그림 |
| 썸네일 `thumbnail.png` | — | Media (Optional) — 썸네일 그림 또는 게임 앞 영상 | — |
| 스토어 구역 | Description에 붙여 넣기 | 첫 문단 + 조작법만, 글자로 | 그대로 |
| 스크린숏 1–3 | 설명 안에 그림으로 다시 넣기 (아래 참고), Screenshots 칸에도 | — | 특징 아래 |
| 한눈에 보기의 장르 · 태그 | Genre 하나 · Tags 10개까지 | — | 저장소 About ▸ Topics에 영어 소문자로 |
| 만든 사람과 출처의 생성형 AI | 생성형 AI 공개 칸의 답과 같게 | — | 그대로 |
| 개발 정보 | 넣지 않음 | 넣지 않음 | 그대로 |
| Web 빌드 | Uploads — zip, 브라우저에서 실행 | Build Profiles ▸ Publish to Play | Releases에 zip |

## 스토어 구역 쓰는 규칙

- itch.io 설명 편집기의 서식은 **굵게 · 기울임 · 밑줄 · 목록 · 링크**와, 소제목용 **Header 2**(¶ 서식 메뉴)입니다. 그래서 스토어 구역에서는 마크다운의 `##` 소제목 · `**굵게**` · `*기울임*` · 목록 · `[링크](주소)` · 그림만 씁니다.
- 표 · `###` 소제목 · 코드 블록 · HTML 태그 · 체크 상자(`- [ ]`)는 편집기에 같은 서식이 없어서, 스토어 구역 밖(맨 위 · 개발 정보)에서만 씁니다.
- HTML 게임 페이지는 기본이 한 단(single column)이고, 스크린숏 칸이 Auto면 게임이 페이지 안에 들어간 페이지에서는 스크린숏이 숨겨집니다. 그래서 특징마다 **설명 안에 그림**을 둡니다.
- 빌드에서 실제로 되는 것만 씁니다. 휴대전화에서 안 되면 "안 된다"고, 소리가 없으면 "없음"이라고 씁니다. 플레이어가 헛걸음하지 않게 하는 것도 소개 문서의 일입니다.

## 옮기는 법

### GitHub

1. 저장소 맨 위 폴더의 `README.md`가 저장소 첫 화면에 보입니다. 그림은 `docs/images/…` 같은 **상대 경로**라 GitHub이 저장소 안의 파일로 보여 줍니다.
   - GitHub은 파일 이름의 대소문자를 구분합니다. Windows에서는 보이던 그림이 GitHub에서 깨지면 대소문자부터 확인합니다.
2. Web 빌드 폴더는 커밋하지 않고 `.gitignore`에 넣습니다. GitHub은 100 MiB가 넘는 파일을 받지 않고, 50 MiB부터 경고합니다.
3. 빌드는 zip으로 묶어 **Releases**에 붙입니다 (파일 하나 2 GiB 미만). 버전 이름을 "바뀐 내용"의 번호와 같게 합니다.
4. 저장소 About의 톱니바퀴 ▸ **Topics**에 itch.io 태그와 같은 낱말을 영어 소문자로 넣습니다.
5. 코드 라이선스를 정했다면 **Add file ▸ Create new file**에서 파일 이름을 `LICENSE`로 쓰면 라이선스 틀을 고를 수 있습니다.

### itch.io

1. **Create new project**에서 Kind of project를 **HTML**로 고르고, Web 빌드 폴더 **안의 파일들**(`index.html`, `Build`, `TemplateData`)을 골라 zip으로 묶어 Uploads에 올립니다. zip 안에 `index.html`이 있어야 하고, 브라우저에서 실행하는 파일이라고 표시합니다.
   - 한도: 푼 파일 1,000개 · 푼 크기 500 MB · 파일 하나 200 MB · 경로 240자.
2. **Embed options**: "Embed in page"로 두고 크기를 유니티의 Default Canvas 크기(기본 960 × 600)와 같게 맞춥니다. Fullscreen Button을 켜면 게임 오른쪽 아래에 전체 화면 버튼이 생깁니다. 휴대전화에서 되는 게임만 **Mobile Friendly**를 켭니다 (끄면 휴대전화로 연 사람에게 잘 안 될 수 있다는 안내가 보입니다).
3. Title · Short description or tagline · Cover image를 채웁니다.
4. **Description**: GitHub의 README 화면(또는 VS Code 미리보기)에서 "이런 게임입니다"부터 "In English" 끝까지 끌어 선택해 복사하고 붙여 넣습니다.
   - 소제목 서식이 빠졌다면 그 줄을 고르고 ¶ ▸ Header 2로 바꿉니다.
   - 그림은 붙여 넣기로 따라오지 않을 수 있습니다. 깨진 그림은 지우고 편집기의 그림 넣기로 `docs/images`의 같은 파일을 올립니다.
5. Genre · Tags · 생성형 AI 공개를 "한눈에 보기"와 "만든 사람과 출처"에 맞게 고릅니다.
6. 처음에는 공개하지 않은 채로 저장해 게임 페이지를 직접 열어 보고, 게임이 열리는지 · 설명이 제대로 보이는지 확인한 뒤 공개(Public)로 바꿉니다.
7. 게임이 열리지 않고 `.br` 파일 오류가 보이면: itch.io는 `.br`로 끝나는 파일을 Brotli 압축으로 보내 주므로 유니티 기본값(Brotli)으로 보통 열리지만, 그래도 막히면 Player ▸ Publishing Settings의 **Compression Format**을 Gzip으로 바꾸거나 **Decompression Fallback**을 켜고 다시 빌드합니다. 바꾼 값은 "Web 빌드와 올린 설정" 표에 적습니다.

### Unity Play

1. Unity 6에서는 **File ▸ Build Profiles**에서 Web을 고르고 Switch Platform ▸ Build 한 뒤, 창 아래의 **Publish to Play** ▸ Publish로 올립니다. 고친 판은 **Update existing game**으로 같은 게임에 올립니다. (Web Build Support 모듈이 Unity Hub에 설치돼 있어야 합니다.)
2. 올린 뒤 게임 페이지에서 고칩니다.
   - **Description**: "이런 게임입니다"의 첫 문단과 "조작법"을 **글자로** 붙여 넣습니다. 설명 칸이 어떤 서식을 받는지는 공식 안내에서 찾지 못했으니, 붙여 넣은 뒤 페이지에서 직접 확인합니다.
   - **Media (Optional)**: `thumbnail.png` (크기 안내를 찾지 못해 16:9 1280 × 720으로 두었습니다 — 올리는 화면의 안내가 다르면 따릅니다).
   - **Visibility**: public · unlisted · private 가운데 고르고 **Update**를 누릅니다.
3. 빌드 크기: WebGL Publisher 패키지 문서(4.0)에는 "zip으로 묶은 빌드가 500 MB를 넘을 수 없다"고 돼 있습니다. 오래된 문서라 바뀌었을 수 있습니다.

## 제품 소개 글 쓰는 요령

- **한 줄 소개**는 "(무엇으로) (무엇을 해서) (어디에 닿는) (어떤) 게임"으로 시작해 봅니다. 장르 이름만 쓰면(예: "2D 플랫포머") 다른 게임과 구별되지 않습니다.
- **특징은 플레이어가 겪는 것**으로 씁니다.
  - ✗ "Rigidbody 2D와 충돌 판정으로 만든 물리 점프"
  - ○ "누르면 늘 같은 높이로 뛰므로, 언제 어디서 뛸지만 판단하면 된다"
- **특징 하나에 스크린숏 하나.** 글로 말한 것이 그림에 보여야 합니다. 보여 줄 장면이 없는 특징은 특징이 아닐 수 있습니다.
- **바뀐 내용도 플레이어 말로** 씁니다.
  - ✗ "OnCollisionStay2D 추가"
  - ○ "붙어 있는 발판을 걸어서 건너면 점프가 안 되던 문제를 고침"
- **출처는 빠짐없이.** 가져온 그림 · 소리 · 글꼴은 이름 · 만든 사람 · 라이선스를 씁니다. 생성형 AI는 그림 · 소리 · 글 · 코드 넷으로 나눠 쓴 곳과 쓰지 않은 곳을 밝힙니다.
- **영어 칸은 짧게.** 한 줄 소개 · 특징 · 조작 · 플레이 환경만 씁니다. 번역기를 썼다면 다시 읽고 게임에 없는 말이 들어가지 않았는지 확인합니다.

## 올리기 전 확인표

- [ ] `( )` 안의 안내 문장과 쓰지 않는 줄을 모두 지웠다
- [ ] 한 줄 소개가 플레이어가 하는 일을 말한다
- [ ] 특징마다 그 특징이 보이는 스크린숏이 짝지어 있고, 스크린숏은 올릴 Web 빌드에서 찍었다
- [ ] 조작법의 키가 게임 안의 키와 같다
- [ ] 플레이 환경에 안 되는 것(휴대전화 · 시험하지 않은 브라우저 · 소리 없음)도 적었다
- [ ] 가져온 에셋마다 출처와 라이선스가 있고, 생성형 AI 사용이 itch.io 공개 답과 같다
- [ ] 스토어 구역에 표 · `###` · 코드 블록 · HTML 태그 · 체크 상자가 없다
- [ ] 버전 번호가 한눈에 보기 · 바뀐 내용 · Releases에서 같다
- [ ] GitHub에서 그림이 모두 보인다
- [ ] 플레이 주소를 올린 뒤 받은 주소로 바꿨다
- [ ] Web 빌드 폴더를 저장소에 커밋하지 않았다

## 채운 예시 (example)

`example/README.md`는 게임 개념 라이브러리 「미니 잼 · 2D 점프」 페이지의 예시 게임 **「꼭대기 깃발」**을 다듬어 itch.io와 Unity Play에 공개했다고 보고 다 채운 문서입니다. 완성된 문서가 GitHub에서 어떻게 보이는지는 이 폴더를 GitHub에 올리거나 VS Code 미리보기로 봅니다.

- Unity 버전(6000.0.57f1) · 템플릿 패키지 판 · Web 기본값(화면 960 × 600, 압축 Brotli)과 물리 값(Gravity Scale 2.5 · jumpSpeed 10 → 점프 높이 약 1.94유닛, 벽에 매달리지 않게 하는 마찰 0 재질)은 Unity 6000.0.57f1에서 확인한 값으로, 미니 잼 페이지와 같습니다.
- 플레이 주소 · 빌드 크기 · 한 판 시간 · 기록 · 시험한 브라우저는 **쓰는 법을 보여 주려고 정한 예시 값**입니다. 그림도 캡처가 아니라 그린 것입니다.
- "바뀐 내용"의 v1.0(닿을 수 없던 간격을 줄임)과 v1.1(벽에 매달리던 문제)은 미니 잼 페이지의 "난관 세기"와 "벽에 매달림" 이야기를 이은 것입니다.
- 내 문서는 예시를 고쳐 쓰지 말고 `template` 폴더를 복사해서 씁니다.

## 규격 값에 대해

이 템플릿의 칸 이름 · 크기 · 한도는 아래 공식 문서에서 확인한 값입니다. 스토어 화면과 규정은 자주 바뀌므로 **올리기 전에 다시 확인**하고, 다르면 올리는 화면의 안내를 따릅니다.

- **itch.io** — 창작자 문서: Uploading HTML5 games(zip · 한도 · Embed options · 압축 파일), Getting started(편집 화면의 칸 · 커버 크기 · 태그 10개 · 스크린숏 3–5장 · 설명 서식), Design your page(한 단 · 두 단, 스크린숏 칸 Auto · Sidebar · Hidden)
- **Unity Play** — Unity Learn "Publish on Unity Play"(Unity 6.0: Build Profiles ▸ Publish to Play, Description · Visibility · Media), WebGL Publisher 4.0 매뉴얼(빌드 zip 500 MB)
- **GitHub** — GitHub Docs: About the repository README file(상대 경로), About large files on GitHub(100 MiB · 50 MiB), About releases(파일 하나 2 GiB 미만)
- **Unity Web 기본값** — Unity 6000.0.57f1의 새 Universal 2D 프로젝트 설정: Default Canvas 960 × 600, Compression Format Brotli, Decompression Fallback 끔

## 함께 쓰는 템플릿

| 템플릿 | 관계 |
| --- | --- |
| `store-page-template` | 스토어 **심사 단계** 문서(규격 표 · 심사 서류 · 제출 전 확인표). itch.io · Unity Play 칸의 "소개 글"은 이 문서의 스토어 구역을 가져다 씁니다. |
| `platform-analysis-template` | Web 빌드의 크기 · 압축 · 시험한 브라우저를 조사한 기록. 이 문서의 "플레이 환경"과 "Web 빌드와 올린 설정"에 옮겨 씁니다. |
