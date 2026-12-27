# SILENCE GUN — Unity 6 LTS + URP 기술 아키텍처 명세서

> **문서 상태:** v1.1 (Android 1차 타겟 및 인터랙티브 브리핑 반영)  
> **엔진 기준:** Unity 6 LTS (`6000.0.x`) / Universal Render Pipeline (URP)  
> **목표 성능:** Android 중급기 이상(Vulkan 기준) **안정 60 FPS**, 추후 iOS(Metal) 마이그레이션 호환 설계

---

## 1. 엔진 및 필수 패키지 구성

| 패키지 | 권장 버전 계열 | 사용 목적 |
| :--- | :--- | :--- |
| **Universal RP (URP)** | Unity 6 내장 (`17.x`) | 모바일 PBR 렌더링, SRP Batcher, GPU Resident Drawer, 풀스크린 스코프 포스트 프로세싱 |
| **Input System** | `1.11+` (`EnhancedTouch`) | 좌측 플로팅 조이스틱 + 우측 멀티터치 카메라 드래그/줌/격발 동시 입력 처리 |
| **Cinemachine** | `3.x` | TPS 탐사 카메라 → FPS 광학 스코프 → 불릿 캠(3단계 추적) 무중단 블렌딩 전환 |
| **AI Navigation** | `2.x` (`NavMeshSurface`) | 스테이지별 런타임/베이크 NavMesh 순찰, 수색, 경보기 이동 경로 탐색 |
| **Animation Rigging** | `1.3+` | Two-Bone IK 기반 총기 양손 파지 정렬, 상체 조준 회전(Multi-Aim)으로 타사 에셋 호환 극대화 |
| **Addressables** | `2.x` | 스테이지별 대용량 실사 환경/텍스처/총기 프리팹 비동기 로드 및 메모리 해제 |

---

## 2. 폴더 구조 및 Assembly Definition (`.asmdef`) 모듈 설계

외부 Asset Store 패키지가 자체 코드와 섞여 빌드 속도나 유지보수가 저하되는 것을 막기 위해 `Assets/_Project/`와 `Assets/ThirdParty/`를 엄격히 분리합니다.

```text
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Core/                  # SilenceGun.Core.asmdef (이벤트 버스, 오브젝트 풀, 세이브, 설정)
│   │   ├── Player/                # SilenceGun.Player.asmdef (스마트 TPS 이동, 자동 엄폐, 배후 암살)
│   │   ├── Weapons/               # SilenceGun.Weapons.asmdef (탄도 물리, 광학 스코프, Gunsmith 데이터)
│   │   ├── Cinematics/            # SilenceGun.Cinematics.asmdef (불릿 캠 디렉터, 브리핑 Flyover 카메라, 타임스케일)
│   │   ├── AI/                    # SilenceGun.AI.asmdef (4단계 FSM, 시야/청각 센서, 헬멧/래그돌)
│   │   ├── Environment/           # SilenceGun.Environment.asmdef (화물 고리, 배전반, 연료통, 수풀 존)
│   │   └── UI/                    # SilenceGun.UI.asmdef (TPS/스코프 HUD, 조이스틱, BriefingDirector UI, Gunsmith 화면)
│   ├── Data/                      # ScriptableObject 에셋 (WeaponDefinitionSO, WeaponPartSO, MissionBriefingSO 등)
│   ├── Prefabs/
│   ├── Scenes/
│   └── Art/                       # 프로젝트 전용 셰이더(레티클/렌즈/공기 파동), UI 스프라이트
└── ThirdParty/                    # Asset Store 구매/임포트 리소스 전용 격리 폴더
```

### 모듈 의존성 그래프

```mermaid
flowchart TD
    UI["SilenceGun.UI"] --> Core["SilenceGun.Core"]
    UI --> Player["SilenceGun.Player"]
    UI --> Weapons["SilenceGun.Weapons"]
    UI --> Cinematics["SilenceGun.Cinematics"]
    UI --> AI["SilenceGun.AI"]
    Player --> Core
    Player --> Weapons
    Player --> AI
    Weapons --> Core
    Weapons --> Cinematics
    Weapons --> Environment["SilenceGun.Environment"]
    AI --> Core
    AI --> Environment
    Cinematics --> Core
    Environment --> Core
```

- **원칙:** `Core`는 다른 게임플레이 모듈에 의존하지 않습니다. `Player`, `Weapons`, `AI`, `Environment` 간의 강한 결합을 줄이기 위해 **이벤트/인터페이스(`IDamageable`, `INoiseEmitter`, `IAccidentKillSource`)** 중심으로 통신합니다.

