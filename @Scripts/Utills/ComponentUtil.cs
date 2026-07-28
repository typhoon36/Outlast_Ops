using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class ComponentUtil
{
    //컴포넌트 찾고 없으면 추가
    public static T GetOrAddComponent<T>(GameObject go) where T : UnityEngine.Component
    {
        T component = go.GetComponent<T>();

        if (component.IsNull() == true)
            component = go.AddComponent<T>();

        return component;
    }

    //GameObject는 컴포넌트가 아니므로 Transform을 통해 접근.
    public static GameObject FindChild(GameObject go, string name = null, bool recursive = false)
    {
        Transform transform = FindChild<Transform>(go, name, recursive);
        if (transform.IsNull() == true)
            return null;

        return transform.gameObject;
    }

    //자식 객체 찾기
    public static T FindChild<T>(GameObject go, string name = null, bool recursive = false) where T : UnityEngine.Object
    {
        if (go.IsNull() == true) return null;


        if (recursive == false)
        {
            //자식객체 수 만큼 반복
            for (int i = 0; i < go.transform.childCount; i++)
            {
                //지정 자식 객체를 transform에 반환
                Transform transform = go.transform.GetChild(i);

                if (string.IsNullOrEmpty(name) || transform.name == name)
                {
                    //transform에서 T타입의 컴포넌트를 가져옴
                    T component = transform.GetComponent<T>();
                    if (component.IsNull() == false)
                        return component;
                }
            }
        }
        else
        {
            //재귀적으로 자식 객체를 찾음(true : 자식의 자식까지 찾음)
            foreach (T component in go.GetComponentsInChildren<T>())
            {
                if (string.IsNullOrEmpty(name) || component.name == name)
                    return component;
            }
        }

        return null;
    }
}
