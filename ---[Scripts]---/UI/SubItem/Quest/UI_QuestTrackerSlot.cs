using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_QuestTrackerSlot.cs
     * Desc : 스태시 임무 추적 팝업(UI_QuestTrackerPopup) 전용 행.
     */
    public class UI_QuestTrackerSlot : UI_Base
    {
        enum Gameobjects
        {
            ExpandPanel, // 인라인 상세 영역 전체 (기본 비활성)
            DetailRewardContent, // 상세 영역의 보상 아이콘 그리드
        }
        enum Images
        {
            TraderIconImage,
            QuestImage,
        }
        enum Texts
        {
            QuestTitleText,
            TypeText,
            ClassText,
            RegionText,
            StatusText,
            ProgressText,
            DetailDescText,
            DetailObjectiveText,
        }

        QuestData _quest;
        Action<QuestData, UI_QuestTrackerSlot> _onSelected;
        bool _isExpanded;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindImage(typeof(Images));
            BindText(typeof(Texts));

            gameObject.BindEvent(OnClickSlot, Define.UIEvent.Click);

            SetExpanded(false);

            return true;
        }

        public void SetInfo(QuestData quest, TraderData owner, Action<QuestData, UI_QuestTrackerSlot> onSelected)
        {
            _quest = quest;
            _onSelected = onSelected;

            if (GetImage((int)Images.TraderIconImage) != null && owner != null && owner.traderIcon != null)
                GetImage((int)Images.TraderIconImage).sprite = owner.traderIcon;

            if (GetText((int)Texts.QuestTitleText) != null)
                GetText((int)Texts.QuestTitleText).text = Loc.Get(quest.titleName);

            // 종류: QuestType(Locate/Kill/Item)
            if (GetText((int)Texts.TypeText) != null)
                GetText((int)Texts.TypeText).text = QuestTypeLabel(quest.questType);

            // Class: 해당 임무를 발주한 상인 기준 필요 우호도 레벨을 로마숫자로 표시.
            if (GetText((int)Texts.ClassText) != null)
                GetText((int)Texts.ClassText).text = LoyaltyRoman(quest.requiredLoyaltyLevel);

            if (GetText((int)Texts.RegionText) != null)
                GetText((int)Texts.RegionText).text = string.IsNullOrEmpty(quest.region) ? Loc.Get("아무 지역") : Loc.Get(quest.region);

            if (GetText((int)Texts.StatusText) != null)
                GetText((int)Texts.StatusText).text = quest.isClear ? Loc.Get("완료") : Loc.Get("진행 중");

            // [분리 테이블 배선] targets(N개 목표) 평균 진행률로 통일. 기존엔 목표 1개(targetCount) 기준이었음.
            List<(int current, int count, string desc, bool fir)> progress = quest.DisplayProgressList();

            if (GetText((int)Texts.ProgressText) != null)
            {
                float ratioSum = 0f;
                foreach (var t in progress)
                    ratioSum += t.count > 0 ? Mathf.Clamp01((float)t.current / t.count) : 0f;
                int percent = progress.Count > 0 ? Mathf.RoundToInt(ratioSum / progress.Count * 100f) : 0;
                GetText((int)Texts.ProgressText).text = $"{percent}%";
            }

            // 인라인 상세 영역 내용도 미리 채워둠 (펼칠 때 다시 계산할 필요 없게)
            if (GetText((int)Texts.DetailDescText) != null)
                GetText((int)Texts.DetailDescText).text = Loc.Get(quest.description);

            if (GetText((int)Texts.DetailObjectiveText) != null)
            {
                List<string> lines = new List<string>();
                foreach (var t in progress)
                    lines.Add($"{t.desc}  {t.current}/{t.count}");
                GetText((int)Texts.DetailObjectiveText).text = string.Join("\n", lines);
            }

            // 보상 아이콘 그리드 채우기
            FillRewardIcons(quest);

            // QuestImage: 임무별 삽화
            // (Quest 시트 QuestImage 컬럼 → Resources/Art/UI/Quest/Image/<이름>)
            // 지정이 없거나 파일을 못 찾으면 프리팹에 설정된 기본 이미지를 그대로 둔다.
            Image questImage = GetImage((int)Images.QuestImage);

            if (questImage != null && !string.IsNullOrEmpty(quest.questImageName))
            {
                Sprite questSprite =
                    Managers.Resource.Load<Sprite>("Art/UI/Quest/Image/" + quest.questImageName);

                if (questSprite != null)
                    questImage.sprite = questSprite;
            }

            SetExpanded(false);
        }

        /// <summary>
        /// 확장 상태를 설정합니다.
        /// 상세 영역이 활성화될 때 부모 레이아웃을 갱신하여 자동 정렬됩니다.
        /// </summary>
        /// <param name="expanded">확장 상태</param>
        public void SetExpanded(bool expanded)
        {
            _isExpanded = expanded;
            GameObject panel = GetObject((int)Gameobjects.ExpandPanel);
            if (panel.IsNull() == false)
            {
                panel.SetActive(expanded);
            }

            // 부모 레이아웃 그룹이 있으면 갱신 (자동 정렬 적용)
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                transform.parent?.GetComponent<RectTransform>());
        }

        /// <summary>
        /// 퀘스트 유형을 라벨로 변환.
        /// </summary>
        /// <param name="type">퀘스트 유형</param>
        /// <returns>라벨 문자열</returns>
        static string QuestTypeLabel(Define.QuestType type)
        {
            switch (type)
            {
                case Define.QuestType.Elimination: return Loc.Get("처치");
                case Define.QuestType.HandOverItem: return Loc.Get("제출");
                case Define.QuestType.FindItem: return Loc.Get("보유");
                case Define.QuestType.Visit: return Loc.Get("위치");
                case Define.QuestType.SurviveExtract: return Loc.Get("탈출");
                case Define.QuestType.PlaceItem: return Loc.Get("배치");
                case Define.QuestType.Mark: return Loc.Get("마킹");
                case Define.QuestType.Standing: return Loc.Get("평판");
                case Define.QuestType.Skill: return Loc.Get("숙련도");
                default: return "-";
            }
        }

        /// <summary>
        /// 로열티 레벨을 로마숫자로 변환. 1~3만 지원. 그 외는 "-"로 표시.
        /// </summary>
        /// <param name="level">로열티 레벨</param>
        /// <returns>로마 숫자로 표현된 레벨</returns>
        static string LoyaltyRoman(int level)
        {
            // 1~3만 지원. 그 외는 "-"로 표시.
            switch (level)
            {
                case 1: return "Ⅰ";
                case 2: return "II";
                case 3: return "III";
                default: return "-";
            }
        }

        /// <summary>
        /// 퀘스트 보상을 아이콘 그리드로 표시합니다.
        /// </summary>
        void FillRewardIcons(QuestData quest)
        {
            GameObject rewardContent = GetObject((int)Gameobjects.DetailRewardContent);
            if (rewardContent == null || quest == null)
            {
                return;
            }

            // 기존 아이콘 제거
            rewardContent.transform.DestroyAllChildren(true);

            // 보상 아이템들 추가
            List<RewardItem> rewardItems = quest.DisplayRewardItems();
            if (rewardItems != null && rewardItems.Count > 0)
            {
                foreach (RewardItem reward in rewardItems)
                {
                    if (reward == null) continue;

                    UI_QuestRewardIcon iconSlot =
                        Managers.UI.MakeSubItem<UI_QuestRewardIcon>(
                            parent: rewardContent.transform);

                    iconSlot.SetInfo(reward.ItemId, reward.itemCount);
                }
            }
        }

        void OnClickSlot(PointerEventData eventData)
        {
            if (_quest == null) return;

            _onSelected?.Invoke(_quest, this);
        }
    }
}