---

## 3. 핵심 시스템 기술 구현 명세

### 3.1 단일 카메라 + 풀스크린 광학 스코프 아키텍처
모바일 GPU에서 렌더 텍스처를 2회 그리는 PiP(Picture-in-Picture) 스코프는 Fill-Rate와 배터리에 치명적입니다. 따라서 **단일 메인 카메라의 FOV 축소 + UI/Full-Screen 렌즈 셰이더** 방식을 채택합니다.

- **배율-FOV 변환 공식:** 기준 수직 시야각 $\text{FOV}_0$와 목표 배율 $M$에 대하여:

$$\text{FOV}_{\text{zoom}} = 2 \arctan\!\left(\frac{\tan(\text{FOV}_0 / 2)}{M}\right)$$

- **줌 연동 동적 LOD Bias 보정:** 원거리 적 모델이 저배율용 뭉개진 메시(LOD2)로 보이는 현상을 막기 위해, 스코프 줌 진입 시 `QualitySettings.lodBias = baseLodBias * currentZoom`으로 상향하고 해제 시 원복합니다.
- **레티클 & 거리계 연동:** 스코프 중앙에서 Non-Alloc Raycast를 매 0.1초 주기로 발사해 UI 거리 텍스트(m)를 갱신하고, `ISabotageTarget` 레이어 명중 시 미세한 환경 기믹 하이라이트를 표시합니다.
- **외곽 비네팅 / 굴절 표현:** 스코프 마스크 UI 텍스처 + URP Custom Render Feature(또는 렌즈 굴절/색수차용 경량 포스트 패스)로 60 FPS를 유지하면서 높은 광학 몰입감을 구현합니다.

### 3.2 프레임 분할 탄도 물리 시뮬레이터 (`BallisticsSimulator`)
고속 저격탄이 얇은 히트박스나 화물 고리를 통과(Tunneling)하는 현상을 방지하고, 발사 직후 **불릿 캠 발동 여부를 즉시 판정**합니다.

- **비할당 단계별 레이캐스트 (`Physics.RaycastNonAlloc`):**
  - `FixedUpdate`마다 현재 위치 $\mathbf{p}_t$와 속도 $\mathbf{v}_t$에 중력 가속도 $\mathbf{g}$만 적분합니다(풍향 제외):
    $$\mathbf{v}_{t+\Delta t} = \mathbf{v}_t + \mathbf{g}\,\Delta t, \qquad \mathbf{p}_{t+\Delta t} = \mathbf{p}_t + \mathbf{v}_{t+\Delta t}\,\Delta t$$
  - 선분 $[\mathbf{p}_t, \mathbf{p}_{t+\Delta t}]$에 `RaycastNonAlloc`을 수행해 정확한 충돌 지점·법선·히트박스를 판정합니다.
- **격발 직후 선시뮬레이션 (`PredictTrajectory`):**
  - 발사 버튼을 누른 동일 프레임에 탄환의 실제 궤적과 동일한 $\Delta t$로 최대 사거리(예: 250m)까지 오프라인 시뮬레이션을 1회 실행합니다.
  - 반환된 `PredictedImpactResult`(`HitTarget`, `HitZone`, `IsArmorHelmet`, `IsCriticalGimmick`, `DistanceMeters`, `Points[]`)를 기반으로 `BulletCamDirector`가 불릿 캠 진입 여부를 즉시 결정합니다.
  - `BulletCam`이 발동하면 **예측된 스플라인/포인트 경로**를 따라 탄환 비주얼 프리팹과 추적 카메라가 정밀하게 슬로우모션 연출을 수행하고, 실제 타격 시점에 `ApplyImpact()`를 호출해 시각 결과와 물리 판정을 100% 일치시킵니다.

### 3.3 히트박스, 헬멧 분리 & 래그돌 전환 (`EnemyDamageReceiver` & `HitboxPart`)
- 각 적 캐릭터의 뼈대(`Head`, `Neck`, `Torso`, `Limbs`)에 가벼운 Trigger/Raycast 전용 Collider와 `HitboxPart`(부위 배율 포함)를 부착합니다.
- **헬멧 도탄/관통 분기:**
  - `HitZone == Head && hasHelmet`인 경우 탄환의 `effectivePenetration`과 `helmetArmorThreshold`를 비교합니다.
  - **미달(`penetration < threshold`):** 치명상 대신 헬멧 프리팹을 부모 본에서 분리(`SetParent(null)`)하고 `Rigidbody`를 활성화해 회전 비산시키며, 적은 비틀거림 애니메이션과 함께 경계 상태로 전환합니다.
  - **충족(`penetration >= threshold`):** 헬멧 파손 VFX와 함께 즉시 치명타 래그돌 전환.
