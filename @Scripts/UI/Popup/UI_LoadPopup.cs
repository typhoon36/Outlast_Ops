using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/*
 * File :   UI_LoadPopup.cs
 * Desc :   Scene을 Load할 때 호출되는 Popup UI
 *
 & Functions
 &  [Public]
 &  : SetInfo() - 기본 설정
 &
 &  []
 &  : LoadAsynSceneCoroutine()  - 비동기식 로드
 &  : OnDataRequest()           - 구글스프레드시트 데이터 불러오기
 *
 */

public class UI_LoadPopup : UI_Popup
{
    // 메시지 string Array
     string[] loadMessges = new string[] { Define.LoadMessage1, Define.LoadMessage2, Define.LoadMessage3 };

    // 현재 메시지 Index
     int currentMessageIndex = 0;

    [SerializeField]
     Slider loadSlider;

    [SerializeField]
     TextMeshProUGUI tipText;

    // 기본 설정
    public void SetInfo(Define.Scene type, int plusTime = 0)
    {
        // 구글 시트 데이터 가져오기
        OnDataRequest(plusTime);

        // slider 초기화
        loadSlider.value = 0f;
        loadSlider.minValue = 0f;
        loadSlider.maxValue = 1f;

        // 출력할 메시지 선정
        currentMessageIndex = Random.Range(0, 3);
        tipText.text = $"Tip : {loadMessges[currentMessageIndex]}";

        // 플레이어 정지
        //Managers.Game.StopPlayer();

        // 비동기 로드 시작
        StartCoroutine(LoadAsynSceneCoroutine(type, plusTime));
    }

    [Header("Data Load Settings")]
    [SerializeField]  int dataMaxAttempts = 3;
    [SerializeField]  int dataTimeoutSeconds = 12;
    [SerializeField]  float dataBackoffSeconds = 1.0f;
    [SerializeField]  float overallTimeoutBuffer = 15f; // added to plusTime

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            currentMessageIndex++;
            if (currentMessageIndex >= loadMessges.Length)
                currentMessageIndex = 0;

            tipText.text = $"Tip : {loadMessges[currentMessageIndex]}";
        }

        // 개발용 재로드(디버그 빌드에서만 동작)
        if (Debug.isDebugBuild && Input.GetKeyDown(KeyCode.R))
        {
            Managers.Data.ConfigureLoad(dataMaxAttempts, dataTimeoutSeconds, dataBackoffSeconds);
            StartCoroutine(Managers.Data.LoadAll(OnDataLoadComplete, overallTimeoutBuffer, OnDataProgress));
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("데이터 재요청 시작...", Color.yellow);
        }
    }

    // 비동기 로드
     float loadTime = 0;
     float _dataProgress = 0f;
     IEnumerator LoadAsynSceneCoroutine(Define.Scene type, int plusTime = 0)
    {
        yield return null;

        // Scene Load
        AsyncOperation operation = Managers.Scene.LoadAsynScene(type);

        // Load 시간 확인
        while (operation.isDone == false)
        {
            loadTime += Time.deltaTime;

            // combine time progress and data progress for UI feedback
            float timeProgress = plusTime > 0 ? Mathf.Clamp01(loadTime / (float)plusTime) : 0f;
            float combined = Mathf.Clamp01(_dataProgress * 0.7f + timeProgress * 0.3f);
            loadSlider.value = combined;

            // 시간이 다 되고, 데이터도 실제로 준비됐을 때만 탈출.
            if (timeProgress >= 1f && _dataLoaded)
            {
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    // 데이터 로딩이 실제로 끝났는지 여부. 씬 전환은 이게 true가 되기 전엔
    // 진행하지 않는다 (예전엔 시간(plusTime)만 보고 진행해서, 시트 로딩이
    // 안 끝난 채로 씬이 활성화될 수 있었다).
     bool _dataLoaded = false;

    // 구글 스프레드시트 데이터 가져오기
     void OnDataRequest(int plusTime)
    {
        // 이미 데이터를 받았다면 종료
        if (Managers.Data.isData == true)
        {
            _dataLoaded = true;
            return;
        }
        // configure DataManager load behavior (retries, timeout)
        // overall timeout = plusTime + buffer
        float overallTimeout = plusTime + overallTimeoutBuffer;
        // set configured retry policy (from inspector)
        Managers.Data.ConfigureLoad(dataMaxAttempts, dataTimeoutSeconds, dataBackoffSeconds);

        StartCoroutine(Managers.Data.LoadAll(OnDataLoadComplete, overallTimeout, OnDataProgress));
    }

     void OnDataLoadComplete(List<string> failedSheets)
    {
        if (failedSheets.Count > 0)
            Debug.LogWarning($"[UI_LoadPopup] 다음 시트를 불러오지 못했습니다: {string.Join(", ", failedSheets)}");

        // 새 게임일 때만 StartData를 적용한다 (세이브를 불러온 경우는
        // GameManager.LoadGame() 쪽에서 이미 값을 채웠으니 덮어쓰면 안 됨).
        Managers.Game.ApplyStartData();

        _dataLoaded = true;
    }

     void OnDataProgress(float progress)
    {
        _dataProgress = Mathf.Clamp01(progress);
    }
}