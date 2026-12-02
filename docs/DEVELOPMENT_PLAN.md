# 단계별 개발 계획 및 Phase 0 분석

기준일: 2026-12-02 (Asia/Seoul)

폴더·씬 규칙 후속 적용: [PROJECT_CONVENTIONS.md](PROJECT_CONVENTIONS.md)의 번호형 구조와 Intro/Main 진입 흐름을 사용한다. [PACKAGES.md](PACKAGES.md)에 선별 패키지의 설치·검증 상태를 기록한다.

후속 진행: 사용자 요청에 따라 MySecretBistro2를 참고하여 DefenceAI의 기본 구조·데이터·로컬 저장을 구현했다. [FOUNDATION.md](FOUNDATION.md)에 현재 구현과 사용법을 기록한다. 아래 Phase 0 조사/완료 기록은 당시 상태이며 이후 모든 Phase를 완료했다는 의미가 아니다.

이 문서는 현재 프로젝트에서 확인한 사실과 향후 작업을 구분한다. Phase 0의 산출물은 문서이며 게임 기능 구현, 폴더 재배치, 패키지 설치·업데이트는 포함하지 않는다. 다음 Phase는 결과 보고 후 사용자의 지시를 받아 진행한다.

## 1. 프로젝트 조사 결과

| 확인 대상 | 실제 확인 결과 | 근거 |
|---|---|---|
| Unity 버전 | 6000.3.21f1, revision c02631ffc030 | `ProjectSettings/ProjectVersion.txt` |
| 임시 제품명 | DefaultCompany / defenceai_temp | `ProjectSettings/ProjectSettings.asset` |
| 렌더링 | URP 17.3.0, 기본 Graphics 참조는 PC_RPAsset | `Packages/manifest.json`, `GraphicsSettings.asset`, RPAsset `.meta` GUID |
| 품질 | Mobile / PC 두 프로필, Android·iPhone 기본은 Mobile(0), 현재 품질 인덱스는 PC(1) | `ProjectSettings/QualitySettings.asset` |
| Mobile URP | RenderScale 0.8, HDR 켜짐, MSAA 값 1, 주광원 그림자 1024, 추가 광원 그림자 꺼짐, SRP Batcher 켜짐 | `Assets/Settings/Mobile_RPAsset.asset` |
| 씬 | SampleScene 1개가 빌드 목록에 활성화 | `Assets/Scenes/SampleScene.unity`, `EditorBuildSettings.asset` |
| 씬 내용 | Main Camera, Directional Light, Global Volume. 카메라 `orthographic: 0` | SampleScene YAML |
| 입력 | Input System 1.20.0, `activeInputHandler: 1`, 전역 inputactions 등록 | manifest, Player 설정, EditorBuildSettings |
| 입력 액션 | Player(Move·Look·Attack 등), UI 기본 액션. 왕국 배치·핀치 전용 맵 없음 | `Assets/InputSystem_Actions.inputactions` |
| 화면 방향 | `defaultScreenOrientation: 4`, 세로·거꾸로 세로·좌우 가로 자동 회전 플래그 모두 1 | `ProjectSettings/ProjectSettings.asset` |
| Android | 최소 SDK 25, 대상 SDK 값 0, architecture 값 2, scriptingBackend 값 1 | 동일 파일의 직렬화 값; 실제 디바이스 빌드 검증 전 |
| iOS | 목표 OS 문자열 15.0 | 동일 파일 |
| 사용자 코드 | 템플릿 Readme.cs / Editor/ReadmeEditor.cs 두 파일 | `Assets/TutorialInfo/Scripts/` 읽기 및 Assets 파일 목록 |
| 게임 구현 | `_Game`·게임 전용 코드·사용자 asmdef·게임 테스트 없음 | Assets 전수 파일 목록 |
| 기존 규칙·문서 | 프로젝트 및 확인한 상위 경로에 기존 AGENTS.md 없음, docs 없음 | 파일 목록 및 상위 파일 확인 |
| Git | HEAD 커밋 없음, 추적 파일 없음, 기존 Unity 파일이 모두 미추적, `.gitignore` 없음 | `git ls-files`, `git status --short`, `git rev-parse --verify HEAD`, 파일 존재 검사 |

