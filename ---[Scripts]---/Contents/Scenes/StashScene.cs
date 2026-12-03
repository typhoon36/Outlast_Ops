using System.Collections;
using Scripts.UI.Scene;


namespace Scripts.Contents.Scenes
{
    /*
    * File : StashScene.cs
    * Desc : 스태시(보관함) 씬 진입점(BaseScene).
    *        SceneType을 Stash로 지정하고 스태시 UI를 만든다.
    *        에디터에서 이 씬을 직접 Play하면 데이터가 없을 수 있으므로, 캐시/시트에서 먼저 로드한 뒤 UI를 만든다.
    */
    public class StashScene : BaseScene
    {
        protected override void Init()
        {
            base.Init();

            SceneType = Define.Scene.Stash;

#if UNITY_EDITOR
            // 에디터에서 Stash 씬을 직접 Play하면 UI_LoadPopup의 데이터 로드를 거치지 않는다.
            if (Managers.Data.IsLoaded == false)
            {
                // 1순위: 로컬 캐시가 있으면 네트워크 없이 즉시 로드
                if (Managers.Data.TryLoadAllFromCache())
                {
                    Managers.Game.ApplyStartData();
                }
                else
                {
                    // 2순위: 캐시가 없으면 시트에서 받은 뒤 UI를 만든다.
                    StartCoroutine(LoadDataThenShowUI());
                    return;
                }
            }
#endif

            Managers.UI.ShowSceneUI<UI_StashScene>();
        }

#if UNITY_EDITOR
        IEnumerator LoadDataThenShowUI()
        {
            Managers.Data.ConfigureLoad(3, 12, 1f);

            yield return Managers.Data.LoadAll(failedSheets => { }, 30f);

            // UI_LoadPopup.OnDataLoadComplete와 동일하게 시작 데이터를 적용한다.
            Managers.Game.ApplyStartData();

            Managers.UI.ShowSceneUI<UI_StashScene>();
        }
#endif

        public override void Clear() { }
    }
}