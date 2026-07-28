using UnityEngine;
using UnityEngine.EventSystems;



public abstract class BaseScene : MonoBehaviour
{
    public Define.Scene SceneType { get; protected set; } = Define.Scene.Unknown;

    void Awake()
    {
        Init();
    }

    protected virtual void Init()
    {
        Object obj = GameObject.FindAnyObjectByType(typeof(EventSystem));

        if (obj.IsNull() == true)
            Managers.Resource.Instantiate("UI/EventSystem").name = "@EventSystem";
        
    }

    public abstract void Clear();
}
