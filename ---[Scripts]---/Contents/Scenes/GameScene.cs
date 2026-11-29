using System.Collections.Generic;
using UnityEngine;
using Scripts.UI.Scene;

namespace Scripts.Contents.Scenes
{
    /*
     * 인게임 씬
     */
    public class GameScene : BaseScene
    {
        // 기존 단일 스폰을 남겨두어 에디터 호환성을 유지합니다.
        [SerializeField] Transform playerSpawn;

        // 타르코프식 다중 스폰 포인트 지원
        [Header("다중 스폰 포인트 (비어있으면 기존 playerSpawn 사용)")]
        [SerializeField] Transform[] playerSpawns;
        [SerializeField] bool randomizeSpawn = true; // false면 배열의 첫 번째를 사용

        protected override void Init()
        {
            base.Init();
            SceneType = Define.Scene.Game;

            // 실제 사용할 스폰 위치 선택
            Vector3 chosenSpawn = GetChosenSpawnPosition();
            Managers.Game.defaultSpawn = chosenSpawn;

            // 맵 선택 화면(UI_MapSelectScene)에서 고른 시각을 씬의 밤낮 사이클에 반영.
            DayNightCycle dayNightCycle = FindAnyObjectByType<DayNightCycle>();
            dayNightCycle?.SetHour(Managers.Game.RaidHour);

            // 플레이어 캐릭터 생성
            if (Managers.Game.GetPlayer().IsFakeNull() == true)
            {
                GameObject _player = Managers.Game.Spawn(Define.WorldObject.Player, "Player");
                _player.transform.position = chosenSpawn;
                DontDestroyOnLoad(_player);
            }

            // 플레이어는 레이드 간 재사용되므로, 매 레이드 시작 시 PMC/스캐브 외형을 적용한다.
            GameObject player = Managers.Game.GetPlayer();
            if (player.IsFakeNull() == false)
            {
                player.GetComponent<PlayerFactionVisual>()?.Apply(MissionManager.Mode == RaidMode.Scav);
            }

            // UI 생성
            if (Managers.Game._playScene.IsFakeNull() == true)
            {
                Managers.Game.Init();
                Managers.Game._playScene = Managers.UI.ShowSceneUI<UI_PlayScene>();
                DontDestroyOnLoad(Managers.Game._playScene.gameObject);
            }

            // 플레이어 세이브 위치 이동 (저장된 위치가 있으면 우선)
            if (Managers.Game.CurrentPos != Vector3.zero)
                Managers.Game.GetPlayer().transform.position = Managers.Game.CurrentPos;


            // 배치 로딩/씬 초기화가 모두 끝난 지금부터가 실제 레이드 시간이다.
            Managers.Game.Raid.RestartClock();
        }

        Vector3 GetChosenSpawnPosition()
        {
            // 다중 스폰이 설정되어 있으면 선택 로직 적용
            if (playerSpawns != null && playerSpawns.Length > 0)
            {
                int idx = 0;
                if (randomizeSpawn)
                    idx = Random.Range(0, playerSpawns.Length);
                else
                    idx = 0;

                Transform t = playerSpawns[idx];
                if (t != null)
                    return t.position;
            }

            // 폴백: 기존 단일 스폰 사용
            if (playerSpawn != null)
                return playerSpawn.position;

            // 폴백2: 0,0,0 (없으면 안전하게)
            return Vector3.zero;
        }

        public override void Clear() { }
    }
}