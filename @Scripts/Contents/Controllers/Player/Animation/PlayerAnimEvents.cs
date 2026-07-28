using Scripts.Controller.Player;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Animation
{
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
