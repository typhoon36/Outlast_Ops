using System.Collections.Generic;
using UnityEngine;

// 로드된 마스터 테이블 프로퍼티와, Loader 결과를 이 프로퍼티에 연결하는 Bind 메서드.
// Init()과 ParseSheet() 양쪽에서 같은 Bind 메서드를 쓰므로 연결 코드가 한 곳에만 있다.
public partial class DataManager
{
    public MonsterDataAccessor MonsterData { get { return _monsterDataAccessor; } }

    public bool isData { get; set; }

    public StartData Start { get; private set; }

    //IReadOnlyDictionary : 읽기 전용 사전 컬렉션을 나타내는 인터페이스.
    //기존 Dictionary와 달리 IReadOnlyDictionary는 데이터를 수정할 수 없으며, 읽기 전용으로만 접근할 수 있습니다.
    public IReadOnlyDictionary<int, LevelData> Level { get; private set; }

    public IReadOnlyDictionary<int, SkillData> Skill { get; private set; }

    public IReadOnlyDictionary<int, ItemData> Item { get; private set; }

    public IReadOnlyDictionary<int, List<DropItemData>> DropItem { get; private set; }

    // TODO(구조): 아래 Monster* 프로퍼티들은 외부 사용처가 0이고 MonsterData(MonsterDataAccessor)로 대체되었다.
    //             MonsterAmmo는 어디서도 대입되지 않는다. 에디터 컴파일 확인 후 삭제 검토.
    public IReadOnlyDictionary<int, GameObject> Monster { get; private set; }

    public IReadOnlyDictionary<int, int> MonsterAmmo { get; private set; }

    public IReadOnlyDictionary<int, string[]> MonsterNamePool { get; private set; }

    public IReadOnlyDictionary<int, string> MonsterName { get; private set; }

    public IReadOnlyDictionary<int, Define.MonsterType> MonsterFactionType { get; private set; }

    public IReadOnlyDictionary<int, int> MonsterMaxHp { get; private set; }

    public IReadOnlyDictionary<int, int> MonsterAttack { get; private set; }

    public IReadOnlyDictionary<int, float> MonsterSpeed { get; private set; }

    /// <summary>
    /// 몬스터 드롭 경험치 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, int> MonsterDropExp { get; private set; }

    /// <summary>
    /// 몬스터 드롭 골드 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, int> MonsterDropGold { get; private set; }

    /// <summary>
    /// 몬스터 드롭 테이블 ID 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, int> MonsterDropItemId { get; private set; }

    /// <summary>
    /// 상점별 판매 아이템 ID 목록입니다.
    /// </summary>
    public IReadOnlyDictionary<int, List<int>> Shop { get; private set; }

    /// <summary>
    /// 맵 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, MapData> Map { get; private set; }

    /// <summary>
    /// 퀘스트 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, QuestData> Quest { get; private set; }

    /// <summary>
    /// 퀘스트별 목표 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, List<QuestTargetData>> QuestTargetsByQuest { get; private set; }

    /// <summary>
    /// 퀘스트별 보상 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, List<QuestRewardData>> QuestRewardsByQuest { get; private set; }

    /// <summary>
    /// 퀘스트별 대화 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, List<QuestDialogueData>> QuestDialoguesByQuest { get; private set; }

    // TODO(구조): 어디서도 대입되지 않고 사용처도 0이다. 에디터 컴파일 확인 후 삭제 검토.
    /// <summary>
    /// 스킨 데이터입니다.
    /// </summary>
    public IReadOnlyDictionary<int, List<SkinnedData>> Skinned { get; private set; }

    #region === Bind (Loader 결과 → 프로퍼티) ===
    void BindProgression()
    {
        Start = _progressionDataLoader.Start;
        Level = _progressionDataLoader.Levels;
        Skill = _progressionDataLoader.Skills;
    }

    void BindItems()
    {
        Item = _itemDataLoader.Items;
        DropItem = _itemDataLoader.DropItems;
    }

    void BindMonsters()
    {
        Monster = _monsterDataLoader.Monsters;
        MonsterNamePool = _monsterDataLoader.MonsterNamePool;
        MonsterName = _monsterDataLoader.MonsterName;
        MonsterFactionType = _monsterDataLoader.MonsterFactionType;
        MonsterMaxHp = _monsterDataLoader.MonsterMaxHp;
        MonsterAttack = _monsterDataLoader.MonsterAttack;
        MonsterSpeed = _monsterDataLoader.MonsterSpeed;
        MonsterDropExp = _monsterDataLoader.MonsterDropExp;
        MonsterDropGold = _monsterDataLoader.MonsterDropGold;
        MonsterDropItemId = _monsterDataLoader.MonsterDropItemId;
    }

    void BindMaps()
    {
        Map = _mapDataLoader.Maps;
    }

    void BindShops()
    {
        Shop = _shopDataLoader.Shops;
    }

    void BindQuests()
    {
        Quest = _questDataLoader.Quests;
        QuestTargetsByQuest = _questDataLoader.TargetsByQuest;
        QuestRewardsByQuest = _questDataLoader.RewardsByQuest;
        QuestDialoguesByQuest = _questDataLoader.DialoguesByQuest;
    }
    #endregion
}
