using Scripts.UI.Scene;

namespace Scripts.Contents.Scenes
{
    /*
     * File : TraderListScene.cs
     * Desc : 상인 목록 씬 진입점(BaseScene). SceneType을 TraderList로 지정하고 UI_TraderListScene을 띄운다.
     */
    public class TraderListScene : BaseScene
    {
        protected override void Init()
        {
            base.Init();

            SceneType = Define.Scene.TraderList;

            Managers.UI.ShowSceneUI<UI_TraderListScene>();
        }

        public override void Clear() { }
    }
}