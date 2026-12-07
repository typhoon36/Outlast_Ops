using TMPro;
using UnityEngine;
using Scripts.UI.Popup;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_BottomMenuBar.cs
     * Desc : 하단 공용 메뉴바
     */
    public class UI_BottomMenuBar : UI_Base
    {
        enum Buttons
        {
            MainMenuButton,

            CharacterButton,
            TraderButton,
            MessengerButton,
            SettingButton,
        }

        enum Texts
        {
            MessengerCountText,
        }

        enum GameObjects
        {
            MessengerCountObject,
        }

        float _refreshTimer;
        bool _hideMessengerBadge;
        int _lastMessageCount = -1;

        public static UI_BottomMenuBar Create(Transform parent)
        {
            UI_BottomMenuBar bar = Managers.UI.MakeSubItem<UI_BottomMenuBar>(parent);

            // SetParent(worldPositionStays:true)로 틀어진 값 + 풀 재사용 잔여값 초기화
            RectTransform rt = (RectTransform)bar.transform;
            rt.anchorMin = new Vector2(0f, 0f);   // 하단 좌우 stretch
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, UI_Popup.BottomBarHeight);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.SetAsLastSibling(); // 팝업 콘텐츠 위에 그리기

            return bar;
        }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindButton(typeof(Buttons));
            BindText(typeof(Texts));
            BindObject(typeof(GameObjects));

            GetButton((int)Buttons.MainMenuButton)?.onClick.AddListener(OnClickMainMenu);

            GetButton((int)Buttons.CharacterButton)?.onClick.AddListener(OnClickCharacter);

            GetButton((int)Buttons.TraderButton)?.onClick.AddListener(OnClickTrader);

            GetButton((int)Buttons.MessengerButton)?.onClick.AddListener(OnClickMessenger);

            GetButton((int)Buttons.SettingButton)?.onClick.AddListener(() => Managers.UI.ShowPopupUI<UI_SettingPopup>());

            RefreshUI();

            return true;
        }


        void Update()
        {
            _refreshTimer += Time.deltaTime;

            if (_refreshTimer < 0.5f) return;

            _refreshTimer = 0f;
            RefreshUI();
        }

        // 스태시에서 나갈 때만 그리드 변경을 Managers.Game 데이터에 반영한다.
        // (스태시가 아닌 씬의 낡은 팝업 그리드로 데이터를 덮어쓰지 않도록 씬을 확인한다)
        static void SyncStashGridsIfInStash()
        {
            bool inStash = Managers.Scene.CurrentScene != null
                && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
            if (inStash && UI_InvenPopup.Instance != null) UI_InvenPopup.Instance.SaveAllToData();
        }

        void OnClickMainMenu()
        {
            // 스태시에서 나갈 때만: 그리드 변경(탄약 차감 등)을 데이터에 먼저 반영한 뒤 저장
            // (스태시가 아닌 씬의 낡은 팝업 그리드로 데이터를 덮어쓰지 않도록 씬을 확인한다)
            SyncStashGridsIfInStash();
            Managers.Game.SaveGame();

            Managers.Scene.LoadScene(Define.Scene.Title);
        }

        void OnClickCharacter()
        {
            SyncStashGridsIfInStash();
            Managers.Scene.LoadScene(Define.Scene.Stash);
        }

        void OnClickTrader()
        {
            SyncStashGridsIfInStash();
            Managers.Scene.LoadScene(Define.Scene.TraderList);
        }

        void OnClickMessenger()
        {
            // 현재 도착한 메신저를 확인한 것으로 처리
            _hideMessengerBadge = true;

            RefreshUI();

            Managers.UI.ShowPopupUI<UI_MessengerPopup>();
        }

        public void RefreshUI()
        {
            TextMeshProUGUI countText =
                GetText((int)Texts.MessengerCountText);

            GameObject countObject =
                GetObject((int)GameObjects.MessengerCountObject);

            if (countText == null || countObject == null)
            {
                return;
            }

            int messageCount = 0;

            // 보험 도착 우편
            if (Managers.Game.Insurance?.Mailbox != null)
            {
                foreach (InsuranceEntry entry
                    in Managers.Game.Insurance.Mailbox)
                {
                    if (entry != null)
                    {
                        messageCount++;
                    }
                }
            }

            // 퀘스트 관련 우편
            if (Managers.Game.QuestMail?.Mailbox != null)
            {
                foreach (QuestMailEntry entry
                    in Managers.Game.QuestMail.Mailbox)
                {
                    if (entry != null && entry.quest != null)
                    {
                        messageCount++;
                    }
                }
            }

            bool hasNewMessage = _lastMessageCount >= 0 && messageCount > _lastMessageCount;

            if (hasNewMessage)
            {
                // 확인 후 새 메신저가 도착하면 뱃지를 다시 표시
                _hideMessengerBadge = false;
            }

            if (messageCount == 0)
            {
                // 모든 메신저가 사라지면 다음 도착을 새 메신저로 처리
                _hideMessengerBadge = false;
            }

            _lastMessageCount = messageCount;

            bool showBadge =
                messageCount > 0 &&
                !_hideMessengerBadge;

            countObject.SetActive(showBadge);

            if (messageCount > 0)
            {
                countText.text = messageCount > 99 ? "99+" : messageCount.ToString();
            }
        }
    }
}