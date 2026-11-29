using UnityEngine;

/*
 * File : MonstereFootstepReceiver.cs
 * <Desc>
 * 몬스터 발걸음 사운드 컴포넌트
 * - 애니메이션 이벤트 함수로 랜덤으로 발걸음 소리 호출.
 * 
 * [Memo]
 * - 애니메이션할 오브젝트에 컴포넌트 추가 후 경로 지정한 곳에 SFX파일 임포트
 * (예 : FootStep/Default라면 Resources/Sounds/FootStep/Default_숫자로 사운드파일 임포트)
 */
public class MonsterFootstepReceiver : MonoBehaviour
{
    [SerializeField] float _hearRadius = 6f;
    [SerializeField] string _footstepSoundPrefix = "Footstep/Default_";

    AudioSource _source;

    void Awake()
    {
        _source = GetComponentInParent<AudioSource>();
    }

    // Animation Event에서 이 메서드명을 지정
    public void OnFootstep()
    {
        Managers.Sound.PlayAt(_source, $"{_footstepSoundPrefix}{Random.Range(1, 5)}");
        NoiseAlertSystem.Emit(transform.position, _hearRadius);
    }
}