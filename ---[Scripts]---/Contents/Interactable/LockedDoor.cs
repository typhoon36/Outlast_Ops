using System.Collections.Generic;
using Scripts.Contents.Interactable.Commands;
using UnityEngine;

/*
 * File : LockedDoor.cs
 * Desc : 열쇠로 잠긴 문/캐비닛 오브젝트.
 *
 * [MEMO] 
 * "문 열기" / "발로 차기" 두 동작을 LockedDoor 내부 메서드 대신
 * OpenDoorWithKeyCommand / KickDoorOpenCommand 커맨드 객체로 분리했다(커맨드 패턴).
 * LockedDoor는 이제 문 자체의 상태(잠김 여부, 콜라이더, 애니메이터)만 책임지고,
 * "어떻게 열리는가"는 각 커맨드가 책임진다. 동작 결과는 기존과 완전히 동일하다.
 */

[DisallowMultipleComponent]
public class LockedDoor : MonoBehaviour, IInteractable, IInteractOptions
{
    [Header("Door Info")]
    [SerializeField] string _doorName = "문";

    // KeyItemData.targetDoorId와 동일한 문자열을 지정해야 함.
    [SerializeField] string _doorId = "";

    [Header("Open Behaviour")]
    [SerializeField] Collider _blockingCollider; // 문이 열리면 비활성화할 충돌체 (통과 가능하게)
    [SerializeField] Animator _animator;         // 있으면 "isOpen" bool 파라미터를 사용
    [SerializeField] string _openBoolParam = "isOpen";

    [Header("Kick (발로 차기)")]
    [SerializeField, Min(0f)] float _kickNoiseRadius = 15f;

    // 한 번 열쇠로 열리면(또는 발로 차면) 이번 raid 세션 동안은 잠기지 않는다.
    bool _isLocked = true;

    // 커맨드들이 문 상태를 읽고/바꿀 수 있도록 노출하는 최소한의 공개 API.
    public bool IsLocked => _isLocked;
    public string DoorId => _doorId;
    public string DoorName => _doorName;
    public float KickNoiseRadius => _kickNoiseRadius;

    IInteractionCommand _openWithKeyCommand;
    IInteractionCommand _kickOpenCommand;

    void Awake()
    {
        // 커맨드는 상태를 갖지 않고 this(LockedDoor)만 참조하므로 매번 새로 만들 필요 없이
        // 한 번만 생성해 재사용한다.
        _openWithKeyCommand = new OpenDoorWithKeyCommand(this);
        _kickOpenCommand = new KickDoorOpenCommand(this);
    }

    public void Interact(GameObject interactor)
    {
        _openWithKeyCommand.Execute(interactor);
    }

    public IReadOnlyList<InteractOptionData> GetInteractOptions(GameObject interactor)
    {
        // 열려있다면 안띄우기
        if (!_isLocked)
        {
            return System.Array.Empty<InteractOptionData>();
        }

        // 안열려있으면 아래와같이 띄워짐.
        return new[]
        {
            new InteractOptionData(_openWithKeyCommand),
            new InteractOptionData(_kickOpenCommand),
        };
    }

    // 커맨드에서 호출하는 상태 변경/동작 메서드.
    public void SetUnlocked() => _isLocked = false;

    public void Open()
    {
        if (_blockingCollider != null)
            _blockingCollider.enabled = false;

        if (_animator != null)
            _animator.SetBool(_openBoolParam, true);
    }
}
