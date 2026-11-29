using UnityEngine;

/// <summary>
/// 전체 마스터 데이터의 로드와 외부 조회를 담당하는 데이터 관리자입니다.
///
/// 이 클래스는 책임별 partial class로 나뉘어 있습니다. (폴더: DataManager/)
///   DataManager.cs          : Loader 보관과 조립, Init
///   DataManager.Tables.cs   : 로드된 테이블 프로퍼티와 Loader 결과 연결(Bind)
///   DataManager.Query.cs    : 단건 조회(TryGet), 열거(GetAll), 드롭 판정
///   DataManager.Loading.cs  : 시트 목록, 로드 상태, 설정, LoadAll, 시트 분배
///   DataManager.Traders.cs  : ScriptableObject 상인 데이터 접근과 퀘스트 목록 동기화
/// </summary>
public partial class DataManager
{
    readonly CsvCacheService _csvCacheService = new CsvCacheService();
    readonly GoogleSheetDataSource _googleSheetDataSource = new GoogleSheetDataSource();
    readonly DataLoadCoordinator _dataLoadCoordinator;
    readonly ItemDataLoader _itemDataLoader;
    readonly MonsterDataLoader _monsterDataLoader;
    readonly MapDataLoader _mapDataLoader;
    readonly ShopDataLoader _shopDataLoader;
    readonly QuestDataLoader _questDataLoader;
    readonly ProgressionDataLoader _progressionDataLoader;
    readonly DropTableService _dropTableService;
    readonly ShopDataSynchronizer _shopDataSynchronizer;
    readonly QuestDataLinker _questDataLinker;
    readonly MonsterDataAccessor _monsterDataAccessor;

    /// <summary> 
    /// 데이터 관리자를 생성합니다. 
    /// </summary>
    public DataManager()
    {
        _dataLoadCoordinator = new DataLoadCoordinator(_googleSheetDataSource, _csvCacheService);

        _progressionDataLoader = new ProgressionDataLoader();

        _dropTableService = new DropTableService();

        _shopDataSynchronizer = new ShopDataSynchronizer();

        _questDataLinker = new QuestDataLinker();

        _itemDataLoader = new ItemDataLoader();

        _monsterDataLoader = new MonsterDataLoader();

        _monsterDataAccessor = new MonsterDataAccessor(_monsterDataLoader);

        _mapDataLoader = new MapDataLoader();

        _shopDataLoader = new ShopDataLoader();

        _questDataLoader = new QuestDataLoader();
    }

    /// <summary>
    /// 모든 Loader와 데이터 참조를 초기화합니다.
    /// </summary>
    public void Init()
    {
        IsLoaded = false;
        IsLoading = false;
        HasLoadFailures = false;
        isData = false;

        _progressionDataLoader.Reset();
        _itemDataLoader.Reset();
        _monsterDataLoader.Reset();
        _mapDataLoader.Reset();
        _shopDataLoader.Reset();
        _questDataLoader.Reset();

        BindProgression();
        BindItems();
        BindMonsters();
        BindMaps();
        BindShops();
        BindQuests();

        DataLoadSettings settings = Resources.Load<DataLoadSettings>("DataLoadSettings");

        if (settings != null)
        {
            ConfigureLoad(settings.maxAttempts,
                settings.timeoutSeconds, settings.backoffSeconds);
        }
    }
}
