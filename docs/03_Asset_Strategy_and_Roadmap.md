# SILENCE GUN — 실사 3D 에셋 전략 및 개발 로드맵

> **문서 상태:** v1.1 (Android 1차 타겟 및 인터랙티브 브리핑 반영)  
> **참고:** 모든 에셋명과 제작자명은 Unity Asset Store 실사 PBR 카테고리에서 조사된 후보이며, 구매 전 **최신 Unity 6 LTS / URP 호환 여부와 라이선스·가격**을 스토어 페이지에서 최종 확인해야 합니다.

---

## 1. 실사 3D 에셋 선정 및 URP 통합 표준 가이드

### 1.1 URP 머티리얼 전환 체크리스트
Asset Store의 다수 클래식 밀리터리 에셋은 `Built-in Render Pipeline` 표준 머티리얼로 배포됩니다. 임포트 직후 아래 순서로 표준화합니다.

1. `Edit > Rendering > Materials > Convert Selected Built-in Materials to URP` 실행 (`Assets/ThirdParty/` 내 대상 폴더만 선택).
2. 변환되지 않은 커스텀 셰이더(피부, 천, 파티클 등)는 수동으로 `Universal Render Pipeline/Lit` 또는 `Particles/Unlit`으로 교체.
3. PBR 맵 슬롯 검증: `Albedo (sRGB)`, `Normal Map`, `Metallic/Smoothness (Mask)`, `Occlusion (AO)`.
4. 모바일 성능 확보를 위해 4K 텍스처로 들어온 프롭은 Import Settings에서 **Max Size 1024~2048 + ASTC 압축**으로 일괄 조정.

### 1.2 캐릭터 Humanoid Rig & Animation Rigging 통일 규격
서로 다른 제작자의 WW2 군인 모델과 Kubold / Kevin Iglesias 애니메이션 팩을 문제없이 조합하기 위한 규칙입니다.

- 모든 캐릭터 FBX의 Rig 설정을 **`Animation Type: Humanoid` + `Create From This Model`**으로 통일.
- 본 매핑 경고(특히 어깨·손가락·목)가 없는지 Avatar Configure 화면에서 확인.
- 총기 파지 위치가 모델마다 미세하게 다를 때 애니메이션을 새로 만들지 않고, **`Animation Rigging`의 `Two-Bone IK Constraint`**로 왼손/오른손을 총기 프리팹의 `LeftHandIKTarget` / `RightHandIKTarget` 소켓에 자동 흡착.

### 1.3 총기 파츠 모듈화 실무 팁
- **모듈형 리깅 에셋 우선:** 스코프·소음기·노리쇠(`Bolt`)·탄환이 개별 서브메시 또는 본으로 분리된 에셋을 선택하면, Gunsmith 파츠 교체 및 불릿 캠의 노리쇠/탄피 연출을 즉시 구현할 수 있습니다.
- **일체형 총기 에셋 확장:** 만약 원하는 클래식 총기가 일체형 메시로 되어 있다면 Blender에서 스코프 마운트·총구만 간단히 분리하고, Unity 프리팹 하위에 빈 GameObject(`OpticSocket`, `MuzzleSocket`, `SuppressorSocket`)를 배치해 파츠 프리팹을 갈아끼우는 방식으로 해결합니다.

---

## 2. 카테고리별 Unity Asset Store 추천 에셋 리스트

예산과 단계에 맞춰 **무료 프로토타입 트랙**으로 코어 시스템을 먼저 검증한 뒤, **상용 실사 프로덕션 트랙**으로 교체하는 전략을 권장합니다.

### 2.1 무기 (2차대전 / 냉전 클래식 볼트액션 저격총)
| 에셋명 | 제작자 | 특징 및 적합성 |
| :--- | :--- | :--- |
| **Kar98k Sniper Rifle** | AB3DX | **1순위 추천.** 스코프·마운트·소음기·탄환·멜빵 등 **탈부착 모듈형 리깅**, 노리쇠 작동 가능, Built-in/URP/HDRP 지원 |
| **K98 WWII Sniper Rifle / Kar98k Standard** | Creation Wasteland | 실사 비율, 다중 LOD 포함. **모바일 최적화 버전** 별도 존재하여 프레임 예산 관리에 유리 |
| **Gigant Mosin-Nagant sniper rifle** | Black Latter | 2차대전 소련 모신나강 PBR 모델. 챕터 2 주력 총기 후보 |
| **Sniper Rifles v2 (Rigged) - Weapon Pack** | TessaraOxygen | 리깅된 저격총 묶음 팩. 총기 라인업 확장 및 냉전기 후보 검토용 |
| **SniperRifle - WWII** / **Sniper rifle PBR** | Whills / Maksim Bugrimov | 대체 고화질 PBR 클래식 저격총 모델 후보 |

