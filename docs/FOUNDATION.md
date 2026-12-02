# 기본 구조·데이터·저장 구현

현재 경로는 [PROJECT_CONVENTIONS.md](PROJECT_CONVENTIONS.md)의 번호형 규칙을 따른다. 후속 요청으로 UniTask/Addressables/Android Logcat과 David PopupManager·Utils·DataManager/R3(NuGetForUnity 포함)를 추가했으며 저장 구현과 SaveVersion은 유지한다. 아래 최초 기반 구현의 검증 기록은 해당 시점 기록이고, 최신 구조/패키지 검증은 [PACKAGES.md](PACKAGES.md)에 기록한다.

## 작업 계획과 참고 범위

현재 작업 대상은 DefenceAI이며 MySecretBistro2는 읽기 전용 참고다. 사용자 후속 요청에 따라 Phase 0 이후의 기반 코드를 구현한다. 전체 게임이나 Phase 1~9 전체를 완료하는 작업은 아니다.

참고한 파일은 MySecretBistro2의 `ai/ARCHITECTURE.md`, `ai/CODING_STYLE.md`, `Assets/02_Scripts/Data/UserData.cs`, `Runtime/Manager/UserDataManager.cs`, `UserDataManager.Save.cs`, `DataMapperUtil.cs`, `DataManager/DataManager.Loader.cs`다(코드 경로는 `Assets/02_Scripts` 기준).

채택: 세션이 UserData 수명을 소유, 입력과 확정 데이터 반영 분리, 영구 ID, DTO 스냅샷, 저장 요청 병합과 순서 보장, 종료 시 마지막 저장 대기. 조정: Domain은 Unity/R3/싱글톤에 의존하지 않으며 테이블은 명시적으로 주입한다. Newtonsoft·UniTask·R3를 추가하지 않고 Unity JsonUtility와 표준 Task를 사용한다. 참조 프로젝트의 게임 콘텐츠·리소스·설정을 복사하지 않는다.

구현 순서:

1. Core: 불변 Config 카탈로그, 좌표·영역, 자원·건물·진행 Runtime, 독립 Save DTO와 검증/변환.
2. Application: UserDataManager의 준비 단계 배치·이동 명령, 변경 버전, 저장 스케줄과 종료 경계.
3. Infrastructure: JSON Config/Save, 버전 변환, 계정 분리, 임시 파일 교체와 이전 정상본, 로컬 Revision 충돌 검사.
4. Bootstrap: 설정 로드 → 저장 검증/복원 또는 신규 사용자 → 세션 구성, Unity 수명 주기 연동과 별도 테스트 씬 생성 도구.
5. EditMode/PlayMode: 배치 원자성·데이터 왕복·손상 복구·미래 버전·계정 분리·저장 실패/순서/수명 테스트, Unity 컴파일.

저장 형식은 이번 기반 구현에서 필드/배열 기반 JSON을 선택한다. 카탈로그와 저장소 경계는 포맷 교체가 가능하다. 데모의 맵 크기·초기 자원·건물 비용/능력치는 시험 데이터이고 확정 밸런스가 아니다. 로컬 Revision과 PC 시계는 서버 Revision/서버 시간으로 간주하지 않는다. 서버 인증·동기화·오프라인 보상·전투 중 종료 정책은 이 기반에서 임의로 구현하지 않는다.

## 실제 구성

| 경로 (`Assets/02_Scripts/` 기준) | 책임 |
|---|---|
| `Core/Data/GameCatalog.cs` | 불변 건물/레벨 카탈로그, 설정 유효성 검사 |
| `Core/Data/UserData.cs` | 자원·건물 UID·레벨/HP·영토·최고 웨이브, 점유 재구축, 원자적 배치/이동 |
| `Core/Data/UserDataDto.cs` | UserData DTO와 SaveVersion/Revision/계정/설정 버전 저장 봉투 |
| `Core/Grid/GridPosition.cs` | XZ 좌표·영역·원점/셀 크기 기반 변환 |
| `Application/UserDataManager.cs` | 세션 소유권, 준비 상태 명령 가드, 변경 추적·병합·순차 저장·종료 |
| `Application/SaveContracts.cs` | 저장소와 시계 경계, 저장 타이밍, 충돌/호환성 오류 |
| `Infrastructure/Data/JsonGameConfig.cs` | JSON 저작 데이터를 Domain 카탈로그로 변환 |
| `Infrastructure/Save/` | JSON 저장, v1→v2 변환, 계정별 파일·백업·Revision 검증 |
| `Runtime/Bootstrap/` | Unity 초기화·자동 저장 Tick·일시정지/종료 Flush, 에디터 씬 생성 도구 |
| `Assets/Resources/Data/foundation-demo.json` | 변경 가능한 시험용 데이터, 최종 밸런스 아님 |
| `Tests/EditMode`, `Tests/PlayMode` | 규칙·저장·Unity 세션 수명 검증 |