현재 상태는 초기 URP 템플릿으로 판단한다. ReadmeEditor의 튜토리얼 제거 기능을 실행하지 않았고 에셋·씬·패키지를 삭제하지 않았다. 기본 카메라와 회전 플래그는 요구하는 쿼터뷰·모바일 가로 화면 구성을 아직 충족하지 않으므로 Phase 1에서 별도 적용·검증한다. 설치 패키지 목록만으로 실제 실행 호환성이나 컴파일 성공을 주장하지 않는다.

### 1.1 설치 패키지와 도입 검토

| 패키지 | 관찰된 버전 / 출처 | Phase 0 검토 |
|---|---|---|
| URP | 17.3.0 / 직접 의존성 | 기존 설정 보존, 모바일 품질은 측정 후 조정 |
| Input System | 1.20.0 / 직접 | Phase 1에 활용 가능, 전용 액션 설계 필요 |
| Unity Test Framework | 1.6.0 / 직접 | 첫 구현부터 EditMode·PlayMode 검사 |
| AI Navigation | 2.0.14 / 직접 | 설치되어도 일반 적 NavMeshAgent 채택 근거는 아님; 임의 제거 금지 |
| Burst | 1.8.30 / lock의 간접 의존성 | 최적화 후보, 실제 코드 도입 시 직접 의존성 승격 필요성을 검토·보고 |
| Collections | 2.6.8 / 간접 | Native 저장소 후보, 동일 원칙 |
| Mathematics | 1.3.3 / 간접 | 수치 연산 후보, 동일 원칙 |
| Performance Testing | 3.5.0 / 간접 | 성능 자동화 활용 전 설치 경로·테스트 참조 확인 |
| uGUI / Timeline / Visual Scripting | 2.0.0 / 1.8.12 / 1.9.12, 직접 | 기존 템플릿 패키지 유지, 필요할 때만 사용 |
| Multiplayer Center / Collab Proxy | 1.0.1 / 2.12.4, 직접 | 설치 상태가 온라인 전투·서버 도입 결정은 아님 |
| IDE 연동 | Rider 3.0.40, Visual Studio 2.0.26 | 기존 도구 유지 |
| UniTask / R3 / VContainer / DOTween / Addressables / Entities | manifest·lock·Assets 검색에서 확인되지 않음 | 추천 스택 또는 후보일 뿐, 이번 작업에서 추가하지 않음 |

Jobs는 Unity 엔진 기능과 설치된 관련 패키지를 함께 검토한다. 추천 스택을 모두 설치하는 초기 작업을 만들지 않는다. 외부 라이브러리가 필요한 이유, 대안, 버전/플랫폼/IL2CPP 호환성, 어셈블리·빌드 영향을 먼저 보고한다. 초기 DI는 명시적 객체 구성, 비동기는 필요한 범위의 기본 수단으로 시작하는 것을 제안한다.

### 1.2 실행 환경 확인과 한계

이 PC의 `C:/Program Files/Unity/Hub/Editor/6000.3.21f1` 설치와 AndroidPlayer, WebGLSupport, windowsstandalonesupport 모듈 디렉터리를 확인했다. 같은 위치에서 iOS 모듈은 확인되지 않았다. 조사 시 Unity 프로세스는 조회되지 않았다. 라이선스, Android SDK/NDK 실행 가능 여부, 연결된 기기, iOS용 Mac/Xcode 환경은 검증하지 않았다.

문서 작업이므로 Unity를 실행하여 재임포트·컴파일·씬 실행을 수행하지 않았다. 기존 프로젝트가 컴파일된다고 판정하지 않는다. 게임 로직·성능 씬이 없어 500/1,000/2,000마리 성능 측정도 하지 않았다. iOS 실기기 측정은 별도 빌드 환경이 필요하다.

