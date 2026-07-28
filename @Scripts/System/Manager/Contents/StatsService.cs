using UnityEngine;



public class StatsService
{
     readonly GameData _gameData;

    public StatsService(GameData gameData)
    {
        _gameData = gameData;
    }

    public float Exp
    {
        get { return _gameData.Exp; }
        set { _gameData.Exp = value; RefreshExp(); }
    }

    public float TotalExp
    {
        get { return _gameData.TotalExp; }
        set { _gameData.TotalExp = value; }
    }

    public int Level
    {
        get { return _gameData.Level; }
        set { _gameData.Level = value; }
    }

    public int STR
    {
        get { return _gameData.STR; }
        set { _gameData.STR = value; }
    }

    
    public int MoveSpeed
    {
        get { return _gameData.MoveSpeed; }
        set { _gameData.MoveSpeed = value; }
    }

    public int Thirst
    {
        get { return _gameData.Thirst; }
        set { _gameData.Thirst = Mathf.Clamp(value, 0, MaxThirst); }
    }

    public int MaxThirst
    {
        get { return _gameData.MaxThirst; }
        set { _gameData.MaxThirst = value; }
    }

    public int Hunger
    {
        get { return _gameData.Hunger; }
        set { _gameData.Hunger = Mathf.Clamp(value, 0, MaxHunger); }
    }

    public int MaxHunger
    {
        get { return _gameData.MaxHunger; }
        set { _gameData.MaxHunger = value; }
    }

    public int Stamina
    {
        get { return _gameData.Stamina; }
        set { _gameData.Stamina = Mathf.Clamp(value, 0, MaxStamina); }
    }

    public int MaxStamina
    {
        get { return _gameData.MaxStamina; }
        set { _gameData.MaxStamina = value; }
    }

    public int AimStamina
    {
        get { return _gameData.AimStamina; }
        set { _gameData.AimStamina = Mathf.Clamp(value, 0, MaxAimStamina); }
    }

    public int MaxAimStamina
    {
        get { return _gameData.MaxAimStamina; }
        set { _gameData.MaxAimStamina = value; }
    }

    public int Gold
    {
        get { return _gameData.Gold; }
        set { _gameData.Gold = value; }
    }


    public void RefreshExp()
    {
        if (Managers.Data.Level.ContainsKey(Level + 1) == false)
        {
            Debug.Log("만렙 입니다!");
            return;
        }

        if (Exp < TotalExp)
            return;

        RefreshStat(++Level);
        Managers.UI.MakeSubItem<UI_Guide>().SetInfo($"Level Up!! \n({Level}) \n\n\n\n\n\n\n\n\n", Color.yellow);
        Debug.Log("Level UP!!");
    }

    public void RefreshStat(int level)
    {
        Debug.Log("RefreshStat Level : " + level);
        LevelData stat = Managers.Data.Level[level];

        Exp = 0;
        TotalExp = stat.totalExp;
    }
}