### 2.2 캐릭터 (2차대전 / 냉전 실사 군인)
| 에셋명 | 제작자 | 특징 및 적합성 |
| :--- | :--- | :--- |
| **WW2 German Infantry Soldier** | Szymon Łukaszuk | 사실적인 2차대전 독일군 보병 PBR 모델, 챕터 1·2 적군 적합 |
| **Soldier Russian WWII - WarArm / Soldiers. Pack** | Agarkova_CG | 고증 복장의 소련군/WW2 군인 팩, Humanoid Rig 지원 |
| **WW2 Infantry Soldier B / WW2 German Infantry** | Alpen Wolf / UNIGAME STUDIO | 보초/순찰 병종 바리에이션 확보용 독립 보병 에셋 |
| **PBR Customized Soldier** | Maksim Bugrimov | 장비 커스터마이징 지원. **챕터 3 초기 냉전기** 특수부대/장갑 헬멧병 확장용 |
| *프로토타입 무료 대안* | Mixamo / Unity Starter Assets | Phase 1~2 그레이박스 AI 및 래그돌 물리 검증용 무료 Humanoid |

### 2.3 애니메이션 (은신 · 엄폐 · 소총 이동)
| 에셋명 | 제작자 | 특징 및 적합성 |
| :--- | :--- | :--- |
| **Human Soldier Animations (Free Starter / Full)** | Kevin Iglesias | **프로토타입~프로덕션 겸용 추천.** 무료 스타터 버전으로 검증 후 풀 버전 전환 가능. 앉기·포복·소총 이동 구성 깔끔 |
| **Rifle Animset Pro** | Kubold | 업계 표준급 퀄리티의 소총 로코모션, 조준, 앉아 걷기 모션 세트 |
| **Cover Rifle Animset Pro** | Kubold | **3인칭 자동 엄폐(Auto-Cover)** 시스템과 궁합이 뛰어난 엄폐 이동·피킹 애니메이션 세트 |
| *보조 무료 모션* | Adobe Mixamo | 배후 무소음 암살 테이크다운, 비틀거림, 사망/쓰러짐 보조 클립 수급 |

### 2.4 전장 환경 및 기믹 프롭 (벙커 · 군사기지 · 검문소)
| 에셋명 | 제작자 | 특징 및 적합성 |
| :--- | :--- | :--- |
| **WW2 & Cold War Modular Military Bunker Entrance, Tunnel and Checkpoint** | Super Foundry | **기획 배경과 가장 완벽히 일치.** 2차대전·냉전 지하 터널, 벙커 입구, 국경 검문소 모듈 키트 |
| **Military Base (URP) / Military Bunkers** | DEXSOFT | URP 네이티브 지원 군사기지·벙커 외관/프롭. 야외 철도기지 및 전초기지 구성에 적합 |
| **Military Bunker Construction Pack** | Gabro Media | 콘크리트 벽, 복도, 철제 구조물 모듈 키트. 챕터 2~3 실내외 침투 동선 제작 유리 |
| **Underground - Modular Abandoned Basement & Bunker Environment URP** | Ilumisoft | URP 네이티브 PBR 지하 벙커·파이프·콘크리트 환경. 야간 냉전 첩보 분위기 구현 |

### 2.5 VFX 및 사운드 (타격 · 폭발 · 소음기 · 볼트 장전음)
| 에셋명 | 제작자 | 특징 및 적합성 |
| :--- | :--- | :--- |
| **War FX** (무료) | Jean Moreno | 총구 화염, 연기, 탄착 불꽃, 폭발 VFX의 클래식 무료 팩 (임포트 후 URP Particle 셰이더 변환 필요) |
| **Free Fire VFX - URP** | Vefects | URP 네이티브 화염/폭발 VFX. 연료통 유폭 연출용 |
| **Weapons SFX: Sniper Shots + Reload** | Indiegamemodels | 저격총 격발음(소음/비소음), 노리쇠 장전·탄피 배출 기계음 특화 |
| **Weapon Sound Pack - Sniper: PSG-1** | Catastic | 소음 저격 및 리로드 고음질 사운드 보완용 |
| **Gun Sound Pack / Warfare Sounds** | Gamemaster Audio | 전반적인 환경음, 충격음, 장구류 폴리(Foley), 폭발 사운드 라이브러리 |

