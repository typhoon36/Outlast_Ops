using UnityEngine;

/*
 * File : MapData.cs
 * Desc : 맵 선택 화면에서 사용하는 맵 마스터 데이터.
 */
public sealed class MapData
{
    /// <summary>
    /// 맵 ID입니다.
    /// </summary>
    public int id { get; }

    /// <summary>
    /// 맵 이름입니다.
    /// </summary>
    public string mapName { get; }

    /// <summary>
    /// 맵 설명입니다.
    /// </summary>
    public string description { get; }

    /// <summary>
    /// 맵 권장 레벨입니다.
    /// </summary>
    public int recommendedLevel { get; }

    /// <summary>
    /// 맵 아이콘입니다.
    /// </summary>
    public Sprite mapIcon { get; }

    /// <summary>
    /// 낮 시작 시간 표시 문자열입니다.
    /// </summary>
    public string dayStartTime { get; }

    /// <summary>
    /// 밤 시작 시간 표시 문자열입니다.
    /// </summary>
    public string nightStartTime { get; }

    /// <summary>
    /// 이 맵에서 사용할 Unity 씬 이름입니다.
    /// </summary>
    public string sceneName { get; }

    /// <summary>
    /// 맵 마스터 데이터를 생성합니다.
    /// </summary>
    /// <param name="id">맵 ID입니다.</param>
    /// <param name="mapName">맵 이름입니다.</param>
    /// <param name="description">맵 설명입니다.</param>
    /// <param name="recommendedLevel">맵 권장 레벨입니다.</param>
    /// <param name="mapIcon">맵 아이콘입니다.</param>
    /// <param name="dayStartTime">낮 시작 시간입니다.</param>
    /// <param name="nightStartTime">밤 시작 시간입니다.</param>
    /// <param name="sceneName">이 맵에서 사용할 Unity 씬 이름입니다.</param>
    public MapData(
        int id,
        string mapName,
        string description,
        int recommendedLevel,
        Sprite mapIcon,
        string dayStartTime,
        string nightStartTime,
        string sceneName)
    {
        this.id = id;
        this.mapName = mapName;
        this.description = description;
        this.recommendedLevel = recommendedLevel;
        this.mapIcon = mapIcon;
        this.dayStartTime = dayStartTime;
        this.nightStartTime = nightStartTime;
        this.sceneName = sceneName;
    }
}