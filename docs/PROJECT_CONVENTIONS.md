# 폴더·씬·코드 규칙

기준일: 2026-12-02. 이번 사용자 요청으로 채택한 DefenceAI 규칙이다. Phase 0의 `_Game` 폴더 초안보다 이 문서의 실제 경로를 우선한다.

## 참고 근거

두두레 원본 `DudureOrigin`은 Cocos 프로젝트다. Unity에 적용할 폴더·씬 규칙은 포팅 프로젝트 `MySecretBistro2`의 실제 Assets 구성, EditorBuildSettings, GameDefine, GameManager, MainSceneBindings, `ai/ARCHITECTURE.md`, `ai/CODING_STYLE.md`에서 가져왔다. 두 참고 프로젝트는 읽기 전용이며 작업 대상은 DefenceAI다.

채택: 번호형 에셋 분류, Intro/Main 역할 분리, 이름으로 씬 식별, 명시적인 초기화 인자, 세션 수명과 씬 수명 분리, Runtime/Editor/Tests 분리, C# 명명 규칙. 조정: DefenceAI의 Domain/Application/Infrastructure 어셈블리 경계는 유지하고 전역 Manager.Instance 접근은 도입하지 않는다. 식당 게임·2D Spine·광고·결제·원본 서버 기능은 가져오지 않는다.

## 폴더 규칙

| 경로 | 용도 |
|---|---|
| `Assets/01_Scenes/` | 제품 씬 `01_Intro`, `02_Main` |
| `Assets/01_Scenes/Tests/` | Foundation 등 독립 기능 검증 씬, 제품 빌드에서 비활성 |
| `Assets/01_Scenes/Templates/` | 보존한 SampleScene 등 템플릿, 제품 빌드에서 비활성 |
| `Assets/02_Scripts/Core/` | 엔진 독립 Domain·Config·Runtime·DTO·규칙 |
| `Assets/02_Scripts/Application/` | 명령·세션·저장/시간 포트 |
| `Assets/02_Scripts/Infrastructure/` | 파일·JSON·시간·향후 서버 어댑터 |
| `Assets/02_Scripts/Runtime/Bootstrap/` | Unity 구성 지점·씬 전환·씬 바인딩 |
| `Assets/02_Scripts/Tests/{EditMode,PlayMode}/` | 자동 테스트 |
| `Assets/03_Prefabs/` | World·Building·Unit·UI 등의 프리팹. 필요한 하위 폴더만 생성 |
| `Assets/04_Models/` | 3D 원본 모델 |
| `Assets/05_Art/` | 텍스처·아이콘·UI 이미지 |
| `Assets/06_Animations/` | 애니메이션/컨트롤러 |
| `Assets/07_Materials/` | 머티리얼 |
| `Assets/08_Audio/` | 음원·믹서 |
| `Assets/09_Shaders/` | 프로젝트 셰이더·Shader Graph |
| `Assets/10_Fonts/` | 폰트 |
| `Assets/11_Plugins/` | UPM이 아닌 외부 에셋. 공급자 구조·라이선스 보존 |
| `Assets/11_Plugins/NuGet/` | R3 및 .NET 의존성. 루트 Assets의 NuGet.config/packages.config로 복원·버전 관리 |
| `Assets/12_Addressables/` | 실제 Addressable 콘텐츠를 분류할 위치. 그룹 설정 파일과 구분 |
| `Assets/13_Input/` | InputAction 등 입력 에셋 |
| `Assets/21_Lighting/` | 공용 라이팅/Volume 프로필. 씬에 종속된 베이크 파일은 해당 씬 기준으로 관리 |
| `Assets/Resources/Data/` | 부팅에 필요한 작은 로컬 기본 데이터. 현재 foundation-demo.json |
| `Assets/Settings/` | 기존 URP 프로젝트 설정 에셋, 호환성 보존을 위해 유지 |
| `Packages/` | manifest/lock으로 버전을 관리하는 UPM 패키지 |
| `docs/` | 기획·설계·규칙·검증 기록 |

비어 있는 콘텐츠 폴더는 `.gitkeep`과 Unity `.meta`로 유지한다. 97_ETC 같은 포괄 폴더는 용도가 불분명해 도입하지 않는다. `Plugins`, `Resources`, `Editor` 등 Unity 예약 폴더는 의미를 존중한다. 플러그인이 특정 위치를 요구할 때만 예외 경로를 쓰고 이유를 기록한다. 기존 TutorialInfo/Readme는 템플릿 예외로 남긴다.

코드 폴더는 타입 역할에 따라 배치하되 어셈블리 경계를 우선한다. Runtime 안에 넣었다는 이유로 Domain을 Unity에 결합하지 않는다. 향후 Presentation/Simulation은 필요할 때 독립 경계로 추가한다. 설정 데이터·런타임 상태·Save DTO는 같은 직렬화 객체를 공유하지 않는다.

에셋 이동/이름 변경은 GUID를 보존한다. 에디터 사용 중에는 AssetDatabase 이동을 우선하고, 에디터가 닫힌 경우 파일/폴더와 `.meta`를 함께 이동한다. 이동 후 문자열 경로·씬/프리팹 참조·테스트·문서를 갱신한다. Library/PackageCache를 직접 수정하거나 참고 프로젝트의 에셋을 대량 복사하지 않는다.

참고 프로젝트의 생성 파일 제외 원칙을 `.gitignore`에도 적용한다. Library/Temp/Logs/UserSettings/빌드/테스트 결과와 생성 솔루션은 제외하고 Assets·`.meta`·ProjectSettings·manifest·packages-lock은 추적 대상에 남긴다. 기존 로컬 파일은 삭제하지 않는다. 공급자 DLL과 프로젝트용 VS Code 설정은 일괄 제외하지 않는다.

