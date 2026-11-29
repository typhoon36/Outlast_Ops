using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_MapSelectScene.Deploy.cs
     * Desc : UI_MapSelectScene의 레이드 시작 확정, 배치(로딩) 화면
     */
    public partial class UI_MapSelectScene
    {
        const float DeployProgressMax = 0.9f;   // AsyncOperation은 allowSceneActivation=false일 때 0.9에서 멈춘다.
        const float DeployFinishDelaySec = 0.2f;

        Coroutine _deployRoutine;

        // ── 레이드 시작 확정 ─────────────────────────────────────────
        void OnClickStartRaid()
        {
            // PMC 장비 백업/랜덤 스캐브 장비 지급은 여기서 확정된다.
            if (_goingAsScav)
            {
                if (!MissionManager.StartScavRaid())
                {
                    ShowGuide("스캐브런을 시작할 수 없습니다.", Color.red);
                    _goingAsScav = false;
                    RefreshFactionSelection();
                    return;
                }
            }
            else
            {
                // PMC 레이드 시작: 레이드 상태(InRaid)를 열고 시간/통계를 초기화한다.
                // 스캐브는 위의 StartScavRaid()가 이미 Begin을 호출했다.
                MissionManager.StartRaid();
            }

            //실질적으로 배치 시작
            ShowDeployPanel();
        }

        // ── 배치(DEPLOYING) - 자동 로딩, 클릭 대기 없음 ───────────────────
        void ShowDeployPanel()
        {
            ShowPanel(Gameobjects.DeployPanel);

            SetText(Texts.DeployMapNameText, Loc.Get(_selectedMap.mapName));

            if (_deployRoutine != null) StopCoroutine(_deployRoutine);
            _deployRoutine = StartCoroutine(CoDeploy());
        }

        IEnumerator CoDeploy()
        {
            AsyncOperation op = Managers.Scene.LoadAsynScene(_selectedMap.sceneName);

            GameObject barObject = GetObject((int)Gameobjects.DeployProgressBar);
            Image fillBar = barObject?.GetComponent<Image>();
            Slider slider = barObject?.GetComponent<Slider>();

            while (op.progress < DeployProgressMax)
            {
                SetDeployProgress(fillBar, slider, op.progress / DeployProgressMax);
                yield return null;
            }

            SetDeployProgress(fillBar, slider, 1f);

            yield return new WaitForSeconds(DeployFinishDelaySec);

            Managers.Clear();
            op.allowSceneActivation = true;
        }

        void SetDeployProgress(Image fillBar, Slider slider, float progress01)
        {
            if (fillBar != null) fillBar.fillAmount = progress01;
            if (slider != null) slider.value = progress01;
            SetText(Texts.DeployPercentText, $"{Mathf.RoundToInt(progress01 * 100f)}%");
        }
    }
}