> **브리핑 연출용 경량 리소스 팁:** 단파 무전 잡음, 모스부호, 타자기 및 기밀 스탬프 날인 효과음(SFX), 시대 고증 종이 지도·정찰 사진 텍스처는 대용량 동영상이나 고가 패키지 없이 경량 2D 이미지와 짧은 압축 오디오만으로 자체 구성할 수 있어 Android 빌드 용량을 가볍게 유지할 수 있습니다.

> **예산 운용 팁:** 초반에는 Unity 무료 에셋 + Kevin Iglesias Free + War FX로 **핵심 재미와 조작감을 먼저 완성**하고, Unity Asset Store 정기 세일 기간을 활용해 상용 핵심 팩(Kar98k 모듈형, WW2 군인, Kubold Cover, Super Foundry 벙커 등)을 도입하면 초기 비용을 크게 절감할 수 있습니다. (보통 핵심 패키지 일괄 구성 시 수십~백 수십 달러대, 개별 에셋 약 15~60달러 선을 염두에 두시면 됩니다.)

---

## 3. 6단계 개발 로드맵 (Milestones)

| 단계 | 마일스톤 명칭 | 주요 개발 산출물 | 완료 검증 기준 |
| :--- | :--- | :--- | :--- |
| **Phase 1** | **Greybox Core Prototype** | Unity 6 URP 프로젝트 초기화(Android IL2CPP/ASTC 기본 설정), 원핸드 스마트 TPS 이동/자동 엄폐, 풀스크린 광학 스코프 + 탄낙차 + 숨참기, Non-Alloc 탄도 시뮬레이터, 택티컬 불릿 캠 & 래그돌 | 기본 도형(캡슐/큐브) 씬에서 침투 → 조준 → 탄낙차 헤드샷 → 불릿 캠 → 래그돌 루프가 터치/에디터에서 매끄럽게 동작 |
| **Phase 2** | **Stealth AI, Sabotage & Briefing** | 4단계 경계 AI FSM(`Patrol/Suspicious/Searching/Alert`), 시야·청각 센서, 무전병/경보기 차단 로직, 배후 무소음 암살, 화물 고리/배전반/연료통 기믹, **인터랙티브 작전 브리핑 프레임워크 프로토타입(기밀 지도 핀 탐색 + 3D Live Flyover + 임무 수락)** | 브리핑으로 임무를 수락하고 첫 스텔스 1스테이지를 완료 (무경보 `Ghost` 클리어 및 경보 실패/복구 모두 작동) |
| **Phase 3** | **Realistic 3D Asset Integration** | 실사 총기·WW2 군인·벙커 환경 에셋 URP 통합, Humanoid + Animation Rigging IK 연결, 줌 연동 `LOD Bias`, 헬멧 분리 물리 연출, SFX/VFX 결합 | 그레이박스가 실사 3D 전장으로 완전 교체되고, 에디터 및 Android 테스트 기기에서 시각 품질과 기본 프레임 확보 |
| **Phase 4** | **Gunsmith & Stage Production** | 총기 5종·파츠 4종 `ScriptableObject` 데이터 & Gunsmith UI, Chapter 1~3 작전 스테이지 확장, **스테이지별 브리핑 스토리·정찰 사진 데이터 제작**, 서브 챌린지 별점·체크포인트·저장 시스템 | 브리핑 → 작전 클리어 → 재화 획득 → 파츠 개조(탄속/소음/배율/안정성 변화 체감) 메타 루프 완성 |
| **Phase 5** | **Android Optimization & Release (1차)** | Android 실기기 Vulkan **60 FPS**·발열·메모리 프로파일링, ASTC 텍스처/AAB 용량 점검, 터치 감도/Release-to-Fire 옵션 튜닝, Google Play 심의/QA 체크 | 목표 Android 기기에서 발열·프레임 드랍 없이 60 FPS 유지 및 출시 후보 빌드(APK/AAB) 검증 완료 |
| **Phase 6** | **iOS Migration & Expansion (2차)** | Unity `iOS Build Support` 및 Xcode **Metal** 빌드 검증, `Screen.safeArea`/CoreHaptics 플랫폼 어댑터 연결, TestFlight 및 App Store 심의 대응 | 기존 코드/셰이더 재작업 없이 iOS 실기기 60 FPS 빌드 및 배포 준비 완료 |
