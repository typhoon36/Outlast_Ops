using System.Collections.Generic;
using TMPro;
using UnityEngine;

/*
 * File: UI_AutoLocalizer.cs
 * Desc : UI_Base.Init()에서 자동으로 붙는 번역 컴포넌트. 프리팹에 직접 붙이지 않는다.
 *       - 자기 UI_Base 아래의 TMP 텍스트 중 StringData에 번역이 있는 것만 추적한다.
 *       - 언어가 바뀌면(SettingService.OnLanguageChanged) 추적 중인 글자를 바꾼다.
 *       - 코드가 나중에 바꾼 글자(수량, 이름 등)는 덮어쓰지 않는다.
 */
public class UI_AutoLocalizer : MonoBehaviour
{
    class Entry
    {
        public TMP_Text text;
        public string ko;               // 프리팹에 있던 한국어 원문 (키)
        public TMP_FontAsset koFont;    // 원래 폰트
        public string applied;          // 마지막으로 이 컴포넌트가 넣은 글자
    }

    readonly List<Entry> _entries = new List<Entry>();

    public static void Register(UI_Base owner)
    {
        if (owner == null) return;

        UI_AutoLocalizer localizer = owner.GetComponent<UI_AutoLocalizer>();
        if (localizer == null)
            localizer = owner.gameObject.AddComponent<UI_AutoLocalizer>();

        localizer.Collect(owner);
    }

    void Collect(UI_Base owner)
    {
        foreach (TMP_Text t in owner.GetComponentsInChildren<TMP_Text>(true))
        {
            // 하위 UI_Base(서브아이템 등)의 텍스트는 그쪽 Init에서 등록한다.
            if (t.GetComponentInParent<UI_Base>(true) != owner) continue;
            if (Loc.Has(t.text) == false) continue;

            _entries.Add(new Entry
            {
                text = t,
                ko = t.text.Replace("\r\n", "\n"),
                koFont = t.font,
                applied = t.text,
            });
        }

        Refresh(Loc.CurrentLanguage);
    }

    void OnEnable()
    {
        SettingService.OnLanguageChanged += Refresh;
        // 비활성 동안 놓친 언어 변경을 따라잡는다.
        if (_entries.Count > 0) Refresh(Loc.CurrentLanguage);
    }

    void OnDisable()
    {
        SettingService.OnLanguageChanged -= Refresh;
    }

    void Refresh(GameLanguage language)
    {
        foreach (Entry e in _entries)
        {
            if (e.text == null) continue;

            // 코드가 이 글자를 바꿨다면(동적 텍스트) 건드리지 않는다.
            if (e.text.text != e.applied) continue;

            string next = language == GameLanguage.Korean ? e.ko : Loc.Get(e.ko, language);
            e.text.text = next;
            e.applied = e.text.text;

            TMP_FontAsset font = language == GameLanguage.Korean
                ? e.koFont
                : (Loc.EnglishFont != null ? Loc.EnglishFont : e.koFont);
            if (font != null) e.text.font = font;
        }
    }
}