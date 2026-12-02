# 패키지 채택 기록

기준일: 2026-12-02. 사용자의 “두두레에서 괜찮은 패키지도 가져오기” 요청에 따라 검토했다. Unity 버전은 DefenceAI와 참고 MySecretBistro2 모두 6000.3.21f1이다. 최신 버전 전체 업그레이드를 수행하는 작업이 아니다.

## 이번 채택

| 패키지 | 버전/고정 방식 | 사용 목적 / 영향 |
|---|---|---|
| UniTask | 2.5.11, 참고 lock과 같은 Git commit `ceac8d6946b1125fe782cd171fbcb245b567dbf9` | Intro→Main 비동기 씬 전환. Bootstrap만 참조하고 엔진 독립 계층/파일 저장 Task는 유지 |
| Addressables | 2.9.1 | 향후 유닛·건물·UI 콘텐츠 로딩 기반. 이번에는 설치/호환성 확인만 하며 원격 URL·그룹·배포 설정은 복사하지 않음 |
| Android Logcat | 1.4.7 | Android 기기 로그·진단 도구. Editor 도구이며 현재 실기기 측정 결과는 없음 |
| David PopupManager | 1.0.1, `c1d780e20ea8d001429877f8da3c89bb22550ef7` | 타입 지정 팝업 입력·결과, 표시/닫기·풀 반환. UniTask·David.Utils·Input System 참조 |
| David Utils | 1.1.0, `1cafbcb730315024a5c49411dd54b1d772085e40` | 문자열·컬렉션·수학·애니메이션 유틸, 씬 이동 등 Editor 메뉴. UniTask 참조 |
| David DataManager | 1.0.0, `abbeadbb6a5ba3bd7f71b72e9ca24df7f08fca7f` | CSV 역직렬화와 테이블 코드 생성 도구. 기존 UserDataManager/JSON 저장과 별개 |
| R3 Unity | 1.3.1, `c6f8a932d9b8e771a9f405e6d72058a21ce0b457` | Unity 이벤트·ReactiveProperty 구독 수명 연결. R3 .NET 어셈블리 별도 필요 |
| NuGetForUnity | 4.5.0, `acc1c7bc9ea34c33b830e40316fca52553878d29` | R3 .NET 의존성의 버전 관리·복원 도구, Editor 전용 |

참고 설치본 package.json의 최소 Unity 버전은 각각 2018.4, 2023.1, 2021.3이다. 이는 설치 전 후보 검토 근거이며 실제 DefenceAI 컴파일·테스트로 다시 확인한다. UniTask는 브랜치를 추적하지 않고 commit을 고정한다. Unity registry 패키지도 명시 버전을 사용하며 transitive dependency는 Package Manager가 lock에 기록한다.

Addressables는 Scriptable Build Pipeline 2.6.1과 Profiling Core 1.0.2 등을 의존성으로 요청한다. 기존 Test Framework/URP/Input System을 참고 manifest 전체로 덮어쓰지 않는다. scoped registry를 새로 추가하지 않는다.

## 유지·보류

| 항목 | 판단 |
|---|---|
| 기존 URP 17.3.0 / Input System 1.20.0 / Test Framework 1.6.0 | 그대로 유지 |
| 기존 간접 Burst 1.8.30 / Collections 2.6.8 / Mathematics 1.3.3 / Performance Testing 3.5.0 | 이미 설치되어 있어 중복 설치/승격하지 않음. 시뮬레이션 구현 때 직접 참조 범위 검토 |
| DOTween / LeanPool | Assets 플러그인으로 존재. 이번에 라이브러리 폴더를 복사하지 않음. UI tween/풀 요구와 배포 범위를 정한 뒤 도입 |
| Newtonsoft.Json | 현재 DTO/저장은 JsonUtility로 검증됨. 저장 직렬화기를 바꿀 필요가 없어 추가하지 않음 |
| UnityHFSM | 현재 상태 가드/단순 몬스터 설계에 추가 프레임워크가 필요하지 않음. 보스 상태가 복잡해지면 재검토 |
| Spine / 2D Sprite | 3D 로우폴리 목표와 현재 구현에 필요하지 않음 |
| VContainer / DOTS | 현재 명시적 객체 조립을 대체할 필요가 입증되지 않음 |

