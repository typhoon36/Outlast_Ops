using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


namespace Scripts.UI.Popup
{
    /*
     *  Scene을 Load할 때 호출되는 Popup UI
     *  - 현재는 커스텀후 로딩될때만 사용.
     */

    public class UI_LoadPopup : UI_Popup
    {
        // 메시지 string Array
        string[] loadMessges
            = new string[] { Define.LoadMessage1, Define.LoadMessage2, Define.LoadMessage3, Define.LoadMessage4, };

        // 현재 메시지 Index
        int currentMessageIndex = 0;

        [SerializeField] Slider loadSlider;

        [SerializeField] TextMeshProUGUI tipText;

        [Header("Progress Bar")]
        [Tooltip("막대가 목표값을 따라가는 시간(초). 클수록 부드럽지만 느리게 따라간다")]
        [SerializeField] float progressSmoothTime = 0.25f;


        [Header("Data Load Settings")]
        [SerializeField] int dataMaxAttempts = 3;
        [SerializeField] int dataTimeoutSeconds = 12;
        [SerializeField] float dataBackoffSeconds = 1.0f;
        [SerializeField] float overallTimeoutBuffer = 15f;

        /// <summary>
        /// 기본 설정
        /// </summary>
        public void SetInfo(Define.Scene type, int plusTime = 0)
        {
            loadTime = 0f;
            _dataProgress = 0f;
            _waitingForContinue = false;
            _displayProgress = 0f;
            _progressVelocity = 0f;
            _activated = false;

            // 구글 시트 데이터 가져오기
            OnDataRequest(plusTime);

            // slider 초기화
            loadSlider.value = 0f;
            loadSlider.minValue = 0f;
            loadSlider.maxValue = 1f;

            // 출력할 메시지 선정
            currentMessageIndex = Random.Range(0, 3);
            tipText.text = $"Tip : {Loc.Get(loadMessges[currentMessageIndex])}";

            // 비동기 로드 시작
            StartCoroutine(LoadAsynSceneCoroutine(type, plusTime));
        }

        bool _waitingForContinue;

        // 화면에 표시 중인 진행률 (목표값을 부드럽게 따라간다)
        float _displayProgress;
        float _progressVelocity;

        // 씬 활성화를 이미 시작했는지 ("아무 키나 누르세요"가 두 번 뜨는 것을 막는다)
        bool _activated;

        void Update()
        {
            if (!_waitingForContinue && Input.GetMouseButtonDown(0))
            {
                currentMessageIndex++;
                if (currentMessageIndex >= loadMessges.Length)
                {
                    currentMessageIndex = 0;
                }

                tipText.text = $"Tip : {Loc.Get(loadMessges[currentMessageIndex])}";
            }

            // 개발용
            if (Debug.isDebugBuild && Input.GetKeyDown(KeyCode.R))
            {
                Managers.Data.ConfigureLoad(dataMaxAttempts, dataTimeoutSeconds, dataBackoffSeconds);

                StartCoroutine(Managers.Data.LoadAll(OnDataLoadComplete, overallTimeoutBuffer, OnDataProgress));

                Managers.UI.MakeSubItem<UI_Guide>().SetInfo("데이터 재요청.", Color.yellow);
            }
        }

