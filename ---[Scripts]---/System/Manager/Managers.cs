using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * Singleton Pattern 
 */
public class Managers : MonoBehaviour
{
    static Managers s_instance;
    static Managers Instance { get { Init(); return s_instance; } }



    GameManager _game = new GameManager();

    public static GameManager Game { get { return Instance._game; } }


    DataManager _data = new DataManager();
    PoolManager _pool = new PoolManager();
    ResourceManager _resource = new ResourceManager();
    SceneManagerEx _scene = new SceneManagerEx();
    UIManager _ui = new UIManager();
    SoundManager _sound = new SoundManager();
    CursorManager _cursor = new CursorManager();

    public static DataManager Data { get { return Instance._data; } }
    public static PoolManager Pool { get { return Instance._pool; } }
    public static ResourceManager Resource { get { return Instance._resource; } }
    public static SceneManagerEx Scene { get { return Instance._scene; } }
    public static CursorManager Cursor { get { return Instance._cursor; } }
    public static UIManager UI { get { return Instance._ui; } }

    public static SoundManager Sound { get { return Instance._sound; } }


    void Start()
    {
        Init();
    }

    void Update()
    {
        Game.OnUpdate();
        Cursor.OnUpdate();
    }


    static void Init()
    {
        if (s_instance.IsNull() == true)
        {
            GameObject go = GameObject.Find("@Manager");

            if (go.IsNull() == true)
            {
                go = new GameObject { name = "@Manager" };
                go.AddComponent<Managers>();
                Debug.Log("@Manager 생성.");
            }

            DontDestroyOnLoad(go);
            s_instance = go.GetComponent<Managers>();

            s_instance._data.Init();
            s_instance._game.Init();
            s_instance._game.InitSaveManager();
            s_instance._pool.Init();
            s_instance._sound.Init();
        }
    }

    public static void Clear()
    {
        UI.Clear();
        Scene.Clear();
        Game.Clear();
    }
}