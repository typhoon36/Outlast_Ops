using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/*
 * File: UI_Base.cs
 * Desc : UI 자동화
 *       - Bind()를 사용하여 Enum으로 필요한 하위 객체를 찾아 딕셔너리로 저장하여 관리한다.
 *       - BindEvent()를 사용하여 EventHandler를 간단하게 등록하여 사용할 수 있다.
 */
public abstract class UI_Base : MonoBehaviour
{
    protected Dictionary<Type, UnityEngine.Object[]> _objects = new Dictionary<Type, UnityEngine.Object[]>();

    protected Dictionary<Type, UnityEngine.Object[]> _byEnum = new Dictionary<Type, UnityEngine.Object[]>();

    protected bool _init = false;

    void Start()
    {
        Init();
    }
    public virtual bool Init()
    {
        if (_init) return false;

        // 프리팹의 한국어 텍스트를 번역 대상으로 자동 등록한다.
        UI_AutoLocalizer.Register(this);

        return _init = true;
    }

    protected void Bind<T>(Type type) where T : UnityEngine.Object
    {
        string[] names = Enum.GetNames(type);

        if (_byEnum.ContainsKey(type)) return; // 같은 enum 중복 바인딩 방지


        UnityEngine.Object[] objects = new UnityEngine.Object[names.Length];
        _byEnum.Add(type, objects);
        if (_objects.ContainsKey(typeof(T)) == false) _objects.Add(typeof(T), objects); // 같은 타입의 첫 enum은 Get<T>(idx)로도 접근

        for (int i = 0; i < names.Length; i++)
        {
            if (typeof(T) == typeof(GameObject))
                objects[i] = ComponentUtil.FindChild(gameObject, names[i], true);
            else
                objects[i] = ComponentUtil.FindChild<T>(gameObject, names[i], true);

            if (objects[i].IsNull() == true)
                Debug.LogError($"[{GetType().Name}] Bind 실패: '{names[i]}' ({typeof(T).Name}) - {DescribeBindFailure(names[i], typeof(T))}", this);
        }
    }

    /// <summary>
    /// Bind에 실패한 이유를 구분해서 알려준다. 
    /// (실패 경로에서만 호출되므로 비용은 무시해도 된다)
    /// FindChild는 비활성 오브젝트를 찾지 못하므로, 이름이 맞는데도 실패하는 경우를 따로 안내한다.
    /// </summary>
    string DescribeBindFailure(string childName, Type componentType)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name != childName) continue;

            if (child.gameObject.activeInHierarchy == false)
                return "같은 이름의 오브젝트가 있지만 비활성 상태(또는 부모가 비활성)라 찾지 못했습니다. 프리팹에서 활성화하세요.";

            return $"같은 이름의 오브젝트는 있지만 {componentType.Name} 컴포넌트가 없습니다. 컴포넌트 종류를 확인하세요.";
        }

        return "프리팹에 같은 이름의 오브젝트가 없습니다. 이름(공백 포함)을 확인하세요.";
    }

    protected void BindObject(Type type) { Bind<GameObject>(type); }
    protected void BindImage(Type type) { Bind<Image>(type); }
    protected void BindText(Type type) { Bind<TextMeshProUGUI>(type); }
    protected void BindButton(Type type) { Bind<Button>(type); }


    protected T Get<T>(int idx) where T : UnityEngine.Object
    {
        UnityEngine.Object[] objects = null;

        if (_objects.TryGetValue(typeof(T), out objects) == false) return null;

        return objects[idx] as T;
    }


    protected GameObject GetObject(int idx) { return Get<GameObject>(idx); }
    // GameObject로 enum을 여러 개 바인딩했을 때 enum별로 꺼낸다.
    protected GameObject GetObject(Type enumType, int idx)
    {
        return _byEnum.TryGetValue(enumType, out UnityEngine.Object[] arr) && idx >= 0 && idx < arr.Length ? arr[idx] as GameObject : null;
    }
    protected TextMeshProUGUI GetText(int idx) { return Get<TextMeshProUGUI>(idx); }
    // TMP를 enum별로 여러 개 바인딩했을 때 enum 타입으로 꺼낸다. (GetObject(Type,int)와 같은 방식)
    protected TextMeshProUGUI GetText(Type enumType, int idx)
    {
        return _byEnum.TryGetValue(enumType, out UnityEngine.Object[] arr)
            && idx >= 0 && idx < arr.Length
            ? arr[idx] as TextMeshProUGUI
            : null;
    }
    protected Button GetButton(int idx) { return Get<Button>(idx); }
    protected Image GetImage(int idx) { return Get<Image>(idx); }


    public static void BindEvent(GameObject go, Action<PointerEventData> action, Define.UIEvent type = Define.UIEvent.Click)
    {
        UI_EventHandler evt = ComponentUtil.GetOrAddComponent<UI_EventHandler>(go);


        switch (type)
        {
            case Define.UIEvent.Enter:
                evt.OnEnterHandler -= action;
                evt.OnEnterHandler += action;
                break;
            case Define.UIEvent.Exit:
                evt.OnExitHandler -= action;
                evt.OnExitHandler += action;
                break;
            case Define.UIEvent.Click:
                evt.OnClickHandler -= action;
                evt.OnClickHandler += action;
                break;
            case Define.UIEvent.Drag:
                evt.OnDragHandler -= action;
                evt.OnDragHandler += action;
                break;
            case Define.UIEvent.BeginDrag:
                evt.OnBeginDragHandler -= action;
                evt.OnBeginDragHandler += action;
                break;
            case Define.UIEvent.EndDrag:
                evt.OnEndDragHandler -= action;
                evt.OnEndDragHandler += action;
                break;
            case Define.UIEvent.Drop:
                evt.OnDropHandler -= action;
                evt.OnDropHandler += action;
                break;
        }
    }
}