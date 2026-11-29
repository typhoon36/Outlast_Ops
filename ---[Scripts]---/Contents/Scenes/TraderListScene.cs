using Scripts.UI.Scene;

namespace Scripts.Contents.Scenes
{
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