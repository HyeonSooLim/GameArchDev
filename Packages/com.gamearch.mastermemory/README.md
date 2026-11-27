# GameArch MasterMemory (`com.gamearch.mastermemory`)

실제 **MasterMemory (`MemoryDatabase`)** 기반(옵션 2) 데이터 파이프라인을 제공하는 UPM 확장 패키지입니다. `com.gamearch.core` 패키지에 의존하며, EventBus / ResourcePool / DeviceRepository / Builder / AddressableAutomation을 함께 사용합니다.

## 포함된 모듈
- **Runtime (`GameArch.MasterMemory`)**:
  - `MasterMemoryDataService<TDatabase>`: 단일 `MasterDatabase.bytes`를 Addressables / `TextAsset` / `byte[]`로 로드하고, Editor/Dev 빌드에서 `Validate()` 훅 실행 및 `try/finally`로 Addressables 핸들을 안전하게 해제합니다.
- **Editor (`GameArch.MasterMemory.Editor`)**:
  - `MasterMemoryDatabaseExporter`: `[MemoryTable]`과 `[PrimaryKey]`를 자동 탐색해 Excel 데이터를 변환하고, 프로젝트의 생성된 `DatabaseBuilder.Append(...)` → `Build()`를 호출해 단일 바이너리 DB 파일(`.bytes`)을 생성합니다.
  - `MasterMemoryToolWindow` (`Tools/GameArch/MasterMemory Exporter`): 엑셀 시트 선택, 단일 DB 빌드, 디버그 JSON 출력, Addressables 자동 등록 UI 제공.

## 프로젝트 세팅 순서
1. `com.gamearch.core`와 `com.gamearch.mastermemory` 설치
2. 필수 패키지 설치: `com.neuecc.messagepack`, `com.cysharp.mastermemory` (+ 선택: `com.unity.addressables`, `com.cysharp.unitask`, `MiniExcel` + `GAMEARCH_MINIEXCEL` 심볼)
3. Package Manager → `GameArch MasterMemory` → **Samples**에서 `MasterMemory Setup` 임포트
4. `[MemoryTable]` 레코드 작성 후 MasterMemory 코드 생성(`MemoryDatabase`, `DatabaseBuilder`) 실행
5. `Tools/GameArch/MasterMemory Exporter`에서 엑셀 → `MasterDatabase.bytes` 빌드
