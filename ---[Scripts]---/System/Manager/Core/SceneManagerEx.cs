using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Scripts.Contents.Scenes;

/*
 * 씬 로드 매니저
 */

public class SceneManagerEx
{
    public BaseScene CurrentScene { get { return GameObject.FindAnyObjectByType<BaseScene>(); } }

    public void LoadScene(Define.Scene type)
    {
        Managers.Clear();
        SceneManager.LoadScene(GetSceneName(type));
    }

    public AsyncOperation LoadAsynScene(Define.Scene type)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(Managers.Scene.GetSceneName(type));
        operation.allowSceneActivation = false;

        return operation;
    }

    /// <summary>
    /// Build Settings에 등록된 맵 씬을 비동기로 불러옵니다.
    /// </summary>
    /// <param name="sceneName">불러올 Unity 씬 이름입니다.</param>
    public AsyncOperation LoadAsynScene(string sceneName)
    {
        if (!IsSceneInBuildSettings(sceneName))
        {
            throw new InvalidOperationException(
                $"맵 씬 '{sceneName}'이(가) Build Settings에 등록되어 있지 않습니다.");
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        if (operation == null)
        {
            throw new InvalidOperationException(
                $"맵 씬 '{sceneName}'을(를) 비동기로 불러오지 못했습니다.");
        }

        operation.allowSceneActivation = false;
        return operation;
    }

    /// <summary>
    /// 씬 이름이 Build Settings에 등록되어 있는지 확인합니다.
    /// </summary>
    public bool IsSceneInBuildSettings(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string buildSceneName = Path.GetFileNameWithoutExtension(scenePath);
            if (string.Equals(buildSceneName, sceneName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    string GetSceneName(Define.Scene type)
    {
        string name = System.Enum.GetName(typeof(Define.Scene), type);
        return name;
    }

    public void Clear()
    {
        CurrentScene.Clear();
    }
}
