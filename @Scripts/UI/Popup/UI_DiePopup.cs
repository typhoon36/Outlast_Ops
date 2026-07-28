using UnityEngine;



public class UI_DiePopup : UI_Popup
{
    enum Buttons
    {
        ResurrectionButton,
        ReSpawnButton,
    }

    enum Images { Background }

    public override bool Init()
    {
        if (base.Init() == false) return false;


        BindButton(typeof(Buttons));
        BindImage(typeof(Images));

       
        GetButton((int)Buttons.ReSpawnButton).onClick.AddListener(()=>
        {
         

            if (Managers.Scene.CurrentScene.SceneType != Define.Scene.Game)
                Managers.Scene.LoadScene(Define.Scene.Game);
                
            Managers.Game.GetPlayer().transform.position = Managers.Game.defualtSpawn;
            
            Managers.UI.ClosePopupUI(this);
        });

        return true;
    }
}
