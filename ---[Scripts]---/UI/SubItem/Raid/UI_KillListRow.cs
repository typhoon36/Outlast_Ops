using UnityEngine;

/*
 * File: UI_KillListRow.cs
 * Desc : 레이드 킬 목록 행
 */
public class UI_KillListRow : UI_Base
{
    enum Texts
    {
        IndexText,
        LocationText,
        TimeText,
        TargetNameText,
        StatusText,
        FactionText,
        WeaponText,
    }

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindText(typeof(Texts));

        return true;
    }

    public void SetInfo(int index, RaidRecord.KillRecord record)
    {
        SetText(Texts.IndexText, index.ToString());
        SetText(Texts.LocationText, record.location);

        int min = Mathf.FloorToInt(record.raidTime / 60f);
        int sec = Mathf.FloorToInt(record.raidTime % 60f);

        SetText(Texts.TimeText, $"{min:00}:{sec:00}");
        SetText(Texts.TargetNameText, record.targetName);
        SetText(Texts.StatusText, record.statusText);
        SetText(Texts.FactionText, record.faction);
        SetText(Texts.WeaponText, record.weaponName);
    }

    void SetText(Texts t, string value)
    {
        var comp = GetText((int)t);

        if (comp.IsNull() == false) comp.text = value;
    }
}