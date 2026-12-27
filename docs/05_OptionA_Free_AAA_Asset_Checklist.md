# 옵션 A (무료 AAA 업그레이드) 에셋 다운로드 체크리스트

> 비용 **0원**으로 *Sniper Elite* 급 캐릭터·소총 모션·배경 디테일로 전환하기 위한 안내서입니다.
> 에셋을 아래 폴더에 넣기만 하면, Unity 상단 메뉴 **`SILENCE GUN → 7. Auto-Build Option A Humanoid + Rifle IK + Stage 1`** 클릭 한 번으로 **Humanoid 리깅 + Mecanim BlendTree + 양손 총기 IK + 물리 래그돌 사망 + 씬 교체**가 자동 완료됩니다.

---

## 1. 드롭인 폴더 위치

프로젝트 루트 기준: `UnityProject/Assets/ThirdParty/OptionA_FreeAAA/`

| 폴더 | 넣을 파일 |
|---|---|
| `Characters/Allied/` | WW2 연합군 저격수 캐릭터 (`.fbx` + 텍스처, 또는 `.prefab`/`.glb`) |
| `Characters/German/` | WW2 독일군 보병/장교 캐릭터 (`.fbx` + 텍스처, 또는 `.prefab`/`.glb`) |
| `Animations/Mixamo_Rifle/` | Mixamo에서 받은 소총(Rifle) 모션 `.fbx` 파일들 |
| `Environment/Bunker/` | (선택) 무료 WW2 벙커·폐허 벽체·환경 팩 |

---

## 2. Mixamo 무료 소총(Rifle) 모션 8~10종 (필수 / 약 5분)

사이트: [mixamo.com](https://www.mixamo.com) (Adobe 무료 계정 로그인)

### 공통 다운로드 설정
- **Format**: `FBX for Unity (.fbx)`
- **Skin**: `Without Skin`
- **Frames per Second**: `30`
- **Keyframe Reduction**: `none`

### 검색 및 다운로드 목록 (파일명은 자유, 키워드가 포함되도록 저장)

| 순서 | Mixamo 검색어 | 권장 파일명 | `In Place` 체크 |
|---|---|---|---|
| 1 | `Rifle Idle` | `Rifle_Idle.fbx` | — |
| 2 | `Rifle Walk` | `Rifle_Walk.fbx` | **✓ 체크** |
| 3 | `Rifle Run` | `Rifle_Run.fbx` | **✓ 체크** |
| 4 | `Rifle Crouch Idle` (또는 `Crouch Idle`) | `Crouch_Idle.fbx` | — |
| 5 | `Crouch Walk` (`Rifle Crouch Walk`) | `Crouch_Walk.fbx` | **✓ 체크** |
| 6 | `Rifle Aiming Idle` | `Rifle_Aiming_Idle.fbx` | — |
| 7 | `Reloading` | `Rifle_Reload.fbx` | — |
| 8 | `Dying Backwards` (또는 `Rifle Death`) | `Death_Back.fbx` | — |
| 9 | *(선택)* `Firing Rifle` | `Rifle_Fire.fbx` | — |
| 10 | *(선택)* `Stabbing` / `Stealth Assassination` | `Assassinate.fbx` | — |

> **저장 위치**: `UnityProject/Assets/ThirdParty/OptionA_FreeAAA/Animations/Mixamo_Rifle/`

---

## 3. Sketchfab 무료 CC-BY WW2 캐릭터 2종 (필수 / 약 5~10분)

사이트: [sketchfab.com](https://sketchfab.com) (검색 시 필터: **`Downloadable` ✓**, **`Free` / CC-BY**)

1. **주인공 (연합군 저격수 / 공수부대)**
   - 검색어 예시: `ww2 allied sniper rigged`, `ww2 us soldier rigged`, `british commando ww2`
   - 포맷: `FBX` 권장 (또는 `glTF/GLB`)
   - 저장 위치: `UnityProject/Assets/ThirdParty/OptionA_FreeAAA/Characters/Allied/`
2. **적군 (독일 국방군 Wehrmacht)**
   - 검색어 예시: `ww2 german soldier rigged`, `wehrmacht soldier fbx`
   - 포맷: `FBX` 권장 (또는 `glTF/GLB`)
   - 저장 위치: `UnityProject/Assets/ThirdParty/OptionA_FreeAAA/Characters/German/`

### 팁: 리깅(뼈대)이 없는 멋진 WW2 캐릭터를 찾았을 때 (30초 해결)
1. `.fbx` 또는 `.obj` 파일을 [mixamo.com](https://www.mixamo.com) **Upload Character**로 업로드
2. 턱·손목·팔꿈치·무릎·사타구니 5곳 마커만 찍으면 자동 Humanoid 리깅 완료
3. `T-Pose`로 `FBX for Unity (.fbx)` + **`With Skin`** 으로 다운로드해서 위 폴더에 저장

*(CC-BY 라이선스는 무료 사용·상업적 이용이 가능하며, 출시 시 크레딧 화면에 원작자 이름만 표기하면 됩니다.)*

---

## 4. 무료 WW2 배경/벙커 에셋 (선택 / Unity Asset Store · Fab)

- **Unity Asset Store 무료 검색어**: `WW2 bunker free`, `concrete barrier free`, `ruined building free`, `military outpost free`
- **Fab (구 Quixel Megascans)**: 무료 콘크리트 벙커·폐허 벽체·이끼 바위 FBX/텍스처를 `Environment/Bunker/`에 넣으면 자동 URP/ASTC 변환 가능합니다.

---

## 5. 적용 방법 (원클릭 자동 통합)

파일을 폴더에 넣은 뒤 Unity 에디터에서 다음 한 번만 실행하면 됩니다:

1. Unity 에디터 상단 메뉴 **`SILENCE GUN → 7. Auto-Build Option A Humanoid + Rifle IK + Stage 1`** 클릭
2. 자동으로 수행되는 작업:
   - `Characters/Allied`, `Characters/German`의 FBX → **Humanoid Avatar** 자동 설정
   - `Animations/Mixamo_Rifle/*.fbx` → **Loop + Root Bake** 자동 설정 및 `WW2_Soldier_Humanoid.controller` (Standing/Crouching BlendTree, Aim, Reload, Death, `iKPass=true`) 자동 생성
   - **양손 총기 IK (`HumanoidRifleAnimator`)** + **물리 래그돌(Ragdoll)** 자동 장착
   - **`Stage01_NormandyOutpost.unity`** 즉시 재빌드 (SSAO + Decal + Light Probes + 탄피 배출 + 소음기 연기 + 반동 쉐이크 + 전술 나침반 포함)
3. 이어서 **`SILENCE GUN → 6. Build Android APK (ARM64)`**로 단말 테스트 APK 생성!

*(캐릭터·모션 파일을 넣기 전에도 기존 `Soldier.glb`로 정상 실행되도록 폴백이 유지되어 있습니다.)*
