using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;



public static class Extension
{
    public static T GetOrAddComponent<T>(this GameObject go) where T : UnityEngine.Component
    {
        return ComponentUtil.GetOrAddComponent<T>(go);
    }

    
    public static void BindEvent(this GameObject go, Action<PointerEventData> action, Define.UIEvent type = Define.UIEvent.Click)
    {
        UI_Base.BindEvent(go, action, type);
    }

    // null 체크
    public static bool IsNull(this UnityEngine.Object go) { return ReferenceEquals(go, null); }
    public static bool IsNull(this System.Object go) { return ReferenceEquals(go, null); }

    // 유니티 오브젝트의 Fake Null 체크
    public static bool IsFakeNull(this UnityEngine.Object go) { return (go.IsNull() == false && go == true) == false; }

    //객체 유효성 체크
    public static bool isValid(this GameObject go) { return go.IsNull() == false && go.activeSelf == true; }

    // 자식 오브젝트 모두 제거(인벤토리 슬롯 초기화 등에서 사용)
    public static void DestroyAllChildren(this Transform trans)
    {
        if (trans == null) return;

        // 자식 오브젝트를 역순으로 제거
        for (int i = trans.childCount - 1; i >= 0; i--)
        {
            Transform child = trans.GetChild(i);

            if (Application.isPlaying) GameObject.Destroy(child.gameObject);

            else GameObject.DestroyImmediate(child.gameObject);
        }
    }
}