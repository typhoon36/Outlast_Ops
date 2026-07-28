using UnityEngine;



public class GameScene : BaseScene
{
    [SerializeField] Transform playerSpawn;

    protected override void Init()
    {
        base.Init();
        SceneType = Define.Scene.Game;  

        Managers.Game.defualtSpawn = playerSpawn.position;

        // 플레이어 캐릭터 생성
        if (Managers.Game.GetPlayer().IsFakeNull() == true)
        {
            GameObject _player = Managers.Game.Spawn(Define.WorldObject.Player, "Player");
            _player.transform.position = playerSpawn.position;
            DontDestroyOnLoad(_player);
        }

        // UI 생성
        if (Managers.Game._playScene.IsFakeNull() == true)
        {
            Managers.Game.Init();
            Managers.Game._playScene = Managers.UI.ShowSceneUI<UI_PlayScene>();
            DontDestroyOnLoad(Managers.Game._playScene.gameObject);
        }


        // 플레이어 세이브 위치 이동
        if (Managers.Game.CurrentPos != Vector3.zero)
            Managers.Game.GetPlayer().transform.position = Managers.Game.CurrentPos;



    }

    public override void Clear() { }
}
