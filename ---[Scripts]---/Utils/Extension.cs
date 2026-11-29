using System;
using UnityEngine;
using UnityEngine.EventSystems;


/*
 * File : Extension.cs
 * Desc : 자주 사용하는 Unity 확장 메서드를 제공하는 정적 유틸리티 클래스입니다.
 */
public static class Extension
{
    /// <summary>
    /// 대상 게임오브젝트에 지정한 타입의 컴포넌트가 있으면 반환하고, 없으면 추가하여 반환합니다.
    /// 내부적으로 <see cref="ComponentUtil.GetOrAddComponent{T}(GameObject)"/> 를 호출합니다.
    /// </summary>
    public static T GetOrAddComponent<T>(this GameObject go) where T : UnityEngine.Component
    {
        return ComponentUtil.GetOrAddComponent<T>(go);
    }

    /// <summary>
    /// 게임오브젝트에 UI 이벤트 바인딩을 수행합니다.
    /// </summary>
    public static void BindEvent(this GameObject go, Action<PointerEventData> action, Define.UIEvent type = Define.UIEvent.Click)
    {
        UI_Base.BindEvent(go, action, type);
    }

    /// <summary>
    /// Unity 오브젝트의 null 체크.
    /// </summary>
    public static bool IsNull(this UnityEngine.Object go)
    {
        return ReferenceEquals(go, null);
    }

    /// <summary>
    /// 일반 .NET 객체의 null 체크.
    /// </summary>
    public static bool IsNull(this System.Object go)
    {
        return ReferenceEquals(go, null);
    }

    /// <summary>
    /// Unity의 'Fake Null' 현상을 고려한 체크.
    /// UnityEngine.Object 는 == 연산자가 오버로드되어 
    /// 에디터/런타임에서 이미 파괴된 객체를 null처럼 보이게 할 수 있습니다.
    /// </summary>
    public static bool IsFakeNull(this UnityEngine.Object go) { return (go.IsNull() == false && go == true) == false; }

    /// <summary>
    /// 오브젝트가 null/파괴 상태가 아니고, 활성(activeSelf) 상태인지 확인합니다.
    /// </summary>
    public static bool IsValid(this GameObject go) { return go.IsFakeNull() == false && go.activeSelf; }

    /// <summary>
    /// 모든 자식 오브젝트를 제거합니다.
    /// usePool이 true면 Poolable 자식은 풀로 반납하고(그 외는 Destroy), false면 항상 Destroy합니다.
    /// 풀 반납 시 부모가 바뀌므로 역순으로 순회합니다.
    /// </summary>
    public static void DestroyAllChildren(this Transform trans, bool usePool = false)
    {
        if (trans.IsNull() == true) return;

        for (int i = trans.childCount - 1; i >= 0; i--)
        {
            GameObject child = trans.GetChild(i).gameObject;

            if (Application.isPlaying == false)
            {
                GameObject.DestroyImmediate(child);
                continue;
            }

            // Poolable이면 풀 반납, 아니면 Destroy
            if (usePool)
            {
                Managers.Resource.Destroy(child);  
            }
            else
            {
                GameObject.Destroy(child);
            }
        }
    }
}