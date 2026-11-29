using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 시작 정보, 레벨, 스킬 마스터 데이터를 파싱하고 보관합니다.
/// </summary>
public sealed class ProgressionDataLoader
{
    /// <summary>
    /// 게임 시작 기본 데이터입니다.
    /// </summary>
    public StartData Start { get; set; }

    /// <summary>
    /// 레벨별 경험치 데이터입니다.
    /// </summary>
    public Dictionary<int, LevelData> Levels
    {
        get;
        private set;
    }

    /// <summary>
    /// 스킬 데이터입니다.
    /// </summary>
    public Dictionary<int, SkillData> Skills
    {
        get;
        private set;
    }

    /// <summary>
    /// 진행도 데이터를 초기화합니다.
    /// </summary>
    public ProgressionDataLoader()
    {
        Reset();
    }

    /// <summary>
    /// 모든 진행도 데이터를 초기화합니다.
    /// </summary>
    public void Reset()
    {
        Start =
            null;

        Levels =
            new Dictionary<int, LevelData>();

        Skills =
            new Dictionary<int, SkillData>();
    }

    /// <summary>
    /// 진행도 관련 시트를 처리합니다.
    /// </summary>
    /// <param name="dataNumber">시트 식별자입니다.</param>
    /// <param name="data">시트 CSV 데이터입니다.</param>
    /// <returns>현재 Loader가 처리한 시트이면 true입니다.</returns>
    public bool TryLoad(string dataNumber, string data)
    {
        switch (dataNumber)
        {
            case Define.StartNumber:
                LoadStart(data);
                return true;

            case Define.LevelNumber:
                LoadLevels(data);
                return true;

            case Define.SkillNumber:
                LoadSkills(data);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// 시작 기본 데이터를 파싱합니다.
    /// </summary>
    /// <param name="data">시작 데이터 CSV 문자열입니다.</param>
    void LoadStart(
        string data)
    {
        List<string> lines =
            CsvParser.SplitLines(data);

        if (lines.Count <= 1)
        {
            Debug.LogError(
                "[ProgressionDataLoader] Start 데이터가 비어 있습니다.");

            return;
        }

        try
        {
            string[] row =
                CsvParser.ParseLine(lines[1]);

            Start =
                new StartData(
                    GetInt(row, 0),
                    GetInt(row, 1),
                    GetInt(row, 2),
                    GetInt(row, 3),
                    GetInt(row, 4),
                    GetInt(row, 5),
                    GetInt(row, 6),
                    GetInt(row, 7),
                    GetInt(row, 8),
                    GetInt(row, 9),
                    GetInt(row, 10),
                    GetInt(row, 11));
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"[ProgressionDataLoader] " +
                $"Start 데이터 파싱 실패: {exception}");
        }
    }

    /// <summary>
    /// 레벨 데이터를 파싱합니다.
    /// </summary>
    /// <param name="data">레벨 데이터 CSV 문자열입니다.</param>
    void LoadLevels(
        string data)
    {
        Levels =
            new Dictionary<int, LevelData>();

        List<string> lines =
            CsvParser.SplitLines(data);

        for (int rowIndex = 1;
             rowIndex < lines.Count;
             rowIndex++)
        {
            try
            {
                string[] row =
                    CsvParser.ParseLine(lines[rowIndex]);

                if (row.Length == 0 ||
                    string.IsNullOrEmpty(row[0]))
                {
                    continue;
                }

                LevelData levelData =
                    new LevelData(
                        GetInt(row, 0),
                        GetInt(row, 1));

                Levels.Add(
                    levelData.level,
                    levelData);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[ProgressionDataLoader] " +
                    $"Level row {rowIndex} 파싱 실패: {exception}");
            }
        }
    }

    /// <summary>
    /// 스킬 데이터를 파싱합니다.
    /// </summary>
    /// <param name="data">스킬 데이터 CSV 문자열입니다.</param>
    void LoadSkills(
        string data)
    {
        Skills =
            new Dictionary<int, SkillData>();

        List<string> lines =
            CsvParser.SplitLines(data);

        for (int rowIndex = 1;
             rowIndex < lines.Count;
             rowIndex++)
        {
            try
            {
                string[] row =
                    CsvParser.ParseLine(lines[rowIndex]);

                if (row.Length == 0 ||
                    string.IsNullOrEmpty(row[0]))
                {
                    continue;
                }

                int skillId =
                    GetInt(row, 0);

                string skillName =
                    GetString(row, 1);

                string discription =
                    GetString(row, 2);

                Sprite skillSprite =
                    null;

                string spriteName =
                    GetString(row, 3);

                if (string.IsNullOrEmpty(spriteName) == false)
                {
                    skillSprite =
                        Managers.Resource.Load<Sprite>(
                            "Art/UI/Skill/" +
                            spriteName);
                }

                List<Define.SkillEffect> skillEffects =
                    new List<Define.SkillEffect>();

                string effectText =
                    GetString(row, 4);

                if (string.IsNullOrEmpty(effectText) == false)
                {
                    string[] effects =
                        effectText.Split('|');

                    foreach (string effect in effects)
                    {
                        if (string.IsNullOrEmpty(effect))
                        {
                            continue;
                        }

                        if (Enum.TryParse(
                                effect.Trim(),
                                out Define.SkillEffect parsedEffect))
                        {
                            skillEffects.Add(
                                parsedEffect);
                        }
                        else
                        {
                            Debug.LogWarning(
                                $"[ProgressionDataLoader] " +
                                $"알 수 없는 SkillEffect " +
                                $"'{effect}' " +
                                $"(skillId: {skillId})");
                        }
                    }
                }

                SkillData skillData =
                    new SkillData(
                        skillId,
                        skillName,
                        discription,
                        skillSprite,
                        skillEffects);

                Skills.Add(
                    skillData.skillId,
                    skillData);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[ProgressionDataLoader] " +
                    $"Skill row {rowIndex} 파싱 실패: {exception}");
            }
        }
    }

    /// <summary>
    /// CSV 컬럼을 정수로 변환합니다.
    /// </summary>
    /// <param name="row">CSV 행입니다.</param>
    /// <param name="index">컬럼 인덱스입니다.</param>
    /// <returns>변환된 정수입니다.</returns>
    static int GetInt(
        string[] row,
        int index)
    {
        if (row == null ||
            row.Length <= index)
        {
            return 0;
        }

        return CsvValueParser.ParseInt(
            row[index]);
    }

    /// <summary>
    /// CSV 컬럼을 문자열로 반환합니다.
    /// </summary>
    /// <param name="row">CSV 행입니다.</param>
    /// <param name="index">컬럼 인덱스입니다.</param>
    /// <returns>컬럼 문자열입니다.</returns>
    static string GetString(
        string[] row,
        int index)
    {
        if (row == null ||
            row.Length <= index)
        {
            return string.Empty;
        }

        return row[index];
    }
}