using UnityEngine;

namespace Scripts.Contents
{
    /*
      * File : QuestPlaceItemSpot.cs
      * Desc : PlaceItem(아이템 배치) 타입 퀘스트용 월드 오브젝트.
      *        레벨에 배치해두고 requiredItemId를 해당 QuestData.targetId와 동일하게 지정한다.
      *        플레이어가 상호작용하면 인벤토리(스태시 포함 전체)에서 아이템 1개를 소모하고
      *        QuestManager.NotifyItemPlaced()로 진행도를 올린다.
      */
    public class QuestPlaceItemSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] int requiredItemId;
        [SerializeField] string _spotName = "배치 지점";
        [SerializeField] bool requireFoundInRaid = false; // QuestData.requireFoundInRaid와 맞춰줄 것

        // 완료된 배치는 재사용 못 하게 막을지 여부.
        // false면 여러 번 배치 가능(예: 여러 스팟에 나눠 배치하는 퀘스트).
        [SerializeField] bool consumeOncePerSpot = true;

        bool _alreadyPlaced;

        public void Interact(GameObject interactor)
        {
            if (consumeOncePerSpot && _alreadyPlaced)
            {
                return;
            }

            if (!Managers.Game.Inventory.TryConsumeItemAcrossPlayer(requiredItemId, 1, requireFoundInRaid))
            {
                return;
            }

            _alreadyPlaced = true;
            QuestManager.NotifyItemPlaced(requiredItemId);

            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(
                Loc.Format("{0}: 아이템을 배치했습니다.",
                Loc.Get(_spotName)),
                Color.cyan);
        }
    }
}