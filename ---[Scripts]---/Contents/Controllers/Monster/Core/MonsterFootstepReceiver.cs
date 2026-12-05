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
    [SerializeField] float _audibleRange = 8f; // 플레이어와 이보다 멀면 발소리를 재생하지 않는다
    [SerializeField] string _footstepSoundPrefix = "Footstep/Default_";

    AudioSource _source;

    void Awake()
    {
        _source = GetComponentInParent<AudioSource>();
    }

    // Animation Event에서 이 메서드명을 지정
    public void OnFootstep()
    {
        Camera cam = Camera.main;
        if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > _audibleRange * _audibleRange) return;

        Managers.Sound.PlayAt(_source, $"{_footstepSoundPrefix}{Random.Range(1, 5)}");
        // 몬스터 발소리는 소리만 낸다. 소음 이벤트로 내보내면 자기 자신과 다른 좀비가 전부 듣고
        // 서로의 발소리를 따라 몰려다닌다. 소음 이벤트는 플레이어 총소리/문/폭발만 사용한다.
    }
}