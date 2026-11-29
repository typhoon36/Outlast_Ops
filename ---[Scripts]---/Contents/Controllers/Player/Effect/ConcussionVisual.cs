using UnityEngine;
using UnityEngine.Rendering;

/* 
 * 뇌진탕 화면 연출 (URP Volume).
 */
[RequireComponent(typeof(Volume))]
public class ConcussionVisual : MonoBehaviour
{
    Volume _volume;

    void Awake() { _volume = GetComponent<Volume>(); _volume.weight = 0f; }

    void Update() => _volume.weight = Managers.Game != null ? Managers.Game.Health.ConcussionIntensity : 0f;

    void OnDisable() { if (_volume) _volume.weight = 0f; }
}