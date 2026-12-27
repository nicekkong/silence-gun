# 무료 실사 3D 에셋 & 사운드 임포트 가이드 (Phase 3B)

현재 프로젝트에는 **실사 사진 기반 PBR 텍스처(노멀맵 자동 생성), 1944 빈티지 정찰 사진·지도 UI, 완벽한 1:1 원형 광학 스코프(각도 제한 ±60°/±35°), 44.1 kHz 4레이어 합성 총성 SFX**가 적용되어 있습니다.

여기에 **조형된 3D 군인/저격총 FBX와 실제 녹음된 총성 WAV**를 추가하면 곧바로 상용 모바일 FPS 수준의 디테일이 완성됩니다.

---

## 1. 100% 무료 핵심 에셋 추천 (5종)

| 순서 | 에셋 / 플랫폼 | 비용 | 적용 대상 |
| :--- | :--- | :--- | :--- |
| **1순위** | **Free Weapon Sound Effects** (SoundLab_1) 또는 **MuhGUNS** (The Artifact) — Unity Asset Store | 무료 | 실제 녹음된 저격총/소음총 격발음·재장전 WAV (합성음 즉시 대체) |
| **2순위** | **War FX** (Jean Moreno / Unity Asset Store) | 무료 | 총구 화염, 소음기 연기, 금속 스파크, 폭발 VFX |
| **3순위** | **Human Soldier Animations FREE** (Kevin Iglesias / Unity Asset Store) | 무료 | 소총 이동, 조준, 앉아 걷기, 대기 Humanoid 모션 |
| **4순위** | **Adobe Mixamo** (mixamo.com — 무료 로그인) | 무료 | 실사 군인 캐릭터 1~2종 + 배후 암살/피격/사망 FBX 모션 |
| **5순위** | **Sketchfab** (`CC0` / `CC-BY` 무료 FBX/glTF) | 무료 | `Kar98k` / `Mosin-Nagant` / `De Lisle` 실사 PBR 저격총 3D 모델 |

> 상업 출시를 고려하시면 Sketchfab 다운로드 시 **`CC0` 또는 `CC-BY`** 라이선스를 확인해 주세요.

---

## 2. 임포트 후 원클릭 자동 변환

다운로드한 파일들을 **`UnityProject/Assets/ThirdParty/`** 아래에 넣은 뒤, Unity 상단 메뉴에서 아래 2개를 순서대로 클릭하면 **URP 머티리얼 변환 + Android ASTC 압축 + Humanoid Rig 설정**이 자동으로 적용됩니다.

1. **`SILENCE GUN > 4. Upgrade ThirdParty Materials to URP (Android ASTC)`**
2. **`SILENCE GUN > 5. Auto-Configure ThirdParty Humanoid FBXs`**

---

## 3. 실사 모델 / 실제 총성 WAV 교체 방법

- **주인공 / 적 캐릭터 교체:** `Player_Agent/VisualRoot` 또는 `Enemy_*/VisualRoot` 아래의 프록시 메시를 비활성화하고 Humanoid 캐릭터 FBX 프리팹을 배치한 뒤 Animator만 연결합니다.
- **저격총 교체:** `SuppressedRifle_Mount` 아래에 실사 저격총 FBX를 두고 `MuzzleSocket` 위치만 총구 끝에 맞춥니다.
- **실제 녹음 총성 WAV 교체:** 씬의 `[TacticalAudioManager]` Inspector 슬롯(`overrideShotQuiet`, `overrideShotHeavy`, `overrideBoltCycle`, `overrideExplosion`)에 무료 WAV 클립을 드래그해 넣으면 절차적 합성음 대신 즉시 재생됩니다.
