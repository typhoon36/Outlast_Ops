using Scripts.UI.SubItem;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scripts.UI.Popup
{
    /*
     * File : UI_MessengerPopup.cs
     * Desc : 보험 반환 및 퀘스트 완료 보상을 표시하는 메신저 팝업입니다.
     */
    public class UI_MessengerPopup : UI_Popup
    {
        enum Gameobjects
        {
            SenderLayoutGroup,
            ItemLayoutGroup,
            BottomBar,
            PendingScrollView,
            MailboxScrollView,
        }

        enum Texts
        {
            CollectTargetText,
        }

        enum Buttons
        {
            ExitButton,
            CollectAllButton,
        }

        int _selectedTraderId = int.MinValue;
        float _refreshTimer;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            popupType = Define.Popup.Messenger;

            BindObject(typeof(Gameobjects));
            BindText(typeof(Texts));
            BindButton(typeof(Buttons));

            GetButton((int)Buttons.ExitButton).gameObject.BindEvent((PointerEventData _)
                => Managers.UI.ClosePopupUI(this));

            GetButton((int)Buttons.CollectAllButton).gameObject.BindEvent(OnCollectAllClicked);

            // 이전에 읽은 수락/실패 메시지는 메신저를 다시 열 때 정리
            Managers.Game.QuestMail?.PruneReadMessages();

            RefreshUI();

            return true;
        }

        void Update()
        {
            _refreshTimer += Time.deltaTime;

            if (_refreshTimer < 1f) return;

            _refreshTimer = 0f;
            RefreshUI();
        }

        /// <summary> 
        /// 유효한 퀘스트 우편인지 확인합니다.
        /// </summary>
        bool IsValidQuestMail(QuestMailEntry entry)
        {
            return entry != null && entry.quest != null;
        }

        /// <summary> 
        /// 메신저 화면을 갱신합니다. 
        /// </summary>
        void RefreshUI()
        {
            List<InsuranceEntry> pending
                = Managers.Game.Insurance?.Queue ?? new List<InsuranceEntry>();

            List<InsuranceEntry> mailbox
                = Managers.Game.Insurance?.Mailbox ?? new List<InsuranceEntry>();

            List<QuestMailEntry> questMail =
                Managers.Game.QuestMail?.Mailbox?.Where(IsValidQuestMail).ToList()
                ?? new List<QuestMailEntry>();

            List<int> traderIds = BuildSenderIdList(pending, mailbox, questMail);

            if (traderIds.Count > 0 && traderIds.Contains(_selectedTraderId) == false)
            {
                _selectedTraderId = traderIds[0];
            }
            else if (traderIds.Count == 0)
            {
                _selectedTraderId = int.MinValue;
            }

            RefreshSenderList(traderIds, pending, mailbox, questMail);

            RefreshDetailPanel(pending, mailbox, questMail);

            bool isCollectibleForSelected =
                mailbox.Any(entry => entry != null && entry.traderId == _selectedTraderId) ||
                questMail.Any(entry => entry.IsRewardMail && entry.quest.traderId == _selectedTraderId);

            GameObject bottomBar = GetObject((int)Gameobjects.BottomBar);
            if (bottomBar.IsNull() == false)
            {
                bottomBar.SetActive(isCollectibleForSelected);
            }

            GameObject collectAllButton = GetButton((int)Buttons.CollectAllButton)?.gameObject;
            if (collectAllButton.IsNull() == false)
            {
                collectAllButton.SetActive(isCollectibleForSelected);
            }
        }

        /// <summary>
        /// 상인별 메신저 목록을 구성합니다.
        /// </summary>
        List<int> BuildSenderIdList(List<InsuranceEntry> pending, List<InsuranceEntry> mailbox, List<QuestMailEntry> questMail)
        {
            List<int> withMailbox =
                mailbox.Where(entry => entry != null).Select(entry => entry.traderId).
                Concat(questMail.Where(IsValidQuestMail).Select(entry => entry.quest.traderId)).Distinct().ToList();

            List<int> pendingOnly =
                pending.Where(entry => entry != null).Select(entry => entry.traderId).Distinct()
                .Where(id => withMailbox.Contains(id) == false).ToList();

            withMailbox.AddRange(pendingOnly);
            return withMailbox;
        }

        /// <summary>
        /// 좌측 상인 목록을 갱신합니다.
        /// </summary>
        void RefreshSenderList(List<int> traderIds, List<InsuranceEntry> pending, List<InsuranceEntry> mailbox, List<QuestMailEntry> questMail)
        {
            GameObject senderParent = GetObject((int)Gameobjects.SenderLayoutGroup);

            if (senderParent == null) return;

            senderParent.transform.DestroyAllChildren();

            foreach (int traderId in traderIds)
            {
                List<InsuranceEntry> myMailbox =
                    mailbox.Where(entry => entry != null && entry.traderId == traderId).ToList();

                List<InsuranceEntry> myPending =
                    pending.Where(entry => entry != null && entry.traderId == traderId).ToList();

                List<QuestMailEntry> myQuestMail =
                    questMail.Where(entry => IsValidQuestMail(entry) && entry.quest.traderId == traderId).ToList();

                string traderName = Managers.Game.Insurance.GetTraderName(traderId);

                Sprite icon = ResolveTraderIcon(traderId);

                string previewText = BuildPreviewText(myMailbox, myPending, myQuestMail);

                bool hasUnclaimed = myMailbox.Count > 0 || myQuestMail.Any(e => e.IsRewardMail || !e.isRead);

                string dateText = FormatLatestDate(myMailbox, myPending, myQuestMail);

                UI_MessengerSenderRow row = Managers.UI.MakeSubItem<UI_MessengerSenderRow>(senderParent.transform);

                row.SetInfo(traderId, traderName, icon, previewText, dateText, hasUnclaimed,
                    traderId == _selectedTraderId, OnSenderSelected);
            }
        }

        #region Collect Callbacks

        void OnCollectOne(InsuranceEntry entry)
        {
            if (entry.IsNull() == true) return;

            ItemData item = Managers.Game.Insurance.Peek(entry);
            if (item.IsNull() == true) return;

            List<(ItemData, Action)> pairs = new List<(ItemData, Action)>
            {
                (item, () => Managers.Game.Insurance.ConfirmCollected(entry))
            };

            ShowRewardReceivedPopup(pairs);
            RefreshUI();
        }

        void OnCollectQuest(QuestMailEntry entry)
        {
            if (!IsValidQuestMail(entry) || !entry.IsRewardMail) return;

            List<ItemData> pendingItems = Managers.Game.QuestMail.Collect(entry);

            if (pendingItems != null && pendingItems.Count > 0)
            {
                List<(ItemData, Action)> pairs =
                    pendingItems.Where(item => item != null)
                    .Select(item => (item, (Action)(() => Managers.Game.QuestMail.ConfirmItemCollected(entry, item)))).ToList();

                ShowRewardReceivedPopup(pairs);
            }

            RefreshUI();
        }

        void OnCollectAllClicked(PointerEventData _ = null)
        {
            if (_selectedTraderId == int.MinValue) return;

            List<(ItemData item, Action onConfirmed)> pairs = new List<(ItemData item, Action onConfirmed)>();

            List<InsuranceEntry> insuranceEntries =
                (Managers.Game.Insurance?.Mailbox ?? new List<InsuranceEntry>()).
                Where(entry => entry != null && entry.traderId == _selectedTraderId).ToList();

            foreach (InsuranceEntry entry in insuranceEntries)
            {
                ItemData item = Managers.Game.Insurance.Peek(entry);

                if (item.IsNull() == true) continue;

                pairs.Add((item, () => Managers.Game.Insurance.ConfirmCollected(entry)));
            }

            List<QuestMailEntry> questEntries =
                (Managers.Game.QuestMail?.Mailbox ?? new List<QuestMailEntry>())
                .Where(entry => IsValidQuestMail(entry)
                && entry.IsRewardMail && entry.quest.traderId == _selectedTraderId).ToList();

            foreach (QuestMailEntry entry in questEntries)
            {
                List<ItemData> pendingItems = Managers.Game.QuestMail.Collect(entry);

                if (pendingItems == null) continue;

                foreach (ItemData item in pendingItems)
                {
                    if (item == null) continue;

                    pairs.Add((item, () => Managers.Game.QuestMail.ConfirmItemCollected(entry, item)));
                }
            }

            if (pairs.Count > 0)
            {
                ShowRewardReceivedPopup(pairs);
            }

            RefreshUI();
        }

        void OnSenderSelected(int traderId)
        {
            if (_selectedTraderId == traderId) return;

            _selectedTraderId = traderId;
            RefreshUI();
        }

        #endregion

        /// <summary>
        /// 상인별 최신 메일 날짜를 반환합니다.
        /// </summary>
        string FormatLatestDate(List<InsuranceEntry> myMailbox, List<InsuranceEntry> myPending, List<QuestMailEntry> myQuestMail)
        {
            DateTime? latest = null;

            foreach (InsuranceEntry entry in myMailbox)
            {
                if (entry == null) continue;

                DateTime date = UI_MessengerRow.GetTimestampFromObject(entry);

                if (latest == null || date > latest.Value)
                {
                    latest = date;
                }
            }

            foreach (InsuranceEntry entry in myPending)
            {
                if (entry == null) continue;

                DateTime date = UI_MessengerRow.GetTimestampFromObject(entry);

                if (latest == null || date > latest.Value)
                {
                    latest = date;
                }
            }

            foreach (QuestMailEntry entry in myQuestMail)
            {
                if (!IsValidQuestMail(entry)) continue;

                DateTime date = UI_MessengerRow.GetTimestampFromObject(entry);

                if (latest == null || date > latest.Value)
                {
                    latest = date;
                }
            }

            return latest.HasValue ? latest.Value.ToString("dd/MM") : string.Empty;
        }

        /// <summary>
        /// 상인별 최신 메일 미리보기 문구를 반환합니다.
        /// </summary>
        string BuildPreviewText(List<InsuranceEntry> myMailbox, List<InsuranceEntry> myPending, List<QuestMailEntry> myQuestMail)
        {
            QuestMailEntry latestQuest =
                myQuestMail.Where(IsValidQuestMail).LastOrDefault();

            if (latestQuest != null)
            {
                if (!string.IsNullOrEmpty(latestQuest.dialogueText))
                {
                    return Loc.Get(latestQuest.dialogueText);
                }

                switch (latestQuest.kind)
                {
                    case QuestMailKind.Accept:
                        return Loc.Format("{0} 수락", Loc.Get(latestQuest.quest.titleName));
                    case QuestMailKind.Fail:
                        return Loc.Format("{0} 실패", Loc.Get(latestQuest.quest.titleName));
                    default:
                        return Loc.Format("{0} 완료", Loc.Get(latestQuest.quest.titleName));
                }
            }

            InsuranceEntry latestMailbox =
                myMailbox.Where(entry => entry != null).LastOrDefault();

            if (latestMailbox != null)
            {
                string itemName =
                    latestMailbox.item != null ? Loc.Get(latestMailbox.item.itemName) : Loc.Get("아이템");


                return myMailbox.Count > 1 ?
                    Loc.Format("{0} 외 {1}건 도착", itemName, myMailbox.Count - 1)
                    : Loc.Format("{0} 도착", itemName);
            }

            InsuranceEntry latestPending =
                myPending
                    .Where(entry => entry != null)
                    .LastOrDefault();

            if (latestPending != null)
            {
                string itemName =
                    latestPending.item != null
                    ? Loc.Get(latestPending.item.itemName)
                    : Loc.Get("아이템");


                return myPending.Count > 1
                    ? Loc.Format("{0} 외 {1}건 배송중", itemName, myPending.Count - 1)
                    : Loc.Format("{0} 배송중", itemName);

            }

            return string.Empty;
        }

        /// <summary>
        /// 선택된 상인의 메일 상세 목록을 갱신합니다.
        /// </summary>
        void RefreshDetailPanel(
            List<InsuranceEntry> pending,
            List<InsuranceEntry> mailbox,
            List<QuestMailEntry> questMail)
        {
            GameObject parent =
                GetObject((int)Gameobjects.ItemLayoutGroup);

            if (parent == null)
            {
                return;
            }

            parent.transform.DestroyAllChildren();

            TextMeshProUGUI collectTarget =
                GetText((int)Texts.CollectTargetText);

            if (_selectedTraderId == int.MinValue)
            {
                if (collectTarget != null)
                {
                    collectTarget.text = string.Empty;
                }

                return;
            }

            if (collectTarget != null)
            {
                collectTarget.text =
                    Managers.Game.Insurance
                        .GetTraderName(_selectedTraderId) ??
                    string.Empty;
            }

            List<(DateTime time, object entry, int kind)> mixed =
                BuildSortedMessengerEntries(pending, mailbox, questMail);

            DateTime? lastDate = null;

            foreach (var item in mixed)
            {
                if (lastDate == null ||
                    lastDate.Value.Date != item.time.Date)
                {
                    UI_MessengerDateSeparator separator =
                        Managers.UI.MakeSubItem<
                            UI_MessengerDateSeparator>(
                            parent.transform);

                    separator.SetDate(item.time.Date);
                    lastDate = item.time.Date;
                }

                if (item.kind == 0)
                {
                    UI_MessengerRow row =
                        Managers.UI.MakeSubItem<
                            UI_MessengerRow>(
                            parent.transform);

                    QuestMailEntry questEntry =
                        (QuestMailEntry)item.entry;

                    row.SetInfo(
                        questEntry,
                        OnCollectQuest);

                    // 화면에 표시된 수락/실패 메시지는 읽음 처리 (보상 우편은 영향 없음)
                    Managers.Game.QuestMail?.MarkRead(questEntry);
                }
                else
                {
                    InsuranceEntry entry =
                        (InsuranceEntry)item.entry;

                    UI_MessengerRow row =
                        Managers.UI.MakeSubItem<
                            UI_MessengerRow>(
                            parent.transform);

                    row.SetInfo(
                        entry,
                        item.kind == 2
                            ? OnCollectOne
                            : null);
                }
            }
        }

        /// <summary>
        /// 선택된 상인의 퀘스트 및 보험 메일을 모아 시간순으로 반환합니다.
        /// kind는 퀘스트 메일, 배송 중 보험 메일, 도착한 보험 메일 순으로 구분합니다.
        /// </summary>
        List<(DateTime time, object entry, int kind)> BuildSortedMessengerEntries(
            List<InsuranceEntry> pending,
            List<InsuranceEntry> mailbox,
            List<QuestMailEntry> questMail)
        {
            List<(DateTime time, object entry, int kind)> entries =
                new List<(DateTime time, object entry, int kind)>();

            foreach (QuestMailEntry entry in questMail)
            {
                if (!IsValidQuestMail(entry) || entry.quest.traderId != _selectedTraderId)
                    continue;

                entries.Add((UI_MessengerRow.GetTimestampFromObject(entry), entry, 0));
            }

            AddInsuranceEntries(entries, pending, 1);
            AddInsuranceEntries(entries, mailbox, 2);

            return entries.OrderBy(item => item.time).ToList();
        }

        /// <summary>
        /// 선택된 상인의 보험 항목을 메일 목록에 지정된 유형으로 추가합니다.
        /// </summary>
        void AddInsuranceEntries(
            List<(DateTime time, object entry, int kind)> entries,
            List<InsuranceEntry> source,
            int kind)
        {
            foreach (InsuranceEntry entry in source)
            {
                if (entry == null || entry.traderId != _selectedTraderId)
                    continue;

                entries.Add((UI_MessengerRow.GetTimestampFromObject(entry), entry, kind));
            }
        }

        /// <summary>
        /// 실물 아이템 보상 수령 팝업을 표시합니다.
        /// </summary>
        void ShowRewardReceivedPopup(List<(ItemData item, Action onConfirmed)> pairs)
        {
            if (pairs == null || pairs.Count == 0)
            {
                return;
            }

            UI_RewardReceivedPopup popup =
                Managers.UI.ShowPopupUI<
                    UI_RewardReceivedPopup>();

            popup.SetInfo(pairs);
        }

        /// <summary>
        /// 상인 ID에 해당하는 상인 아이콘을 반환합니다.
        /// </summary>
        Sprite ResolveTraderIcon(int traderId)
        {
            var traders = Managers.Data.Traders;

            foreach (TraderData trader in traders)
            {
                if (trader != null &&
                    trader.traderId == traderId)
                {
                    return trader.traderIcon;
                }
            }

            return null;
        }
    }
}