참조는 `Application → Domain`, `Infrastructure → Application + Domain`, `Bootstrap → 위 세 어셈블리`다. Editor/테스트는 별도 어셈블리다. Domain/Application은 `noEngineReferences`를 사용하고 저장 I/O는 Domain에 넣지 않는다. 데이터 쓰기 메서드는 Domain 내부이며 Application에만 friend 접근을 허용한다. UI/향후 View에는 읽기 전용 Runtime과 행위 진입점을 전달한다. 아직 별도 Presentation/Simulation 어셈블리는 필요하지 않아 만들지 않았다.

부분 실패한 DTO를 기존 UserData에 순차 적용하는 대신 새 UserData를 검증·생성한다. 중복 UID, 중첩/영역 밖 footprint, 잘못된 회전·레벨·HP, 미등록 Config ID, 다음 UID 역행, 음수 자원은 로드를 거부한다. DTO를 바꿔도 기존 Runtime이 변하지 않는다. 점유는 건물 목록에서 재구축하며 중복 저장하지 않는다. 파괴된 건물의 기록 점유와 이동 차단은 분리하지만 파괴/복구 명령 자체는 후속 전투·복구 시스템 범위다.

## 저장 계약과 수명

- 계정 ID의 SHA-256 디렉터리 아래 `userdata.json`, 이전 정상본 `.bak`, 작성 중 `.tmp`를 사용한다. 손상 primary를 복구할 때는 `.corrupt`로 보존하여 정상 `.bak`를 유지한다. SHA-256은 경로 안전화/분리 수단이며 암호화·인증 기능이 아니다.
- 정상 새 계정은 저장·백업 파일이 모두 없을 때만 생성한다. 손상 데이터가 있으면 백업을 검증해 복구하거나 오류로 중단한다. 빈 파일도 손상이며 기본 계정으로 덮어쓰지 않는다.
- 미래 SaveVersion, 다른 계정, 다른 ConfigVersion은 자동 복구/덮어쓰기를 차단한다. Config 내용 변경 시 버전을 관리하고 필요한 콘텐츠 마이그레이션을 먼저 추가해야 한다.
- v1은 동일한 데이터 형태에서 다음 UID가 없었던 개발 스키마다. v2는 최대 저장 UID보다 큰 카운터를 명시한다. 이 변환은 MySecretBistro2 저장을 가져오는 기능이 아니다.
- 변경마다 분리된 DTO를 캡처하고 저장소에 불변 JSON을 전달한다. 쓰기는 직렬화하고 성공한 Revision만 반영한다. 새 변경은 진행 중인 쓰기 이후 별도 스냅샷으로 남는다.
- 중요한 배치/이동은 다음 저장 Tick에 반영한다. 잦은 요청은 QuietPeriod/MaxDelay로 병합한다. 실패 시 dirty 상태를 유지하고 RetryDelay 후 재시도한다. 수동 Flush는 즉시 재시도 가능하다.
- 서로 다른 세션이 같은 파일에 접근하면 프로세스 내 경로별 잠금과 expectedRevision으로 오래된 쓰기를 차단한다. 충돌 이후 자동 재시도는 멈추고 명시적 계정 재로딩이 필요하다. 프로세스 간 잠금·여러 기기 충돌 해결은 서버 계층 범위다.
- 임시 파일을 Flush한 뒤 교체한다. 손상 primary를 복구할 때 정상 backup을 손상 파일로 덮어쓰지 않는다. 플랫폼에서 File.Replace가 실패하면 기존 파일을 지우는 위험한 fallback 없이 오류와 dirty 상태를 유지한다. 실제 Android/iOS 파일 시스템 검증은 남아 있다.
- 세션 종료는 새 명령을 막고 마지막 저장을 기다린다. 비동기 파일 작업은 Unity 메인 스레드에 복귀해야만 끝나는 구조가 아니다. 일시정지/종료의 동기 Flush는 로컬 I/O 완료를 기다리므로 디스크 지연이 있을 수 있다. OS 강제 종료의 완료 보장은 없고 정기 저장·이전 정상본으로 유실 범위를 줄인다.

저장 계정의 인증 여부는 외부에서 보장해야 한다. `local-demo`는 개발용 이름이며 실제 온라인 계정이 아니다. 서버 연결 시 ISaveStore만 HTTP로 교체하면 모든 보안 문제가 해결되는 것은 아니다. 인증·서버 시간·idempotency key·충돌 UX·서버 보상 중복 방지는 별도 계약과 검증이 필요하다.

## 사용 방법

