using Scripts.UI.Scene;


namespace Scripts.Contents.Scenes
{
    /*
     * File : TitleScene.cs
     * Desc : 타이틀 씬 진입점(BaseScene).
     *        SceneType을 Title로 지정하고 타이틀 UI를 만든다.
     */
    public class TitleScene : BaseScene
    {
        protected override void Init()
        {
            base.Init();

            SceneType = Define.Scene.Title;

            Managers.UI.ShowSceneUI<UI_TitleScene>();
        }

        public override void Clear() { }
    }
}