        /// <summary>
        /// 비동기 로드
        /// </summary>
        float loadTime = 0f;
        float _dataProgress = 0f;
        IEnumerator LoadAsynSceneCoroutine(Define.Scene type, int plusTime = 0)
        {
            yield return null;

            // Scene Load
            AsyncOperation operation = Managers.Scene.LoadAsynScene(type);

            // Load 시간 확인
            while (operation.isDone == false)
            {
                // 씬 활성화를 시작한 뒤에는 씬 전환이 끝나기만 기다린다.
                if (_activated == true)
                {
                    yield return null;
                    continue;
                }

                loadTime += Time.deltaTime;

                bool hasMinTime = plusTime > 0;
                float timeProgress = hasMinTime ? Mathf.Clamp01(loadTime / (float)plusTime) : 1f;

                // 씬은 allowSceneActivation=false면 0.9에서 멈추므로 0.9로 나눈다.
                float sceneProgress = Mathf.Clamp01(operation.progress / 0.9f);

                // 실제 진행률: 데이터(시트 1개가 끝날 때마다 계단식으로 오름) 70% + 씬 로드 30%
                float realProgress = _dataProgress * 0.7f + sceneProgress * 0.3f;

                // 시간 기반 바닥값은 연속으로 늘어나므로 계단 사이에서도 막대가 멈추지 않는다. (최대 0.9)
                float timeFloor = hasMinTime ? timeProgress * 0.9f : 0f;

                // 실제 진행률이 더 크면 그쪽을 따르되, 최소 표시 시간(plusTime)보다 먼저 가득 차지는 않는다.
                float target = Mathf.Max(realProgress, timeFloor);
                target = Mathf.Min(target, timeProgress);

                // 목표값을 바로 대입하지 않고 부드럽게 따라가게 한다.
                _displayProgress = Mathf.SmoothDamp(_displayProgress, target, ref _progressVelocity, progressSmoothTime);
                loadSlider.value = _displayProgress;

                // 시간, 데이터, 씬이 모두 준비되면 안내를 띄우고 사용자 입력을 기다린다.
                if (timeProgress >= 1f && _dataLoaded && operation.progress >= 0.9f)
                {
                    _displayProgress = 1f;
                    loadSlider.value = 1f;
                    _waitingForContinue = true;
                    tipText.text = Loc.Get("계속하려면 아무 키나 누르세요.");

                    while (!Input.anyKeyDown)
                    {
                        yield return null;
                    }

                    if (Managers.Game.IsSaveLoad() == false)
                    {
                        Managers.Game.SaveGame();
                    }

                    _activated = true;
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }
        }

        // 데이터 로딩이 실제로 끝났는지 여부. 씬 전환은 true가 되기 전엔 진행하지 않는다 
        bool _dataLoaded = false;

        /// <summary>
        /// 구글 스프레드시트 데이터 가져오기
        /// </summary>
        void OnDataRequest(int plusTime)
        {
            // 이미 데이터를 받았다면 종료
            if (Managers.Data.IsLoaded && Managers.Data.HasLoadFailures == false)
            {
                // 이미 받은 데이터는 진행률도 100%로 둔다. (0으로 두면 막대가 30%에서 멈췄다가 100%로 튄다)
                _dataProgress = 1f;
                _dataLoaded = true;
                return;
            }

            if (Managers.Data.IsLoading) return;


            // DataManager 로드 동작(재시도, 시간 제한)을 설정합니다.
            // 전체 시간 제한 = plusTime + 여유 시간
            float overallTimeout = plusTime + overallTimeoutBuffer;
            Managers.Data.ConfigureLoad(dataMaxAttempts, dataTimeoutSeconds, dataBackoffSeconds);

            StartCoroutine(Managers.Data.LoadAll(OnDataLoadComplete, overallTimeout, OnDataProgress));
        }

        /// <summary>
        /// 마스터 데이터 로드 결과를 처리합니다.
        /// </summary>
        void OnDataLoadComplete(List<string> failedSheets)
        {
            if (failedSheets != null && failedSheets.Count > 0)
            {
                Debug.LogWarning($"[UI_LoadPopup] 다음 시트를 불러오지 못했습니다: " +
                    $"{string.Join(", ", failedSheets)}");

                _dataLoaded = false;
                return;
            }

            Managers.Game.ApplyStartData();

            _dataLoaded = true;
        }

        /// <summary>
        /// 데이터 로딩 진행 상황을 업데이트합니다.
        /// </summary>
        /// <param name="progress"></param>
        void OnDataProgress(float progress) { _dataProgress = Mathf.Clamp01(progress); }
    }
}