- **Animator → Ragdoll 전환:** 평소엔 래그돌 `Rigidbody`들을 `isKinematic = true`로 두어 물리 부하를 없애고, 사망 순간 Animator를 비활성화한 뒤 `isKinematic = false`로 전환하며 충돌 본에 `AddForceAtPosition(bulletDir * impulse, hitPoint, ForceMode.Impulse)`를 적용합니다.

### 3.4 원핸드 스마트 이동 & 자동 엄폐 (`SmartStealthLocomotion`)
- **`CharacterController` 기반 이동:** 경사면, 계단, 벙커 통로에서 물리 떨림 없는 안정적인 반응성을 제공합니다.
- **자동 은신 (`StealthFoliageZone`):** 수풀 Trigger 진입/이탈 카운터를 관리해 겹친 수풀에서도 자세가 깜빡이지 않도록 처리하고, `visibilityMultiplier`를 AI 시각 센서에 전달합니다.
- **자동 엄폐 (`CoverDetector`):** 전방 SphereCast로 `Cover` 레이어 벽면과 법선 벡터($\mathbf{n}$)를 감지해 이동 속도와 각도 조건이 맞을 때 벽면에 부드럽게 스냅시킵니다.
- **컨텍스트 배후 암살 감지:** 매 0.1초 주기로 `OverlapSphereNonAlloc(pos, 1.8f, enemyLayer)`를 확인하고, 적의 전방 벡터와 플레이어 방향의 내적 $\text{dot}(\mathbf{f}_{\text{enemy}}, \mathbf{d}_{\text{toPlayer}}) < -0.35$ 이며 `Alert` 상태가 아닐 때만 `[무소음 암살]` UI 이벤트를 발행합니다.

### 3.5 데이터 주도형 Gunsmith (`WeaponDefinitionSO`, `WeaponPartSO`)
- 총기 기본 사양(`WeaponDefinitionSO`: 탄속, 기본 중력 배율, 소음 반경, 관통력, 호흡 흔들림 계수, 노리쇠 재장전 시간, 작동 방식 `BoltAction / SemiAuto`)과 파츠 4종(`WeaponPartSO`: `Optics`, `Suppressor`, `Barrel`, `StockTrigger`)을 ScriptableObject로 분리합니다.
- **파츠 시각 장착 소켓:** 총기 프리팹 하위에 `MuzzleSocket`, `OpticSocket`, `SuppressorSocket`, `BoltBone`, `LeftHandIKTarget`, `RightHandIKTarget` Transform을 표준화하여 파츠 교체 시 메시 교체와 탄환 발사 위치 갱신이 자동 동기화됩니다.
- **스탯 합산 구조 (`ComputedWeaponStats`):** 기본값에 장착 파츠의 가감치/배율을 적용한 불변 구조체를 생성해 스코프·탄도·소음 AI·UI 스탯 바가 모두 단일 데이터 소스(Single Source of Truth)를 참조합니다.

### 3.6 인터랙티브 작전 브리핑 아키텍처 (`MissionBriefingSO` & `BriefingDirector`)
대용량 동영상(MP4) 컷씬은 Android APK/AAB 용량을 크게 키우고 상호작용을 제한하므로, **경량 2D 기밀 서류/지도 UI + 실시간 3D `Cinemachine` 카메라 Flyover** 구조를 채택합니다.

- **데이터 구조 (`MissionBriefingSO`):**
  - `missionCodeName`, `eraDateLocation`, `commanderLines[]`(타자기 출력 대사 및 짧은 무전 SFX 클립 참조)
  - `intelHotspots[]`: 작전 지도상 UV 좌표, 흑백 정찰 사진 `Sprite`, 배경 스토리 텍스트, 핀 유형(`Target / Alarm / Sabotage`), 연동되는 3D `CinemachineCamera` 포커스 ID
  - `insertionPoints[]`: 침투 시작 거점 이름, 위험도 요약, 씬 내 스폰 포인트 ID
