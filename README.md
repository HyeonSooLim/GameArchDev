# GameArchDev (Unity UPM Architecture Packages)

실전 모바일 게임 프로젝트([CAT HERO](https://github.com/HyeonSooLim/Defence) → [용사라구요? 제가요? (SpartaProject)](https://github.com/HyeonSooLim/SpartaProject))에서 검증된 공용 클라이언트 인프라를 **재사용 가능한 Unity 6 UPM 패키지**로 모듈화한 저장소입니다.

프로젝트별 의존성을 제거하고 `versionDefines` 기반 선택적 컴파일을 적용해, 필요한 패키지만 Git URL로 즉시 설치해 사용할 수 있습니다.

---

## 📦 패키지 구성 (UPM Packages)

| 패키지 | 버전 | 의존성 | 주요 제공 기능 |
| :--- | :---: | :--- | :--- |
| **`com.gamearch.core`** | `1.1.0` | 없음 (선택적 패키지 자동 감지) | `EventBus` & `EventScope`, `TickManager`, `LoadingService`, `ResourcePool` / `GameObjectPool` / `SpriteAtlasPool`, 경량 JSON·MessagePack 데이터 레이어, 에디터 통합 자동화 툴 |
| **`com.gamearch.audio`** | `1.0.0` | `com.gamearch.core` | `AudioSourcePool`, `AudioSettingsService`(채널별 볼륨/음소거·`AudioMixer` 연동), `BgmPlayer`(Streaming·페이드), `SfxPlayer`(변주·피치·스로틀링), `AudioManager` |
| **`com.gamearch.ui`** | `1.0.0` | `com.gamearch.core` | `UIManager`(5계층 서브 캔버스·지연 팝업 스택·뒤로가기), `UIPopupBase`, `RecycledScrollView`(List/Grid 가상화 + 커스텀 에디터), `SafeAreaFitter`, 로딩 UI MVC |
| **`com.gamearch.mastermemory`** | `1.0.0` | `com.gamearch.core` | `MasterMemory`(`MemoryDatabase`) 런타임 로더 및 엑셀 → `DatabaseBuilder` 바이너리 익스포터 *(선택 애드온)* |

---

## 🚀 설치 방법 (Unity Package Manager — Git URL)

Unity 에디터에서 **Window → Package Manager → `+` → Add package from git URL...**로 필요한 패키지를 순서대로 추가합니다.

> [!IMPORTANT]
> `com.gamearch.core`를 **가장 먼저** 설치한 뒤, 필요한 확장 패키지(`audio`, `ui`, `mastermemory`)를 추가하세요.

```text
# 1. Core (필수)
https://github.com/HyeonSooLim/GameArchDev.git?path=Packages/com.gamearch.core

# 2. Audio (선택)
https://github.com/HyeonSooLim/GameArchDev.git?path=Packages/com.gamearch.audio

# 3. UI (선택)
https://github.com/HyeonSooLim/GameArchDev.git?path=Packages/com.gamearch.ui

# 4. MasterMemory 애드온 (선택)
https://github.com/HyeonSooLim/GameArchDev.git?path=Packages/com.gamearch.mastermemory
```

---

## ⚙️ 선택적 의존성 (`versionDefines` 자동 활성화)

아래 외부 패키지가 프로젝트에 설치되어 있으면 관련 기능이 자동으로 컴파일되며, 미설치 상태에서도 컴파일 오류 없이 동작합니다.

| 패키지 / 라이브러리 | 활성화 심볼 | 연동 기능 |
| :--- | :--- | :--- |
| `com.unity.addressables` | `GAMEARCH_ADDRESSABLES` | `ResourcePool`, `GameObjectPool`, `SpriteAtlasPool`, `AddressableAutomation` |
| `com.cysharp.unitask` | `GAMEARCH_UNITASK` | 비동기 데이터 로드, `LoadingService`, `PreloadAsync`, BGM 페이드 |
| `com.unity.nuget.newtonsoft-json` | `GAMEARCH_NEWTONSOFT_JSON` | JSON 마스터 데이터 직렬화 / 역직렬화 |
| `com.neuecc.messagepack` (또는 NuGet) | `GAMEARCH_MESSAGEPACK` | MessagePack 바이너리 데이터 직렬화 / 역직렬화 |
| `MiniExcel` (NuGet DLL) | `GAMEARCH_MINIEXCEL` | 엑셀(`.xlsx`) → JSON/MessagePack 변환 툴 |

*(NuGet DLL로 설치한 `MiniExcel` / `MessagePack`은 통합 툴의 **프로젝트 세팅** 탭에서 버튼으로 심볼을 바로 켜고 끌 수 있습니다.)*

---

## 🏗 주요 모듈 상세

### 1. `com.gamearch.core`
- **EventBus & `EventScope`**: Domain Reload Disabled 안전성(`SubsystemRegistration`), `EventPool<T>` 중복 반환 방지(`HashSet`), `try/finally` `Reset()` 보장, 씬 전환 시 구독 일괄 해제(`EventScope`).
- **Pooling & Resource Management**:
  - `ResourcePool`: `IEquatable<Key>` 제로 박싱, `IDisposable`, 동시 비동기 로드 중복 핸들 해제.
  - `GameObjectPool`: `ResourcePool` 캡슐화, `Rent` / `RentUI<T>` / `PreloadAsync` 및 `IPoolLifecycleHook`(`TickablePoolHook`) 분리.
  - `SpriteAtlasPool` & `SpriteAtlasLateBinding`: Addressables `includeInBuild = false` 환경의 2계층(Global/Scene) 아틀라스 관리 및 중복 콜백 방지.
- **Core Runtime**: `TickManager`(O(1) Swap-and-Pop, 재진입 안전), `LoadingService`(가중치 기반 비동기 작업 큐), `DeviceRepository`(문자열/Enum 키), `[ShowIf]` 조건부 인스펙터 어트리뷰트.
- **Data Layer**: `[DataTable]` / `[TablePrimaryKey]` 기반 경량 `SingleData` / `GroupedData`(1~3 복합 키), `BaseDataManager`(에디터 JSON · 빌드 MessagePack 자동 전환, ThreadPool 역직렬화).
- **통합 에디터 툴 (`IntegratedToolWindow`)**: 프로젝트 세팅(`UseJsonData` 토글 · Define 심볼) / 어드레서블 자동화 / 빌드(`Builder`) / 데이터 시트 자동화(`SheetExporter` · `TableConverter`) / **스프라이트 아틀라스 자동화(`SpriteAtlasAutomationService`)** 5개 탭 + `PlayModeBootSceneSetter`.

### 2. `com.gamearch.audio`
- `AudioSettingsService`: `Master`/`Bgm`/`Sfx`/`Ui` 채널별 볼륨·음소거 저장(`PlayerPrefs`) 및 소프트웨어 게인 / `AudioMixer` 듀얼 지원.
- `BgmPlayer` / `SfxPlayer` / `AudioSourcePool`: Addressables 비동기 프리로드·스트리밍 BGM 페이드, 효과음 랜덤 변주·피치 분산·다중 재생 스로틀링(`MinInterval`).

### 3. `com.gamearch.ui`
- `UIManager` & `UIPopupBase<TView>`: 5계층 서브 캔버스(`HUDStatic`, `HUDDynamic`, `Popup`, `Modal`, `Overlay`), 비활성 레이어 `GraphicRaycaster` 자동 비활성화, 지연 로드 팝업 스택 및 뒤로가기 처리.
- `RecycledScrollView`: List 및 N-Column Grid 공용 셀 가상화(0-GC), 2탭 커스텀 인스펙터(`레이아웃` / `민감도`).
- `SafeAreaFitter` & Loading UI MVC(`LoadingView`, `LoadingController`, `LoadingScreenBridge`).

---

## 📁 패키지 구조

```text
Packages/
├── com.gamearch.core/
│   ├── Runtime/
│   │   ├── Core/           # TickManager, ITickable, LoadingService, LoadingEvents, ShowIfAttribute
│   │   ├── Data/           # BaseDataManager, DataAttributes, DataContainers (SingleData/GroupedData)
│   │   ├── EventBus/       # EventManager, EventPool, EventScope
│   │   ├── Logging/        # CoreLogger
│   │   ├── Pool/           # ResourcePool, GameObjectPool, SpriteAtlasPool, IPoolLifecycleHook
│   │   └── Utilities/      # DeviceRepository
│   ├── Editor/
│   │   ├── Addressables/   # AddressableAutomation, AddressableExtensions, AddressableHelper
│   │   ├── Builder/        # Builder (Android/Addressables 빌드 및 업로드)
│   │   ├── Core/           # DefineSymbolEditor, EditorPrefsStore, PlayModeBootSceneSetter, ShowIfDrawer
│   │   ├── Data/           # SheetExporter, TableConverter
│   │   ├── SpriteAtlas/    # SpriteAtlasAutomationService, SpriteAtlasAutomationSetting
│   │   └── ToolWindow/     # IntegratedToolWindow (5탭 통합 툴)
│   └── Samples~/BasicSetup/
├── com.gamearch.audio/
│   └── Runtime/            # AudioManager, AudioSettingsService, BgmPlayer, SfxPlayer, AudioSourcePool
├── com.gamearch.ui/
│   ├── Runtime/            # UIManager, UIPopupBase, Components(RecycledScrollView, SafeAreaFitter), Loading/
│   └── Editor/             # RecycledScrollViewEditor
└── com.gamearch.mastermemory/
    ├── Runtime/            # MasterMemoryDataService
    ├── Editor/             # MasterMemoryDatabaseExporter, MasterMemoryToolWindow
    └── Samples~/MasterMemorySetup/
```

---

## 🔗 실전 적용 및 발전 흐름

1. **[CAT HERO (Defence)](https://github.com/HyeonSooLim/Defence)** *(Unity 2022.3 URP 3D)* — 구글 시트→JSON/MessagePack 파이프라인, `EventManager`, `ResourcePool`, `AddressableAutomation` 원형 구축 및 검증
2. **[용사라구요? 제가요? (SpartaProject)](https://github.com/HyeonSooLim/SpartaProject)** *(Unity 6 URP 2D)* — Unity 6 · Addressables 5.0 대응, `TickManager`, `EventScope`, `LoadingService`, `SpriteAtlasPool`, 오디오·UI 프레임워크 실전 고도화 후 **GameArchDev UPM 패키지로 승격 및 Git 연동 완료**
