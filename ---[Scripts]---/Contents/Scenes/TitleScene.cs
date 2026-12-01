using Scripts.UI.Scene;


namespace Scripts.Contents.Scenes
{
    /*
     * 타이틀에서 호출될 클래스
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