- **실행 흐름 (`BriefingDirector`):**
  - 씬 로드 시 브리핑 상태에서는 `Player` 및 `AI` 업데이트를 일시 대기시키고, 3D 스테이지 상공 프리뷰 카메라를 활성화합니다.
  - 사용자가 지도 핀을 탭하면 `BriefingDirector`가 해당 `CinemachineCamera`로 부드럽게 블렌딩(Live Recon Flyover)하고, 정찰 사진 카드와 텍스트를 띄웁니다.
  - **`[임무 수락]` 기밀 스탬프** 탭(또는 `[브리핑 스킵]`) 시 선택된 `insertionPoint`에 플레이어를 배치하고, 짧은 퀵 Gunsmith 확인 후 즉시 플레이 모드로 전환합니다.

---

## 4. Android 1차 빌드 기준 및 iOS 마이그레이션 호환성 설계

### 4.1 Android 1차 표준 & iOS 무중단 포팅 원칙

1차 개발과 검증은 **Android**에서 수행하되, 추후 iOS 빌드 시 코드/에셋 재작업을 최소화하기 위해 초기 설정부터 양대 플랫폼 공통 표준을 강제합니다.

| 영역 | Android 1차 설정 | 추후 iOS 마이그레이션 호환 규칙 |
| :--- | :--- | :--- |
| **Graphics API** | **Vulkan** 우선 (구형 기기 OpenGLES3 폴백) | 플랫폼 전용 Low-level 셰이더 코드를 배제하고 **표준 URP Shader Graph / HLSL**만 사용하여 **Metal** 전환 시 셰이더 수정 0건 유지 |
| **텍스처 압축** | **ASTC (`6x6` / `4x4`)** 단일 포맷 | Android(Vulkan/GLES3)와 iOS(Metal) 모두 하드웨어 네이티브 지원. 플랫폼 종속 포맷(ETC2/PVRTC) 배제 |
| **Scripting Backend** | **IL2CPP + ARM64** | Google Play 필수 규격이자 iOS AOT 규격과 동일. 초기부터 JIT·동적 리플렉션(`Reflection.Emit`) 금지 규칙 준수 |
| **SDK / OS 기준** | Min SDK **API 26 (Android 8.0)** / Target SDK **API 34~35** | iOS 전환 시 Deployment Target(iOS 15+ 권장)과 Xcode 서명만 별도 구성 |
| **SafeArea & 입력** | New Input System `EnhancedTouch` + `Screen.safeArea` 동적 앵커 | Android 펀치홀/제스처 바와 추후 iOS 노치/다이나믹 아일랜드 자동 대응 |
| **플랫폼 서비스 추상화** | `SilenceGun.Core` 내 `IHapticService`, `ISaveStorage` (`Application.persistentDataPath`), `IPlatformServices` 인터페이스 분리 | `#if UNITY_ANDROID` / `#if UNITY_IOS` 분기를 단일 어댑터 클래스 내부로 격리하여 게임플레이 코드 오염 방지 |

### 4.2 Android 60 FPS 품질 · 성능 예산 기준

| 항목 | 목표 기준 / 설정 |
| :--- | :--- |
| **URP 렌더링 설정** | Forward/Forward+ 경로, **SRP Batcher 활성화**, Depth/Opaque Texture는 스코프 굴절 필요 시에만 제한적 활성화 |
| **GPU Instancing & 드로우콜** | 동일 벙커/식생 프롭 Instancing, **GPU Resident Drawer** 검토, 화면당 SetPass/DrawCall 120 이하 유지 |
| **그림자 / 라이팅** | **Mixed Lighting** + 핵심 동적 오브젝트 중심 실시간 그림자(Shadow Cascades 2단계 이하, 모바일 거리 클램핑) |
| **폴리곤 예산 (LOD)** | 플레이어·총기 LOD0: **15k~25k tris** / 적 군인 LOD0: **8k~12k**, LOD1: **4k**, LOD2: **1.5k** |
| **텍스처 압축 / 해상도** | **ASTC 6x6 / 4x4** (히어로 총기 2048px, 군인 1024~2048px, 일반 프롭 512~1024px) |
| **메모리 / GC Zero** | 탄환, 총알 자국(Decal), 먼지/파편 VFX, 3D 오디오 소스 모두 **`UnityEngine.Pool.ObjectPool<T>`** 재사용 |
| **물리 최적화** | `Fixed Timestep = 0.02s` (50Hz), 불필요한 레이어 충돌 매트릭스 전부 해제 |