Git 비교 기준이 없는 초기 상태이므로 기존 미추적 파일을 이번 작업에서 생성한 파일로 취급하지 않는다. 향후 추적 시작 전에 Unity용 `.gitignore`와 초기 커밋 범위를 검토할 필요가 있다. Phase 0에서는 Git 설정·인덱스·커밋을 변경하지 않는다.

## 2. Phase 0 작업 계획과 산출물

수행 순서: 원문 요구사항 확인 → 프로젝트/패키지/씬/규칙 조사 → 확정 기획과 설계 제안 분리 → 구조·성능·개발 계획 작성 → 문서 검증 → 결과 보고 후 대기.

| 추가 파일 | 역할 |
|---|---|
| [GAME_DESIGN.md](GAME_DESIGN.md) | 확정 기획·MVP 경계·미확정 항목 |
| [ARCHITECTURE.md](ARCHITECTURE.md) | 계층·데이터 소유권·그리드·공성·대규모 연산·저장 계약 제안 |
| [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md) | 현황 근거·단계별 작업/검증/진입 조건 |
| [PERFORMANCE_PLAN.md](PERFORMANCE_PLAN.md) | 규모별 시나리오·측정 방법·실기기 합격 기준 후보 |
| [AGENTS.md](../AGENTS.md) | 공통 개발 절차·변경 범위·테스트·보고 규칙 |

## 3. 단계별 구현과 완료 기준

아래 순서는 원문의 Phase 0~10을 유지한다. 각 단계 안에서도 최소 기능 단위로 분석·계획·구현·검증·보고를 반복한다. 전체 Phase나 전체 게임을 한 번에 구현하는 지시로 해석하지 않는다.

| 단계 | 선행 조건 | 구현 범위 | 완료 근거 / 다음 단계로 넘길 조건 |
|---|---|---|---|
| Phase 0 분석·기반 설계 | 원문과 프로젝트 접근 | 문서 5개, 패키지·아키텍처·성능 전략 검토 | 현황과 제안 구분, 범위 밖 변경 없음, 결과 보고 후 다음 지시 대기 |
| Phase 1 그리드·입력 | Phase 0 검토 후 진행 지시 | 좌표 변환·셀·점유·배치 검증, 고정 쿼터뷰, 터치/PC 어댑터, 별도 테스트 씬 | 음수·경계·비정사각 회전·점유 중복 테스트, UI 입력 충돌 확인, 가로 화면·카메라 확인 |
| Phase 2 대규모 이동 프로토타입 | 그리드와 최소 테스트 씬 | 임시 본부·적 생성, 연속 유닛 데이터, 공유 Flow Field, Spatial Grid, 계측 | 500/1,000/2,000 이동 기록, 씬/설정/시드 재현, 렌더 제외·포함 비교, 실제 미측정 기기는 미검증 표시 |
| Phase 3 건설·공성 | Phase 2 경로 기준 구현 | 배치·이동·연속 성벽·자동 연결·HP·파괴·필드 갱신 | 닫힌 성벽 허용, 우회/공성 선택, 살아 있는 벽 관통 0, 실패한 이동 원자성, 파괴 후 이동 재개 |
| Phase 4 타워·전투 | Spatial·Unit·건물 피해 | 궁수·대포·빙결, 타깃 탐색 분산·유지, 광역/감속·사망·처치 보상 | 범위/세대 검증, 동시 피해의 중복 사망·보상 없음, 다수 타워/밀집 성능 기록 |
| Phase 5 웨이브·게임 흐름 | 전투 생명주기 | 생성 그룹·침공 방향·일반 자동 시작·보스 수동 시작·승패·재도전, 보스 1종의 최소 고유 행동 | 상태별 명령 검사, 생성 대기 중 조기 승리 없음, 본부 파괴 패배, 보스만 남은/일반 적이 남은 조건 구분 |
| Phase 6 경제·영구 성장 | 건설·결과·성장 조건 | 생산 시설 3종, 자원·작업 일꾼·강화·본부 1~2·영토·복구 | 자원 부족/음수/중복 지출 차단, 무료 이동 보존, 보스 조건, 최소 경제 복구, 재실행 가능한 시간 작업 |
| Phase 7 병력·스킬 | 전투·경제·생산 예약 | 병영·보병 1종·집결·자동 전투·재생산, Meteor·EmergencyRepair | 전투 중 집결·스킬·쿨타임·회복 상한 검증, 피해와 VFX 분리 |
| Phase 8 UI·플레이 통합 | 각 기능의 명령 API | HUD·건설 메뉴·건물 상세·웨이브·스킬·결과, 10웨이브 플레이 | 모바일 가로 화면·안전 영역·터치, 건설→전투→복구→성장의 전체 루프, 보스/패배 재도전 |
| Phase 9 저장·서버 | Save 스키마·중단 정책·API 계약 결정 | DTO·임시 로컬 백업·인증·저장/복원·시간·오프라인·재시도·충돌 | 반복 요청/역순/충돌/계정 전환/손상/마이그레이션 테스트, 서버 시간 정산 중복 없음 |
| Phase 10 최적화·안정화 | 통합 MVP와 지정 기기 | CPU/GPU·GC·메모리·발열·장시간 전투·저장 안정성 | 합의한 기기/부하/기준에 따른 결과 보고, 500 MVP 및 2,000 확장 목표 상태 별도 판정 |

