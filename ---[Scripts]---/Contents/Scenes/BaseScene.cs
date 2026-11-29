using UnityEngine;
using UnityEngine.EventSystems;


namespace Scripts.Contents.Scenes
{
    /*
     *  씬의 기본 클래스
     */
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
}