using Scripts.Controller.Player;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Animation
{
    /*
     * File : PlayerAnimEvents.cs
     * Desc : 플레이어 애니메이션 이벤트 수신기.
     *        애니메이션 클립이 호출하는 OnActionStarted/OnActionEnded를 부모 PlayerController로 전달한다.
     */
    public class PlayerAnimEvents : MonoBehaviour
    {
        PlayerController _Player;

        void Start()
        {
            _Player = GetComponentInParent<PlayerController>();
        }

        public void OnActionStarted()
        {
            _Player.OnActionStarted();
        }

        public void OnActionEnded()
        {
            _Player.OnActionEnded();
        }

    }
}
