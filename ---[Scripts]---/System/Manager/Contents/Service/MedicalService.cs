using UnityEngine;

// 치료 아이템 사용 채널링
public class MedicalService
{
    public bool IsChanneling { get; set; }
    public float Progress { get; set; }
    public Define.UseType CurrentUseType { get; set; }

    UseItemData _pendingItem;
    // 퀵슬롯 UI가 "지금 진행 중인 게 내 아이템인지" 확인할 수 있도록 외부 노출.
    // (OnProgress/OnCanceled/OnCompleted 이벤트 자체는 어떤 아이템인지 정보를 안 실어 보내므로 필요)
    public UseItemData PendingItem => _pendingItem;

    Define.BodyPart? _targetPart;
    float _timer;
    float _duration;
    float _channelStartTime;
    System.Action<UseItemData.UseResult> _onComplete;

    public static event System.Action<float> OnProgress;
    public static event System.Action OnCanceled;
    public static event System.Action<UseItemData.UseResult> OnCompleted;

    static readonly Define.UseType[] BodyTargetTypes =
    {
        Define.UseType.Splint, Define.UseType.MediKit,
        Define.UseType.SurgeryKit, Define.UseType.Tourniquet,
    };

    // 대상 부위가 필요한 타입인데 치료할 부위가 없으면(이미 다 나음) false.
    public bool TryStartTreatment(UseItemData item, System.Action<UseItemData.UseResult> onComplete = null)
    {
        if (IsChanneling || item == null || item.currentValue <= 0) return false;

        bool needsTarget = System.Array.IndexOf(BodyTargetTypes, item.useType) >= 0;

        Define.BodyPart? target = null;
        if (needsTarget)
        {
            target = AutoSelectTarget(item.useType);
            if (target == null) return false;
        }

        _pendingItem = item;
        _targetPart = target;
        _duration = item.ChannelDuration;
        _onComplete = onComplete;
        _timer = 0f;
        _channelStartTime = Time.time;
        CurrentUseType = item.useType;

        if (_duration <= 0f)
        {
            Complete();
            return true;
        }

        IsChanneling = true;
        Progress = 0f;
        return true;
    }

    public void CancelTreatment()
    {
        if (!IsChanneling) return;

        IsChanneling = false;
        Progress = 0f;
        _pendingItem = null;
        OnCanceled?.Invoke();
    }

    // GameManager.OnUpdate()에서 호출
    public void Tick(float deltaTime)
    {
        if (!IsChanneling) return;

        // 피격당했으면 즉시 취소
        if (PlayerHealth.LastHitTime > _channelStartTime)
        {
            CancelTreatment();
            return;
        }

        _timer += deltaTime;
        Progress = Mathf.Clamp01(_timer / _duration);
        OnProgress?.Invoke(Progress);

        if (_timer >= _duration)
            Complete();
    }

    void Complete()
    {
        IsChanneling = false;
        Progress = 1f;

        UseItemData.UseResult result = _pendingItem.UseItem(_targetPart);
        OnCompleted?.Invoke(result);
        _onComplete?.Invoke(result);

        _onComplete = null;
        _pendingItem = null;
    }

    // 사용 유형별로 가장 시급한 부위를 자동 선정
    Define.BodyPart? AutoSelectTarget(Define.UseType useType)
    {
        if (useType == Define.UseType.SurgeryKit)
        {
            for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
            {
                var part = (Define.BodyPart)i;
                BodyPartHealth bp = Managers.Game.GetPart(part);
                if (bp.IsDestroyed) return part;
            }
            return null;
        }

        for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
        {
            var part = (Define.BodyPart)i;
            BodyPartHealth bp = Managers.Game.GetPart(part);
            if (bp.IsDestroyed) continue;

            bool match = useType switch
            {
                Define.UseType.Bandage => bp.HasState(Define.BodyState.LightBleed),
                Define.UseType.Tourniquet => bp.HasState(Define.BodyState.HeavyBleed),
                Define.UseType.Splint => bp.HasState(Define.BodyState.Fracture),
                Define.UseType.MediKit => bp.currentHp < bp.maxHp,
                _ => false,
            };
            if (match) return part;
        }
        return null;
    }
}