성능 검증은 Phase 10까지 미루지 않는다. Phase 2부터 각 기능 추가 때 같은 재현 시나리오로 회귀를 확인한다. 2,000마리 목표의 미달을 숨기거나 모바일 측정 없이 데스크톱 수치를 합격으로 대체하지 않는다.

### 3.1 순서 사이의 최소 선행 기능

- Phase 2의 장애물·본부·적은 테스트 데이터다. 건설 경제나 영구 저장을 함께 구현하지 않는다. 완전 공성은 Phase 3, 비용 모델 비교는 Phase 2부터 시작한다.
- Phase 3의 배치 권한은 Preparation만 허용하는 최소 상태 가드로 두고 전체 상태기는 Phase 5에서 완성한다.
- Phase 4의 처치 보상은 중복 정산을 검증할 최소 자원 원장으로 시작한다. 생산·가격·일꾼·오프라인 경제는 Phase 6/9 범위다. 피해/사망·보상 분리는 처음부터 보존한다.
- Phase 5의 10웨이브 설정과 보스 1종은 임시 밸런스로 검증하고 Phase 8에서 전체 플레이 조정한다. 서버 구현 전에 BattleId·침공 계획·보상 정산 경계와 앱 종료 후보를 검토한다.
- Phase 6의 시간 작업에는 시간 제공 경계와 테스트용 시계를 먼저 사용한다. 실제 서버 시간 연동과 오프라인 지급은 Phase 9에 연결한다.
- 영구 성장의 뜻은 전투 후에도 상태가 유지된다는 것이다. 앱 종료 후 저장 복원 완성은 Phase 9이며 그 전 상태를 최종 영속성 구현으로 보고하지 않는다.

## 4. 다음 작업 제안: Phase 1 최소 단위

다음 지시를 받으면 먼저 좌표/점유 코어와 EditMode 테스트를 구현하는 것을 제안한다. 범위는 Config로 크기·원점을 받는 Grid, World/Grid 변환, 셀 조회, 회전 footprint 검증, 실패 시 상태를 보존하는 점유 변경이다. 이후 별도 작업으로 쿼터뷰·입력·미리보기 테스트 씬을 연결한다.

첫 단계에서 아래 사항을 명시한다.

1. 원점·좌표·경계·회전 기준 규약과 테스트용 맵 제안값. 기획 크기 확정으로 취급하지 않는다.
2. 실제 필요한 Domain/Application/Presentation/테스트 asmdef 최소 집합과 참조 방향.
3. 기존 SampleScene·InputSystem_Actions를 보존하면서 별도 테스트 에셋을 추가할 범위.
4. Unity 6000.3.21f1의 컴파일, EditMode 테스트, 이어서 카메라/입력 PlayMode 검증 방법.