## 씬 규칙

| 씬 | 책임 / 수명 |
|---|---|
| `01_Intro` | AppRoot 생성 → 설정·유저 세션 로딩 → Main 전환. 초기화 실패 시 오류를 남기고 진행 중단 |
| `02_Main` | World/UI/Runtime/Lighting 루트. MainSceneBindings로 이미 로드된 세션을 주입받음 |
| `Tests/Foundation` | 씬 내부 FoundationBootstrap으로 데이터·저장 독립 검사. 제품 시작점이 아님 |

활성 빌드 목록의 첫 두 씬은 Intro, Main 순서다. 테스트·템플릿 씬은 비활성으로 둔다. 씬 전환 코드는 숫자 인덱스를 하드코딩하지 않고 `GameSceneNames`를 사용한다. 파일의 `01_`, `02_`는 역할/정렬 이름이며 API의 고정 인덱스가 아니다.

AppRoot의 GameEntryPoint가 세션 소유 객체를 DontDestroyOnLoad로 유지한다. Main 씬에는 두 번째 세션/저장소를 만들지 않는다. 중복 AppRoot는 새 세션을 만들기 전에 제거한다. 전환은 한 번만 시작하며 반복 시작 호출은 같은 Task를 기다린다. 로딩 완료 후 MainSceneBindings에 명시적으로 세션을 전달한다. 영구 루트는 Main의 Transform·UI 등 씬 객체를 필드로 보관하지 않는다.

씬 바인딩은 준비 전 입력을 허용하지 않고, 씬 종료 시 구독/콜백/씬 참조를 해제한다. 계정 변경은 기존 화면 정리와 ShutdownAsync 완료 후 새 세션을 여는 별도 흐름으로 구현한다. 현재는 최초 Intro→Main 연결만 구현했으며 로그인·로그아웃·Intro 재진입·씬 페이드는 구현하지 않았다. UniTask 취소는 진행 중인 Unity 씬 로드 자체를 되돌리는 기능이 아님을 유의한다.

Main을 단독으로 실행하면 세션은 자동으로 생성되지 않는다. 정상 확인은 Intro에서 Play한다. 에디터 메뉴 `DefenceAI/Use Intro as Play Start Scene`으로 플레이 시작 씬을 지정할 수 있다. 자동 테스트에서는 이 설정 대신 테스트 전용 초기화를 사용한다.

`DefenceAI/Setup Intro and Main Scenes`는 없는 씬만 생성하고 기존 씬 내용을 덮어쓰지 않는다. 미저장 씬이 있으면 먼저 저장하도록 중단한다. `DefenceAI/Create Foundation Scene`은 이동된 Tests 경로를 사용한다. 생성된 Main은 카메라·광원·역할 루트만 있는 기본 씬이며 완성된 게임 화면이 아니다. 카메라의 초기 위치/정사영 크기는 편집용 값이고 확정 게임 밸런스가 아니다.

## C#·초기화 규칙

- 타입·메서드·프로퍼티·상수: PascalCase. 매개변수·지역 변수: camelCase. private 필드: `_camelCase`.
- Inspector 참조는 `[SerializeField] private`, 인터페이스는 `I` 접두사, 비동기 메서드는 `Async` 접미사.
- 시간 단위는 `Ms`, `Sec` 등으로 이름에 표시한다. 로컬 시계와 서버 시간을 구분한다.
- 메서드/생성자 선언이 들여쓰기 포함 120자 이내면 한 줄, 초과하면 인자를 한 줄씩 나눈다. 기존 무관한 코드를 이 규칙만으로 일괄 정리하지 않는다.
- 일반 클래스는 생성자, MonoBehaviour는 Inspector/Initialize로 의존성을 받는다. UI는 행위 입력만 전달하며 보상·비용·최종 상태를 결정하지 않는다.
- Unity 비동기 작업에는 UniTask를 사용할 수 있다. Domain/Application·파일 저장의 표준 Task는 유지하며 종료 Flush가 PlayerLoop를 기다리는 구조로 바꾸지 않는다.
- 씬 객체의 비동기 작업에는 파괴/취소 수명을 연결한다. async void는 Unity 이벤트 진입점에서만 쓰고 예외를 처리한다. UniTask를 여러 번 await해야 하면 Task 등 공유 가능한 완료 객체로 명시적으로 변환한다.
- Runtime 코드에서 UnityEditor를 참조하지 않는다. Editor와 테스트 asmdef를 분리한다. 필요한 기능 없이 Manager·인터페이스·빈 시스템을 미리 만들지 않는다.

## 이번 이동 내역

`_Game/Core,Application,Infrastructure`는 `02_Scripts` 아래 같은 계층으로, `_Game/Bootstrap`은 `02_Scripts/Runtime/Bootstrap`으로, `_Game/Tests`는 `02_Scripts/Tests`로 이동했다. `_Game/Scenes`는 `01_Scenes/Tests`, `_Game/GameData`는 `Resources/Data`로 이동했다. 기존 `Assets/Scenes`는 `01_Scenes/Templates`, 루트 InputSystem_Actions는 `13_Input`으로 이동했다. 코드 네임스페이스·asmdef 이름·이동한 에셋의 GUID·저장 위치·SaveVersion은 유지한다.

설치 패키지와 채택/보류 근거는 [PACKAGES.md](PACKAGES.md), 기반 저장 계약은 [FOUNDATION.md](FOUNDATION.md)를 따른다.
