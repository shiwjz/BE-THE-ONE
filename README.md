# BE THE ONE

> VR 학교폭력 방관자 대응 교육 시뮬레이터  
> 한성대학교 가상현실 기말 프로젝트 (3인 팀)

---

## 📱 Overview

- 엔진: Unity 6 (**6000.3.22f1**, 팀원 모두 같은 버전)
- VR: Meta XR All-in-One SDK, OpenXR
- 기기: Meta Quest
- AI: Gemini API (선생님 NPC 대화)

---

## 👥 Roles

| 역할 | 담당 |
|---|---|
| A. 공간·캐릭터 | 교실·교무실 환경, NPC 모델과 애니메이션 |
| B. 대화·AI | 대사 스크립트, Gemini 선생님 대화, 말풍선 |
| C. VR·진행 | VR 이동·상호작용, 행동 기록, 엔딩, 결과 화면 |

---

## 📁 Folders

```
Assets/_Project/
├── Animations   # Mixamo 애니메이션, Animator
├── Art          # 캐릭터(VRM), 머티리얼
├── Prefabs      # NPC·환경 프리팹 (씬 대신 프리팹으로 공유)
├── Scenes       # SchoolEnvironment(공용) + Test_이름(개인 테스트)
└── Scripts
    ├── AI         # Gemini 연동
    ├── Dialogue   # NPC 대화, 말풍선
    └── Editor     # 에디터 전용 도구
```

---

## 🌿 Branch Rules

1. `main`에는 직접 올리지 않는다. **main에서 새 브랜치 → Pull Request로 합친다.**
2. 브랜치 이름: `이름-작업` (예: `yemin-classroom`, `jeongheon-dialogue`)
3. **같은 씬을 두 명이 동시에 고치지 않는다.** 씬 파일은 합치기가 거의 안 된다.
   - 각자 `Scenes/Test_이름.unity`에서 작업하고, 결과물은 프리팹으로 만든다
   - 공용 씬 `SchoolEnvironment.unity`는 한 명만 고친다
4. 파일을 옮기거나 지울 때는 **`.meta` 파일도 같이** 옮긴다
5. PR을 합치기 전에 단톡에 한 줄 남긴다

---

## 🔑 Gemini API Key

키는 **절대 GitHub에 올리지 않는다.** 각자 컴퓨터의 아래 위치에 `gemini-key.txt`로 저장한다.

- macOS: `~/.local/share/BE-THE-ONE/gemini-key.txt`
- Windows: `%LOCALAPPDATA%\BE-THE-ONE\gemini-key.txt`

> Quest 빌드에서는 이 경로를 읽을 수 없어서, 빌드용 키 처리 방법은 따로 정해야 한다.
