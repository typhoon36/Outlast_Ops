using UnityEngine;

/*
 * File: ComponentUtil.cs
 * Desc : 유니티에서 자주 사용하는 컴포넌트/게임오브젝트 헬퍼 유틸리티 클래스.
 * - 컴포넌트 확보(있으면 가져오고 없으면 추가)
 * - 자식 객체/컴포넌트 탐색(비재귀/재귀 지원)
*/
public class ComponentUtil
{
    /// <summary>
    /// 게임오브젝트에 지정한 타입의 컴포넌트가 있으면 반환하고, 없으면 새로 추가하여 반환합니다.
    /// </summary>
    public static T GetOrAddComponent<T>(GameObject go) where T : UnityEngine.Component
    {
        T component = go.GetComponent<T>();

        // 에디터의 GetComponent는 컴포넌트가 없을 때 'fake null'을 반환하므로
        // ReferenceEquals(IsNull)가 아닌 == null을 사용
        if (component == null)
            component = go.AddComponent<T>();

        return component;
    }

    /// <summary>
    /// 자식 게임오브젝트를 검색하여 반환합니다.
    /// 내부적으로 <see cref="FindChild{T}(GameObject,string,bool)"/>를 사용하며
    /// 반환값은 <see cref="Transform.gameObject"/> 입니다.
    /// </summary>
    public static GameObject FindChild(GameObject go, string name = null, bool recursive = false)
    {
        Transform transform = FindChild<Transform>(go, name, recursive);
        if (transform.IsNull() == true)
            return null;

        return transform.gameObject;
    }

    /// <summary>
    /// 부모 게임오브젝트의 자식들 중에서 타입 <typeparamref name="T"/>에 해당하는 컴포넌트를 찾습니다.
    /// - <paramref name="recursive"/>가 false이면 직접 자식만 검사합니다.
    /// - true이면 <see cref="GameObject.GetComponentsInChildren{T}()"/>를 사용해 하위 트리 전체를 검사합니다.
    /// </summary>
    public static T FindChild<T>(GameObject go, string name = null, bool recursive = false) where T : UnityEngine.Object
    {
        if (go.IsNull() == true) return null;

        if (recursive == false)
        {
            // 직계 자식만 순회하여 조건에 맞는 컴포넌트를 반환
            for (int i = 0; i < go.transform.childCount; i++)
            {

                Transform transform = go.transform.GetChild(i);

                if (string.IsNullOrEmpty(name) || transform.name == name)
                {
                    T component = transform.GetComponent<T>();
                    if (component.IsNull() == false) return component;
                }
            }
        }
        else
        {
            // 재귀적으로 하위 트리 전체에서 컴포넌트를 검색
            foreach (T component in go.GetComponentsInChildren<T>())
            {
                if (string.IsNullOrEmpty(name) || component.name == name) return component;
            }
        }

        return null;
    }
}