현재 Phase 0 요청만으로 이 구현을 시작하지 않는다.

## 5. 테스트 범위

| 종류 | 필수 검증 내용 | 도입 단계 |
|---|---|---|
| EditMode | 좌표 변환, 회전 footprint, 경계/점유/배치, 자원 생산·소비, 건설·강화 조건, 승패·보상, Save 마이그레이션 | 기능 도입 때 |
| PlayMode | 실제 배치·이동·입력, 유닛 이동, Flow Field 교체, 공성/벽 파괴, 타워·광역, 상태 전이, 저장/복원 | Phase 1부터 점진적 |
| Performance | 500/1,000/2,000 이동, 타워·밀집, 대량 파괴 갱신, 광역 사망, 렌더/애니메이션, 장시간·메모리·GC | Phase 2부터 |

테스트는 구현을 그대로 복제하지 않고 외부에서 보장해야 하는 규칙을 검증한다. 테스트 시드·데이터·Unity/패키지 버전·플랫폼·실행 명령·로그/결과 위치를 함께 기록한다. 실행 불가 시 사유와 미검증 항목을 적고 성공으로 보고하지 않는다.

## 6. 결정이 필요한 사항

| 결정 | 검토 시점 / 영향 |
|---|---|
| 성능 기기·합격 기준·테스트 부하 | 첫 모바일 판정 전, 구매 또는 특정 기기 확정은 별도 |
| 공성 비용·필드 갱신 방식 | Phase 2~3, 이동/건물/전투 결합 최소화 |
| 공사·잔해·복구 중 점유와 가동 | Phase 3~6, 유닛 관통/끼임과 생산 일관성 |
| WaveWarning 편집 권한·동시 승패 우선순위 | Phase 5, 명령 가드·보상 정산 |
| 본부 이동/철거·실패 자원 손실·최소 경제 보장 | Phase 3~6, 진행 불능 방지 |
| 데이터 테이블 저장 형식 | 첫 Config 로더 구현 전, 로직은 형식 독립 |
| 전투 중 종료 복원 | Phase 5 후보 검토, Phase 9 구현 전 확정 |
| 서버/인증/시간·충돌 정책 | Phase 9 계약 전, 실제 서비스 연결 필요 |
| Native/Jobs/Burst·직접 패키지 참조·GPU Animation | 측정으로 이익 확인 후 변경 영향 보고 |
| Git 초기 추적·ignore | 후속 저장소 관리 작업에서, 현재 미추적 원본 보존 |

## 7. Phase 0 완료 보고 기록

추가 범위는 문서 5개다. 기존 코드·씬·프로젝트 설정·패키지·에셋 구조에 대한 의도된 변경은 없다. 주요 결정은 계층별 소유권, 공유 경로와 실제 통과 검사의 분리, 중앙 Tick/연속 데이터, 스냅샷 렌더링, 단계별 측정 우선이다. 구체 기술 선택은 검증할 제안으로 남긴다.

컴파일·EditMode·PlayMode·성능 테스트는 **미실행**이다. 문서 변경에 컴파일할 신규 코드가 없으며 기능·부하 씬도 아직 없다. 기능 정확성·실기기 성능·서버 안정성은 미검증 상태다.

정적 검증 결과: 문서 5개의 로컬 링크 대상 존재, 코드 블록 짝, UTF-8 읽기 시 대체 문자 없음, 줄 끝 공백 검사를 통과했다. 원문과 대조하여 MVP 경계·주요 검토 항목·미확정 사항의 구분을 검토했다. 작업 전후 `Assets`·`Packages`·`ProjectSettings`의 총 60개 파일을 SHA-256으로 비교했으며 변경·추가·삭제가 없었다. 이 결과는 문서 작업의 범위 보존을 확인한 것이며 게임 동작 검증이 아니다.
