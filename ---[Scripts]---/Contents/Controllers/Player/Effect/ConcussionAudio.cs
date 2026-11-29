using UnityEngine;

/*
 * 뇌진탕 사운드 연출: 전체 소리 먹먹(Low-pass) + 이명(삐-) 루프.
 * 강도는 HealthService.ConcussionIntensity(0~1)를 따라간다. 플레이어 오브젝트에 부착.
 */
[DisallowMultipleComponent]
public class ConcussionAudio : MonoBehaviour
{
    [SerializeField] AudioClip _ringClip;                 // 이명 루프 클립
    [SerializeField, Range(0f, 1f)] float _ringVolume = 0.5f;
    [SerializeField] float _muffledCutoff = 800f;         // 최대 강도일 때 컷오프(Hz)

    AudioLowPassFilter _lowPass;
    AudioSource _ring;

    void Start()
    {
        // AudioListener 오브젝트의 필터는 리스너에 도달하는 모든 소리에 적용된다.
        AudioListener listener = FindAnyObjectByType<AudioListener>();
        if (listener == null) { enabled = false; return; }

        _lowPass = listener.GetComponent<AudioLowPassFilter>();
        if (_lowPass == null) _lowPass = listener.gameObject.AddComponent<AudioLowPassFilter>();
        _lowPass.enabled = false;

        _ring = gameObject.AddComponent<AudioSource>();
        _ring.clip = _ringClip;
        _ring.loop = true;
        _ring.playOnAwake = false;
        _ring.spatialBlend = 0f;               // 2D
        _ring.bypassListenerEffects = true;    // 먹먹 필터가 이명까지 죽이지 않도록 제외
        _ring.volume = 0f;
    }

    void Update()
    {
        float k = Managers.Game != null ? Managers.Game.Health.ConcussionIntensity : 0f;
        bool on = k > 0.01f;

        if (_lowPass.enabled != on) _lowPass.enabled = on;

        if (on)
        {
            // 주파수는 로그 스케일로 보간해야 귀에 자연스럽다
            _lowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(22000f), Mathf.Log(_muffledCutoff), k));
        }

        if (_ringClip == null) return;
        _ring.volume = k * _ringVolume;
        if (on && !_ring.isPlaying) _ring.Play();
        else if (!on && _ring.isPlaying) _ring.Stop();
    }
}
