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

        // 이 씬에서 틀 BGM (Resources/Sounds/ 기준 경로). 씬마다 다른 곡을 쓰려면 하위 씬에서 override.
        protected virtual string BgmPath => "BGM/BGM1";

        void Awake()
        {
            Init();          // 하위 씬이 SceneType을 정하므로 Init() 이후에 BGM을 판단한다.
            ApplySceneBgm();
        }

        // 인레이드(Game 씬)만 BGM을 끄고, 그 외 모든 씬(타이틀/커스텀/스태시/상인/상점/맵선택)은 BGM을 튼다.
        void ApplySceneBgm()
        {
            // 이전 씬(레이드)에서 플레이어가 사망해 켜 둔 사망 연출(월드 소리 정지)을 새 씬에서 해제한다.
            Managers.Sound.ResetDeathAudio();

            if (SceneType == Define.Scene.Game)
                Managers.Sound.StopBgm();
            else
                Managers.Sound.PlayBgm(BgmPath);
        }

        protected virtual void Init()
        {
            Object obj = GameObject.FindAnyObjectByType(typeof(EventSystem));

            if (obj.IsNull() == true)
            {
                Managers.Resource.Instantiate("UI/EventSystem").name = "@EventSystem";
            }
        }

        public abstract void Clear();
    }
}