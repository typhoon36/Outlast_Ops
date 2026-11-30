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

            //TODO : 배경음 설정(인레이드나 설정에서 오프하지않는이상 들려야함)

        }

        public override void Clear() { }
    }
}