## 운영 규칙

### 후속 요청으로 추가한 공용 패키지

2026-12-02 사용자 명시 요청으로 PopupManager·Utils·DataManager·R3의 보류를 해제했다. 세 David 패키지는 `https://github.com/david0305mc/CommonModule`의 **각 패키지별 참고 lock 커밋**을 사용한다. 서로 다른 커밋을 임의로 최신 하나로 통합하지 않는다. 이 패키지들의 package.json에는 별도 SPDX 라이선스 표기가 없어 공급자 메타데이터를 그대로 유지한다. R3와 NuGetForUnity는 MIT다.

R3는 UPM의 `R3.Unity`와 NuGet의 `R3.dll`이 함께 필요하다. `Assets/packages.config`에 R3 1.3.1, Microsoft.Bcl.AsyncInterfaces 6.0.0, Microsoft.Bcl.TimeProvider 8.0.0, System.ComponentModel.Annotations 5.0.0, System.Runtime.CompilerServices.Unsafe 6.0.0, System.Threading.Channels 8.0.0을 고정한다. `Assets/NuGet.config`는 nuget.org와 저장 폴더 `Assets/11_Plugins/NuGet`를 지정한다. 초기 설치는 참고 프로젝트에 복원된 이 6개 패키지의 DLL·메타·nuspec·라이선스/고지 파일을 함께 복사했다. 해당 폴더는 Git 추적 대상이며 `Assets/Packages`에 중복 설치하지 않는다. 재복원은 Unity의 NuGet 메뉴에서 수행한다.

각 기능의 소비 어셈블리에서 `David.PopupManager`, `David.Utils`, `David.DataManager`, `R3.Unity`를 필요한 만큼 명시적으로 참조한다. R3의 .NET 타입을 사용하는 asmdef는 `R3.dll`도 필요하며, 현재 PlayMode 테스트는 `overrideReferences`와 `precompiledReferences`에 R3·TimeProvider·AsyncInterfaces·NUnit을 명시한다. 현재는 설치와 통합 검증 단계이며 제품 팝업 프리팹·Canvas·테이블 생성 설정은 아직 만들지 않았다. PopupManager를 연결할 때 화면 소유자가 참조를 전달하고, 새 팝업은 `PopupBase<TArgs, TResult>`를 사용한다. 풀 반환 시 구독도 정리해야 하므로 파괴 시점의 `AddTo`만으로 풀 재사용 수명을 대신하지 않는다. `manifest.testables`에 PopupManager를 등록해 공급자 테스트도 실행한다.

DataManager의 CSV 기본 구분자는 `|`, 배열 구분자는 `,`다. 코드 생성은 명시적으로 구성한 출력 경로에만 수행하고 기존 Domain·Config 카탈로그를 덮어쓰지 않는다. JsonUtility 저장 포맷, SaveVersion, UserDataManager의 저장 소유권은 유지한다. Utils에 포함된 Singleton/SceneTransition은 선택 기능이며 기존 GameEntryPoint를 대체하지 않는다. `SceneMove` 메뉴는 폴더 정렬 순서에 따른 편집기 단축키이며 제품 씬 전환 규칙과 구분한다.

패키지를 추가할 때 목적·버전·의존성·라이선스/배포 방식·어셈블리 영향을 기록하고 컴파일/관련 테스트를 실행한다. 참고 프로젝트가 설치한 버전이라는 이유만으로 모바일 호환성이나 성능을 보장한다고 보고하지 않는다. Assets/Plugins와 UPM에 같은 라이브러리를 중복 설치하지 않는다. Library/PackageCache 수정과 다른 프로젝트를 가리키는 절대 `file:` 패키지 경로는 사용하지 않는다.

Addressables의 에셋 위치(`12_Addressables`)와 그룹 설정(`AddressableAssetsData`)은 별개다. 그룹을 생성할 때 로컬 콘텐츠부터 검증하고 원격 서버/계정/환경 변수는 DefenceAI에서 별도 결정한다. 게임 부팅의 작은 기본 Config는 직접 TextAsset 참조로 유지한다.

