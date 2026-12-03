# 프로젝트 아키텍처 (Scripts)

> 프로젝트 폴더에 넣어 두는 문서입니다. 스크립트 282개 / 약 39,000줄을 분석한 결과이며, 구조가 바뀌면 이 문서도 함께 고칩니다.

## 1. 한눈에 보기

| 영역 | 폴더 | 역할 |
|---|---|---|
| System | `System/Manager`, `System/Data`, `System/Interfaces` | 전역 매니저, 마스터 데이터 로딩, 공용 인터페이스 |
| Contents | `Contents/Controllers`, `Interactable`, `Quest`, `Scenes`, `Spawn`, `Effects` | 플레이어·몬스터·월드 오브젝트 등 게임플레이 |
| UI | `UI/Scene`, `UI/Popup`, `UI/SubItem` | 화면 단위(Scene) → 팝업(Popup) → 부품(SubItem) |
| Utils | `Utils` | `Define`(열거형/상수), 확장 메서드, 계산 유틸 |
| Tools | `Tools/Editor`, `Tools/Localizer` | 에디터 전용 도구 |

```mermaid
flowchart TD
    M["Managers (싱글톤, @Manager)"] --> G[GameManager]
    M --> D[DataManager]
    M --> U[UIManager]
    M --> S[SoundManager]
    M --> P[PoolManager]
    M --> R[ResourceManager]
    M --> SC[SceneManagerEx]
    M --> C[CursorManager]
    G --> SV["Services (Inventory, Stats, Health, Trader, Quest ...)"]
    G --> GD["GameData (세이브 대상)"]
    G --> RS[RaidSession]
    G --> SM[SaveManager]
    D --> L["Loaders (Item, Quest, Map, Shop, Progression, Monster)"]
    L --> DS["IDataTableSource (GoogleSheet / LocalCsv) + CsvCache"]
    U --> UI["UI_Scene / UI_Popup / UI_Base 서브아이템"]
    UI -.읽기/호출.-> G
    CT["Contents 컨트롤러 (Player, Monster)"] -.읽기/호출.-> G
```

## 2. 진입점과 전역 접근: `Managers`

- `Managers`(MonoBehaviour)는 `@Manager` 오브젝트에 붙는 **싱글톤**이며, 정적 프로퍼티(`Managers.Game`, `Managers.Data`, `Managers.UI` …)로 각 매니저에 접근한다.
- 최초 접근 시 `Init()`이 `@Manager`를 만들고 `DontDestroyOnLoad` 처리한 뒤 Data → Game → SaveManager → Pool → Sound 순으로 초기화한다.
- 매니저들은 MonoBehaviour가 아닌 **일반 클래스**이며, 프레임 갱신이 필요한 `Game.OnUpdate()`와 `Cursor.OnUpdate()`만 `Managers.Update()`가 호출한다.
- 주의: `Managers.X` 정적 접근이 141개 파일에서 926회 쓰인다. 편하지만 결합도가 높다 (리포트의 SOLID 항목 참고).

## 3. 데이터 파이프라인 (`System/Data`)

1. `DataManager.Init()`이 Loader들을 만들고 `DataLoadSettings`(Resources) 값으로 재시도/타임아웃을 설정한다.
2. `DataLoadCoordinator`가 시트 목록을 순서대로 요청한다. 재시도·백오프·전체 타임아웃·캐시 복구·진행률을 담당한다.
3. 데이터 소스는 `IDataTableSource`로 추상화되어 있다 (`GoogleSheetDataSource`, 테스트용 `LocalCsvDataSource`). 성공한 시트는 `CsvCacheService`가 로컬에 캐시한다.
4. 시트별로 알맞은 Loader가 `CsvParser`/`CsvValueParser`로 파싱한다.

| Loader | 담당 시트 |
|---|---|
| `ItemDataLoader` | UseItem, Weapon, Armor, Junk, Ammo, Magazine, Key 아이템 |
| `ProgressionDataLoader` | StartData, LevelData, SkillData |
| `MonsterDataLoader` (+`MonsterDataAccessor`) | MonsterData |
| `MapDataLoader` | MapData |
| `ShopDataLoader` (+`ShopDataSynchronizer`) | Shop → `TraderData` 판매 목록에 반영 |
| `QuestDataLoader` (+`QuestDataLinker`) | QuestData/Target/Reward/Dialogue를 연결 |
| `DropTableService` | DropItem 시트 기반 드롭 판정 |

`DataManager`는 partial class로 `Tables`(테이블 프로퍼티와 Bind), `Query`(TryGet/GetAll), `Loading`(LoadAll/시트 분배), `Traders`(ScriptableObject 상인)로 나뉜다.

## 4. 게임 상태: `GameManager`와 Service

- `GameManager`는 partial class(`Player`, `Stats`, `Inventory`, `Trader`, `Quest`, `SaveLoad`)로 나뉘며 **서비스를 보관·조립하고 위임**만 한다.
- 실제 규칙은 `System/Manager/Contents/Service`의 서비스가 가진다.

