using UnityEngine;

/*
 * 출혈 화면 연출 (URP Full Screen).
 * 강도는 HealthService.BleedIntensity(0~1)를 따라간다.
 */
public class BleedVisual : MonoBehaviour
{
    [SerializeField] Material _material;       // Renderer Feature에 연결한 머티리얼과 같은 에셋
    [SerializeField] float _riseSpeed = 3f;    // 출혈이 걸릴 때 강도가 오르는 속도(초당)
    [SerializeField] float _fallSpeed = 0.6f;  // 지혈 후 강도가 내려가는 속도(초당)

    static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    float _current;

    void Awake() => Apply(0f);

    void Update()
    {
        var health = Managers.Game != null ? Managers.Game.Health : null;
        float target = health != null ? health.BleedIntensity : 0f;

        float speed = target > _current ? _riseSpeed : _fallSpeed;

        _current = Mathf.MoveTowards(_current, target, speed * Time.deltaTime);
        Apply(_current);
    }

    void OnDisable() => Apply(0f);

    void Apply(float value)
    {
        if (_material != null) _material.SetFloat(IntensityId, value);
    }
}