## 공식 참고

- [UniTask 공식 저장소](https://github.com/Cysharp/UniTask): Unity 비동기 API, Git UPM 설치·버전 고정 방법.
- [Addressables 2.9 공식 문서](https://docs.unity3d.com/Packages/com.unity.addressables@2.9/manual/index.html): 주소 기반 콘텐츠 관리.
- [Android Logcat 1.4 공식 문서](https://docs.unity3d.com/Packages/com.unity.mobile.android-logcat@1.4/manual/index.html): Android 개발 진단 도구.
- [R3 공식 저장소](https://github.com/Cysharp/R3): Unity 어댑터와 .NET 라이브러리.
- [NuGetForUnity 공식 저장소](https://github.com/GlitchEnzo/NuGetForUnity): Unity용 NuGet 복원 도구.

## 설치·검증 결과 (2026-12-02)

Unity 6000.3.21f1의 Package Manager에서 UniTask 2.5.11(위 고정 commit), Addressables 2.9.1, Android Logcat 1.4.7을 실제로 설치했다. 간접 의존성은 Scriptable Build Pipeline 2.6.1, Profiling Core 1.0.3으로 해결되어 `Packages/packages-lock.json`에 기록됐다.

- 에디터 컴파일 및 Intro/Main 씬 생성: 성공.
- EditMode: 프로젝트 테스트 28개와 Addressables 패키지 테스트 1개, 총 29개 통과.
- PlayMode: 프로젝트 테스트 2개 통과. 저장 후 다음 세션 복원, Intro→Main 전환 시 같은 세션 유지·명시적 바인딩·중복 AppRoot 제거를 확인했다.
- 폴더 이동 전후 기존 `.meta` 59개는 대응 경로에서 내용이 동일했다. 저장 경로·SaveVersion과 참고 프로젝트는 변경하지 않았다.
- 테스트 결과: `TestResults/conventions-editmode.xml`, `TestResults/conventions-playmode.xml` (로컬 생성물, Git 제외).

검증 범위는 Windows Editor다. Android/iOS 플레이어 빌드, 실기기 로그 연결·성능, Addressables 콘텐츠 빌드/원격 배포는 아직 검증하지 않았다. Main은 역할 루트·카메라·광원으로 구성된 기본 씬이다.

### 공용 매니저·R3 추가 검증 (후속 요청)

- 위 5개 Git 패키지(요청한 4개와 NuGetForUnity)의 실제 설치 버전·커밋을 확인했다. R3 관련 NuGet 파일 143개는 참고 설치본과 SHA-256이 일치했다.
- 열린 에디터를 유지하기 위해 `TestResults/PackageVerification`에 Assets·Packages·ProjectSettings를 복사하여 Unity 6000.3.21f1에서 새로 임포트·컴파일·검증했다. 프로젝트 코드·씬·패키지는 작업본과 같으며, 검증본에서만 Unity가 기존 Mobile_RPAsset을 자동 업그레이드하고 NuGet 설정 파일 2개의 메타를 생성했다. 이 변경을 작업본에 덮어쓰지 않았다.
- EditMode **30/30 통과**: DefenceAI 29개 + Addressables 1개. 추가한 CSV 검사는 long 자원값·배열·숫자 문화권 독립성을 검증한다.
- PlayMode **20/20 통과**: PopupManager 공급자 테스트 17개 + DefenceAI 3개. 팝업 입력/결과·재사용·실패 정리, R3 뷰 파괴 시 구독 해제, 기존 세션 전환과 저장 복원을 확인했다.
- 합계 **50개 통과, 실패/스킵 0개**. 로그/XML은 `TestResults/managers-editmode.*`, `TestResults/managers-playmode.*`에 있다. 첫 열린 에디터 컴파일에서 드러난 R3 테스트 DLL 참조 누락은 PlayMode asmdef의 명시적 참조로 수정 후 위 검증에 통과했다.
- 기존 런타임·씬·설정·저장 파일은 변경하지 않았다. 제품 UI 연결, 실제 테이블 생성, Android/iOS 빌드와 모바일 성능 측정은 이번 설치 검증 범위에 포함하지 않는다.