| 서비스 | 책임 |
|---|---|
| `InventoryService` | 인벤토리 **Facade**. WeightTracker / EquipmentStats / AmmoService / QuestService / Persistence에 위임 |
| `StatsService` | 레벨, 경험치, 허기/갈증, 스킬, 통화 |
| `HealthService`, `MedicalService`, `MetabolismService` | 부위별 체력/상태이상, 치료 채널링, 시간 경과 소모 |
| `TraderService`, `InsuranceService`, `TraderTransactions` | 상인/평판/보험/거래 조합 |
| `QuestService`, `QuestMailService`, `QuestManager` | 퀘스트 수락·완료, 메일함, 진행도 |
| `ScavService`, `AfterRaidTreatmentService` | 스캐브 런, 레이드 후 치료 |
| `SettingService`, `KeyBindingService` | 설정, 키 리바인드 |

- 세이브 대상은 `GameData`(JSON 직렬화)이며, 저장 전 `GameStateSnapshotBuilder`가 런타임 → `GameData`로, 불러올 때 `GameStateRestorer`가 `GameData` → 런타임으로 변환한다.
- `SaveManager`는 `SaveData.json`을 `.tmp`로 쓴 뒤 교체하고 `.bak`으로 복구하는 방식으로 저장 손상을 막는다.
- 레이드 상태는 `RaidSession`이 보관하고, `MissionManager`(static)가 시작/탈출/사망 흐름을 조율한다.
- 서비스 인스턴스는 불러오기 시 교체되므로, 다른 서비스가 참조를 **멤버로 오래 들고 있지 않고** 호출 때마다 받는 규칙을 쓴다 (`MetabolismService`, `TraderTransactions`).

## 5. UI 구조 (`UI/`)

- `UI_Base`는 `Bind<T>(enum)`으로 하위 오브젝트를 이름으로 찾아 딕셔너리에 담고 `BindEvent`로 이벤트를 연결한다. `Start()`에서 `Init()`을 호출한다.
- 계층: `UI_Scene`(화면 하나) → `UI_Popup`(스택으로 관리) → 서브아이템(`UI/SubItem`, 슬롯·행·패널).
- `UIManager`가 Canvas 정렬 순서와 팝업 스택, 생성(`ShowSceneUI`/`ShowPopupUI`/`MakeSubItem`)을 맡는다.
- 큰 팝업은 partial class로 분리되어 있다 (`UI_ShopPopup`, `UI_QuestPopup`, `UI_MapSelectScene`).
- 씬 진입점은 `Contents/Scenes`의 `BaseScene` 하위 클래스이며, `Awake()`에서 `Init()` → BGM 처리를 한다.

## 6. 플레이어 (`Contents/Controllers/Player`)

| 구성 | 역할 |
|---|---|
| `PlayerInputHandler` | New Input System 입력 값 보관, 키 리바인드 연결 |
| `PlayerMotor` | 이동/달리기/앉기/점프, 스태미나·무게·낙하 피해 |
| `PlayerLook` | 시선, 기울이기, 자유 시점, 조준 FOV |
| `PlayerController` | 무기 장착/발사 입력, 상호작용, 퀵슬롯 |
| `WeaponController` 계열 | 발사·재장전·잼·내구도·히트스캔 (KINEMATION `KShooterWeapon` 확장) |
| `PlayerProceduralAnimation`, `PlayerJob`, `WeaponBone` | IK/절차적 애니메이션 잡 |
| `BodyPartHealth`, `PlayerHealth` | 부위별 체력 컴포넌트 |

### 상호작용 흐름
`PlayerController.HandleInteraction()` → `IsInteractableNearby`(근접 힌트) → `ProbeInteraction`(레이캐스트 결과 수집) → 선택지가 가까우면 `HandleMultiOptionFocus`, 아니면 `ShowSingleFocus` → `HandleInteractPress` → `HandleDurationInteract`.
대상은 작은 인터페이스를 조합해 구현한다: `IInteractable`(실행), `IInteractLabel`(문구), `IInteractDuration`(지속 시간), `IInteractOptions`(선택지, `IInteractionCommand`로 실행).

## 7. 몬스터 AI (`Contents/Controllers/Monster`)

`Perception`(시각/청각 인지) → `Memory`(기억) → `Decision`(Idle/Patrol/Chase/Search/Attack 결정) → `StateMachine`(상태 클래스 `IMonsterState` 실행) 순서로 `MonsterController.Update()`에서 매 틱 진행된다.
`ZombieController`, `ExploderController`가 `MonsterController`를 상속해 공격 방식만 다르게 구현하고, 소음은 `NoiseAlertSystem`이 프레임 단위로 전파한다.

## 8. 코드 배치 규칙 (이번 정리에서 정한 것)

1. 클래스 멤버 순서: 상수/정적 필드 → 직렬화 필드 → 일반 필드 → 프로퍼티·이벤트 → **Unity 생명주기** → public 메서드 → private 메서드.
2. 생명주기 순서: `Reset` → `OnValidate` → `Awake` → `OnEnable` → `Start` → `FixedUpdate` → (`OnTrigger*`/`OnCollision*`) → `Update` → `OnAnimatorIK` → `LateUpdate` → `OnGUI` → `OnDisable` → `OnDestroy`.
3. UI 클래스는 프레임워크 진입점 `Init()`을 생명주기 맨 앞에 둔다 (`UI_Base.Start()`가 호출하기 때문).
4. 각 파일의 첫 타입 위에 `/* File / Desc */` 헤더를 둔다.
5. 숫자 리터럴은 의미 있는 이름의 `const`로 두고, 이유(왜)를 주석으로 남긴다.
6. 메서드 이름은 동사로 시작한다 (`Refresh…`, `Handle…`, `Try…`), bool은 `Is/Has/Can`.
