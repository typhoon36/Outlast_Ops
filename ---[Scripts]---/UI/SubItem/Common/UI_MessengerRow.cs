using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using System;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_MessengerRow.cs
     * Desc : 한 줄 UI: 퀘스트 대사(말풍선) + 보험(배송/도착) 항목을 모두 처리
     */
    public class UI_MessengerRow : UI_Base
    {
        enum Texts { MessageText, StatusText, CollectButtonText, TimestampText }
        enum Buttons { CollectButton, }

        InsuranceEntry _entry;
        Action<InsuranceEntry> _onCollect;
        QuestMailEntry _questEntry;
        Action<QuestMailEntry> _onCollectQuest;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindText(typeof(Texts));
            BindButton(typeof(Buttons));

            GetButton((int)Buttons.CollectButton).gameObject.BindEvent(OnCollectClicked);

            return true;
        }

        // 보험 항목(아이템 보상)
        public void SetInfo(InsuranceEntry entry, Action<InsuranceEntry> onCollect)
        {
            _entry = entry;
            _onCollect = onCollect;
            _questEntry = null;
            _onCollectQuest = null;

            // MessageText를 아이템 이름/한 줄 요약으로 사용
            TextMeshProUGUI msg = GetText((int)Texts.MessageText);
            if (msg != null)
                msg.text = entry.item != null ? Loc.Get(entry.item.itemName) : Loc.Get("(알 수 없음)");

            bool isPending = onCollect == null;

            TextMeshProUGUI statusText = GetText((int)Texts.StatusText);
            if (statusText != null)
            {
                statusText.text = isPending
                    ? FormatRemaining(Managers.Game.Insurance.GetRemainingSec(entry))
                    : FormatExpire(Managers.Game.Insurance.GetExpireRemainingSec(entry));
            }

            TextMeshProUGUI timeText = GetText((int)Texts.TimestampText);
            if (timeText != null)
                timeText.text = FormatTime(GetTimestampFromObject(entry));

            GameObject collectBtn = GetButton((int)Buttons.CollectButton)?.gameObject;
            if (collectBtn != null)
                collectBtn.SetActive(!isPending);
        }

        // 퀘스트 메시지(말풍선 + 보상 바). MessageText에 대사를 풀로 넣고 StatusText는 보상 요약으로 사용.
        public void SetInfo(QuestMailEntry entry, Action<QuestMailEntry> onCollect)
        {
            _questEntry = entry;
            _onCollectQuest = onCollect;
            _entry = null;
            _onCollect = null;

            TextMeshProUGUI msg = GetText((int)Texts.MessageText);
            if (msg != null)
            {
                msg.text = !string.IsNullOrEmpty(entry.dialogueText)
                    ? Loc.Get(entry.dialogueText)
                    : entry.kind == QuestMailKind.Accept
                        ? Loc.Format("{0} 수락", Loc.Get(entry.quest.titleName))
                        : entry.kind == QuestMailKind.Fail
                            ? Loc.Format("{0} 실패 - 다시 수락할 수 있습니다", Loc.Get(entry.quest.titleName))
                            : Loc.Format("{0} 완료", Loc.Get(entry.quest.titleName));
            }

            TextMeshProUGUI statusText = GetText((int)Texts.StatusText);
            if (statusText != null && entry.kind != QuestMailKind.Clear)
            {
                statusText.text = entry.kind == QuestMailKind.Accept
                    ? Loc.Get("임무 수락")
                    : Loc.Get("임무 실패 - 다시 수락 가능");
            }

            TextMeshProUGUI timeText = GetText((int)Texts.TimestampText);
            if (timeText != null)
                timeText.text = FormatTime(GetTimestampFromObject(entry));

            GameObject collectBtn = GetButton((int)Buttons.CollectButton)?.gameObject;
            if (collectBtn != null) collectBtn.SetActive(entry.IsRewardMail);
        }

        void OnCollectClicked(PointerEventData _ = null)
        {
            if (_questEntry != null) { _onCollectQuest?.Invoke(_questEntry); }
            else { _onCollect?.Invoke(_entry); }
        }

        static string FormatRemaining(float sec)
        {
            if (sec <= 0f) return Loc.Get("도착 처리 중");
            TimeSpan t = TimeSpan.FromSeconds(sec);
            return t.TotalHours >= 1
                ? Loc.Format("{0}시간 {1}분 후 도착", (int)t.TotalHours, t.Minutes)
                : Loc.Format("{0}분 {1}초 후 도착", t.Minutes, t.Seconds);
        }

        static string FormatExpire(float sec)
        {
            if (sec < 0f) return Loc.Get("받기 대기 중");
            if (sec <= 0f) return Loc.Get("기한 만료 처리 중");
            TimeSpan t = TimeSpan.FromSeconds(sec);
            return t.TotalHours >= 1
                ? Loc.Format("수령 기한: {0}시간 {1}분 남음", (int)t.TotalHours, t.Minutes)
                : Loc.Format("수령 기한: {0}분 {1}초 남음", t.Minutes, t.Seconds);
        }

        public static string FormatTime(DateTime dt) { return dt.ToString("HH:mm"); }

        public static DateTime GetTimestampFromObject(object obj)
        {
            if (obj is InsuranceEntry insurance)
            {
                return insurance.returnTimeTicks > 0
                    ? new DateTime(insurance.returnTimeTicks, DateTimeKind.Utc).ToLocalTime()
                    : DateTime.Now;
            }

            if (obj is QuestMailEntry quest)
            {
                return quest.arrivalTimeTicks > 0
                    ? new DateTime(quest.arrivalTimeTicks, DateTimeKind.Utc).ToLocalTime()
                    : DateTime.Now;
            }

            return DateTime.Now;
        }
    }
}