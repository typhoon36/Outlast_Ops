using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_CharacterTabBar.cs
     * Desc : 스태시/인게임 공용 5탭(정보/장비/건강/스킬/임무) 탭바.
     * 스태시에서도 이 탭바를 쓴다(씬의 자체 TabBar는 UI_StashScene이 꺼둠).
     * 팝업 루트 CanvasScaler가 3840x2160일 때만 상단 150px 고정 레이아웃을 적용한다.
     */
    public class UI_CharacterTabBar : UI_Base
    {
        public enum Buttons
        {
            InfoTab, EquipTab,
            HealthTab, SkillTab,
            QuestTab, ExitButton,
        }

        public const float BarHeight = 150f;

        Button[] _tabButtons;

        /// <summary>상단 150px 고정 레이아웃이 적용됐는지(루트 CanvasScaler가 3840x2160일 때만 true).</summary>
        public bool TopLayoutApplied { get; private set; }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindButton(typeof(Buttons));

            _tabButtons = new Button[]
            {
                GetButton((int)Buttons.InfoTab),
                GetButton((int)Buttons.EquipTab),
                GetButton((int)Buttons.HealthTab),
                GetButton((int)Buttons.SkillTab),
                GetButton((int)Buttons.QuestTab),
            };


            for (int i = 0; i < _tabButtons.Length; i++)
            {
                if (_tabButtons[i] == null) continue;
                int index = i;
                _tabButtons[i].onClick.AddListener(() => CharacterHubRouter.OpenTab((Buttons)index));
            }

            // 가장 위에 열린 창부터 하나씩 닫는다. 스태시 기본 화면(인벤토리)은 닫지 않는다.
            // 스태시에서는 닫을 창이 없으면 메인메뉴로 돌아간다. (이전에는 아무 일도 일어나지 않았음)
            GetButton((int)Buttons.ExitButton)?.onClick.AddListener(OnClickExit);

            // 생성 직후엔 아무 탭도 열지 않는다 
            return true;
        }
        void OnClickExit()
        {
            bool isStash = Managers.Scene.CurrentScene != null
                && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;

            if (isStash)
                Scripts.UI.Scene.UI_StashScene.HandleBack();
            else
                Managers.UI.CloseTopPopupUI();
        }

        public static UI_CharacterTabBar Create(Transform parent)
        {
            UI_CharacterTabBar bar = Managers.UI.MakeSubItem<UI_CharacterTabBar>(parent);
            bar.ApplyTopLayout(parent);
            return bar;
        }

        // 프리팹 루트가 중앙 앵커 + 가로 0이라 부모에 붙인 뒤 위치가 불안정하다.
        // 버튼 좌표(왼쪽 위 기준)가 의도대로 나오도록 상단 stretch로 고정한다.
        void ApplyTopLayout(Transform parent)
        {
            CanvasScaler scaler = parent != null ? parent.GetComponentInParent<CanvasScaler>() : null;
            bool is4K = scaler != null
                && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                && Mathf.Approximately(scaler.referenceResolution.x, 3840f)
                && Mathf.Approximately(scaler.referenceResolution.y, 2160f);
            if (!is4K) return;

            TopLayoutApplied = true;

            RectTransform rt = transform as RectTransform;
            if (rt == null) return;

            rt.localScale = Vector3.one;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, BarHeight);
            rt.SetAsLastSibling();
        }
    }
}