using System.Collections;
using TMPro;
using UnityEngine;

/*
 * File : UI_Guide.cs
 * Desc : 공용 메시지 UI
 */
public class UI_Guide : UI_Base
{
    [SerializeField] TextMeshProUGUI _messageText;
    [SerializeField] string _defaultSoundPath = "UI/GuideSfx";
    Color _color;
    Coroutine co;

    public void SetInfo(string messageText, Color color, string soundPath = null)
    {
        // 초기화
        _messageText.text = Loc.Get(messageText); // 번역 표에 없는 문장(보간 문자열 등)은 원문 그대로
        _messageText.transform.localPosition = Vector3.zero;
        _color = color;
        _messageText.color = _color;

        // 사운드
        string path = soundPath ?? _defaultSoundPath;
        if (string.IsNullOrEmpty(path) == false)
            Managers.Sound.Play(path, Define.Sound.UI);

        if (co.IsNull() == false) StopCoroutine(co);
        co = StartCoroutine(MessageCoroutine());
    }

    IEnumerator MessageCoroutine()
    {
        yield return new WaitForSeconds(1f);


        for (float i = 1.0f; i >= 0.0f; i -= 0.01f)
        {
            _color.a = i;
            _messageText.color = _color;

            _messageText.transform.localPosition += Vector3.up * 0.7f;

            yield return null;
        }

        Managers.Resource.Destroy(gameObject);
    }
}