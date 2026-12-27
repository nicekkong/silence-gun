# SILENCE GUN (가제)

**제2차 세계대전 말기~초기 냉전기** 유럽 및 동구권 전장을 배경으로 하는 **Android 1차 타겟 (추후 iOS 마이그레이션 호환 설계) 실사 3D 순수 스텔스 저격 액션 게임**입니다. 플레이어는 특수 소음 개조 볼트액션 저격총을 휴대하고 적진에 은밀히 침투하여, 인터랙티브 작전 브리핑으로 임무를 부여받은 뒤 원핸드 스마트 3인칭 이동과 정밀한 1인칭 광학 스코프 탄도 조준, 환경 사보타주, 그리고 택티컬 불릿 캠을 통해 한 발의 흔적도 남기지 않는 작전을 수행합니다.

## Android APK 다운로드 & 설치 (v0.1.0)

- **직접 다운로드 (모바일 원클릭)**: [SilenceGun_Stage01_v0.1.0.apk](https://github.com/nicekkong/silence-gun/releases/download/v0.1.0/SilenceGun_Stage01_v0.1.0.apk) (`ARM64 / IL2CPP / Vulkan+GLES3 / Android 8.0+`)
- **릴리즈 페이지**: [GitHub Releases](https://github.com/nicekkong/silence-gun/releases/latest)
- **모바일 설치 방법**: 안드로이드 기기에서 위 직접 다운로드 링크를 탭해 APK를 받은 뒤 실행하세요. 최초 설치 시 **설정 → 알 수 없는 앱 설치 허용**을 켜면 설치됩니다.
- **ADB 설치 (PC 연결 시)**:
  ```bash
  adb install -r SilenceGun_Stage01_v0.1.0.apk
  ```

### 에셋 크레딧 (라이선스)
- **WW2 US Army Ranger** by `Tactical_Beard` (Sketchfab, CC-BY 4.0)
- **WW2 Panzergrenadier 2k (CC0)** by `britdawgmasterfunk` (Sketchfab, CC0 / CC-BY metadata)
- **환경 · 벙커 · 프롭 · HDRI**: Poly Haven (CC0)
- **캐릭터 리깅 · 애니메이션 17종**: Adobe Mixamo

## 핵심 스펙 요약

| 항목 | 확정 사양 |
| :--- | :--- |
| **타겟 플랫폼** | 1차: Android (가로 모드, 60 FPS 목표) / 추후 iOS 마이그레이션 호환 설계 |
| **장르** | 3D 전술 순수 스텔스 저격 (TPS 침투 + FPS 광학 스코프) |
| **배경 / 시대** | 제2차 세계대전 말기(1943~1945) ~ 초기 냉전기(1950~1960년대) |
| **엔진 / 렌더 파이프라인** | Unity 6 LTS (`6000.0.x`) + Universal Render Pipeline (URP) |
| **개발 전략** | 코어 시스템 자체 C# 구현 + Unity Asset Store 실사 PBR 3D 에셋 결합 |
| **표현 수위 / 심의 목표** | 택티컬 외부 임팩트 연출 (X-Ray 장기/골격 배제, 15세 이용가 친화) |
| **코어 특징** | 인터랙티브 작전 브리핑, 원핸드 스마트 TPS 이동, 풀스크린 광학 스코프, 경량 탄도학(탄낙차·호흡), 순수 소음 잠입 AI, 환경 기믹 사고사, 4슬롯 Gunsmith |

## 프로젝트 문서 안내

1. **[01_GDD_Master_Design.md](docs/01_GDD_Master_Design.md)**  
   마스터 게임 기획서. 4대 핵심 재미 기둥, 코어 루프, 2-Mode 모바일 조작(TPS 스마트 침투 / FPS 광학 스코프), 경량 탄도학, 클래식 소음 저격총 5종 및 파츠 개조(Gunsmith), 택티컬 불릿 캠, 4단계 스텔스 AI, 환경 기믹, **인터랙티브 작전 브리핑 및 3개 챕터 스토리 구성안**을 다룹니다.
2. **[02_Unity_Technical_Architecture.md](docs/02_Unity_Technical_Architecture.md)**  
   Unity 6 LTS + URP 기술 아키텍처 명세. 필수 패키지, Assembly Definition(`.asmdef`) 모듈 구조, 단일 카메라 FOV 줌 + 동적 LOD Bias 설계, Non-Alloc 프레임 분할 탄도 시뮬레이터, 헬멧 분리·래그돌 전환, ScriptableObject 기반 총기·브리핑 데이터, **Android 1차(Vulkan) 빌드 기준 및 iOS(Metal) 마이그레이션 호환성 설계**를 정의합니다.
3. **[03_Asset_Strategy_and_Roadmap.md](docs/03_Asset_Strategy_and_Roadmap.md)**  
   실사 3D 에셋 전략 및 개발 로드맵. URP 머티리얼 전환 체크리스트, Humanoid Rig & Animation Rigging IK 통일 규격, 카테고리별 추천 Unity Asset Store 에셋(무료 프로토타입 / 상용 프로덕션) 및 브리핑 경량 리소스, **Phase 1~6 개발 마일스톤(Android 1차 출시 + iOS 확장)**을 정리합니다.

## 예정 워크스페이스 구조 (Phase 1 착수 시)

문서 검토가 완료되면 아래 구조로 Unity 6 LTS 프로젝트를 초기화할 예정입니다.

```text
silence_gun/
├── README.md
├── docs/
│   ├── 01_GDD_Master_Design.md
│   ├── 02_Unity_Technical_Architecture.md
│   └── 03_Asset_Strategy_and_Roadmap.md
└── UnityProject/                  # Phase 1에서 생성 예정
    ├── Assets/
    │   ├── _Project/              # 자체 C# 코드, ScriptableObject, 프리팹, UI, 씬
    │   └── ThirdParty/            # Asset Store 외부 리소스 격리 저장
    ├── Packages/
    └── ProjectSettings/
```