1. Unity 6000.3.21f1에서 생성된 `Assets/01_Scenes/Tests/Foundation.unity`를 연다. 씬이 없는 체크아웃에서는 `DefenceAI/Create Foundation Scene` 메뉴로 생성할 수 있다. 기존 씬은 덮어쓰지 않으며 이름 없는 씬에 미저장 변경이 있으면 먼저 저장해야 한다.
2. Play한다. 화면 렌더링이 없는 데이터/저장 검증용 씬이며 게임 플레이 씬은 아니다.
3. FoundationBootstrap Inspector의 Demo Placement를 초기 영역의 빈 셀로 정하고 컴포넌트 메뉴 `Foundation/Place demo wall`을 실행한다. `Foundation/Flush save`로 즉시 저장할 수 있다.
4. Play 종료 후 다시 시작하여 같은 계정의 자원·건물·UID가 복원되는지 확인한다. 저장 위치는 `Application.persistentDataPath/DefenceAI/foundation/<계정 해시>/userdata.json`이다.
5. 다른 UI/게임 시스템은 세션의 `TryPlaceBuilding`, `TryMoveBuilding`, `RequestSave`, `FlushAsync`를 사용한다. 씬/계정 소유자가 `ShutdownAsync`를 기다린 후 새 세션을 연다.

계정 변경은 실행 중 Inspector 문자열만 바꾸는 방식으로 지원하지 않는다. 세션을 종료하고 다른 계정으로 초기화해야 한다. 초기화에 실패한 경우 기존 파일을 수정하지 말고 오류/백업을 먼저 확인한다.

## 구현 경계

지원: 평지·직사각형 footprint·90도 회전·해금 영역·즉시 건물 배치·무료 이동·기본 자원 차감·데이터 저장/복원. 시간제 건설은 `TimedConstructionNotImplemented`를 반환한다. 본부 강화 명령·시설별 개수 제한/해금·생산·철거·피해/복구·부대·연구·전투·Flow Field·온라인 저장은 아직 구현하지 않았다. SetFlowState는 향후 Battle 조율자가 연결할 명령 가드 입력이며 완성된 웨이브 상태기가 아니다. 전투 상태나 유닛은 저장하지 않으므로 전투 복원 정책 구현으로 해석하지 않는다.

## 검증 결과 — 2026-12-02

Unity 6000.3.21f1 Windows Editor의 batchmode에서 실행했다.

| 검사 | 결과 | 근거 |
|---|---|---|
| C# 컴파일 | 성공, 최종 실행 로그에 C# 컴파일 오류/경고 없음 | `TestResults/editmode-final.log` |
| EditMode | 25/25 통과 | `TestResults/editmode.xml` |
| PlayMode | 1/1 통과 | `TestResults/playmode.xml` |
| 기반 검증 씬 생성 | 성공, 컴포넌트·Config GUID 연결 확인 | `TestResults/create-scene-final.log`, `Assets/01_Scenes/Tests/Foundation.unity` |
| 어셈블리 참조·메타데이터 | 7개 asmdef 참조 확인, 코드/설정/asmdef 24개에 `.meta` 존재 | 파일 정적 검사 |
| 기존 파일 보존 | 기존 Assets·Packages·ProjectSettings 60개 SHA-256 동일 | Phase 0 기준과 비교 |
| Android/iOS 빌드·실기기 저장 | 미실행 | Windows Editor 검증만 수행 |
| 500/1,000/2,000마리·발열·GC 성능 | 미측정 | 전투 시뮬레이션 미구현 |

첫 EditMode 검사에서 백업 복원 후 `File.Replace`의 백업 경로가 null인 경우 Windows Editor 파일 교체 오류를 발견했다. 손상 원본의 `.corrupt` 보존 경로를 명시하고, 정상 `.bak` 유지 및 반복 저장의 이전 Revision을 검증하는 테스트를 추가한 뒤 재실행해 통과했다. 테스트의 비동기 예외 검사는 Unity 컨텍스트를 동기 차단하지 않도록 await 방식으로 구성한다.

재현은 Unity Test Runner의 DefenceAI.Tests.EditMode 및 DefenceAI.Tests.PlayMode를 실행한다. CLI에서는 Unity 실행 파일에 아래 인자를 각각 전달한다. 테스트 실행에는 `-quit`을 추가하지 않는다.

```text
-batchmode -nographics -projectPath C:/Dev/DefenceAI -runTests -testPlatform EditMode -testResults C:/Dev/DefenceAI/TestResults/editmode.xml -logFile C:/Dev/DefenceAI/TestResults/editmode-final.log
-batchmode -nographics -projectPath C:/Dev/DefenceAI -runTests -testPlatform PlayMode -testResults C:/Dev/DefenceAI/TestResults/playmode.xml -logFile C:/Dev/DefenceAI/TestResults/playmode.log
```

패키지를 추가/갱신하지 않았고 참고 프로젝트에 쓰기를 수행하지 않았다. 다음 기능 단위는 이 세션 API를 사용하는 쿼터뷰·터치 입력·건물 미리보기이며, 이후 공유 Flow Field 프로토타입으로 이어갈 수 있다.
