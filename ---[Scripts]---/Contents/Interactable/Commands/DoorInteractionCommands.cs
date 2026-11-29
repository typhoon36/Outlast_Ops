using UnityEngine;

namespace Scripts.Contents.Interactable.Commands
{
    /*
     * LockedDoor의 두 상호작용("문 열기", "발로 차기")을 각각 독립된 커맨드 객체로 분리했다.
     * 기존에는 두 메서드(TryOpenWithKey/KickOpen)가 LockedDoor 안에 있고 InteractOptionData가
     * 메서드 그룹을 그대로 델리게이트로 넘기는 구조였다. 동작은 동일하지만, 커맨드 객체로
     * 분리하면 LockedDoor 클래스 자체는 문의 상태(_isLocked, 콜라이더, 애니메이터)만 들고
     * 있고 "어떻게 열 것인가"의 각 방식은 별도 클래스가 책임지게 되어 SRP가 더 명확해진다.
     */

    public sealed class OpenDoorWithKeyCommand : IInteractionCommand
    {
        private readonly LockedDoor _door;

        public OpenDoorWithKeyCommand(LockedDoor door) => _door = door;

        public string Label => Loc.Get("문 열기");

        public bool CanExecute(GameObject interactor) => _door.IsLocked;

        public void Execute(GameObject interactor)
        {
            KeyItemData key = Managers.Game.Inventory.FindKeyForDoor(_door.DoorId);

            if (key == null)
            {
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo("맞는 열쇠가 필요합니다.", Color.red);
                return;
            }

            Managers.Game.Inventory.ConsumeKeyCharge(key);
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("잠금 해제.", Color.cyan);

            _door.SetUnlocked();
            _door.Open();
        }
    }

    public sealed class KickDoorOpenCommand : IInteractionCommand
    {
        private readonly LockedDoor _door;

        public KickDoorOpenCommand(LockedDoor door) => _door = door;

        public string Label => Loc.Get("발로 차기");

        public bool CanExecute(GameObject interactor) => _door.IsLocked;

        public void Execute(GameObject interactor)
        {
            _door.SetUnlocked();

            NoiseAlertSystem.Emit(_door.transform.position, _door.KickNoiseRadius);
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo
                (Loc.Format("{0}: 문을 발로 차서 열었습니다.",
                Loc.Get(_door.DoorName)),
                Color.yellow);


            _door.Open();
        }
    }
}
