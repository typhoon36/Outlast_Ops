using UnityEngine;



namespace Scripts.Utils
{
    /*
     * File : FpsUtil.cs
     * Desc : Fps 관련 유틸리티 함수(애니메이션 상태 이름 등)
     */

    public struct AnimStateName
    {
        public string _name;
        public int _hash;

        public AnimStateName(string name)
        {
            this._name = name;
            _hash = Animator.StringToHash(name);
        }

    }

    public class FpsUtil
    {
        public const string AssetMenuPath = "";

        public static AnimStateName anim_Idle = new AnimStateName("Idle");
        public static AnimStateName anim_Draw = new AnimStateName("Draw");
        public static AnimStateName anim_Holster = new AnimStateName("Holster");
        public static AnimStateName anim_QuickDraw = new AnimStateName("Quick_Draw");
        public static AnimStateName anim_QuickHolster = new AnimStateName("Quick_Holster");
        public static AnimStateName anim_IsInAir = new AnimStateName("IsInAir");

        public static AnimStateName anim_Inspect = new AnimStateName("Inspect");
        public static AnimStateName anim_MagCheck = new AnimStateName("MagCheck");
        public static AnimStateName anim_DeployAttachment = new AnimStateName("DeployAttachment");
        public static AnimStateName anim_StowAttachment = new AnimStateName("StowAttachment");
        public static AnimStateName anim_ReloadEmpty = new AnimStateName("Reload_Empty");
        public static AnimStateName anim_ReloadTac = new AnimStateName("Reload_Tac");
        public static AnimStateName anim_ReloadStart = new AnimStateName("Reload_Start");
        public static AnimStateName anim_ReloadStartEmpty = new AnimStateName("Reload_Start_Empty");
        public static AnimStateName anim_ReloadLoop = new AnimStateName("Reload_Loop");
        public static AnimStateName anim_ReloadEnd = new AnimStateName("Reload_End");
        public static AnimStateName anim_Fire = new AnimStateName("Fire");
        public static AnimStateName anim_FireOut = new AnimStateName("FireOut");
        public static AnimStateName anim_MagProgress = new AnimStateName("MagProgress");
        public static AnimStateName anim_PistolQuickDraw = new AnimStateName("PistolQuickDraw");
        public static AnimStateName anim_UseQuickDraw = new AnimStateName("UseQuickDraw");
        public static AnimStateName anim_Gait = new AnimStateName("Gait");
        public static AnimStateName anim_DrawSpeed = new AnimStateName("DrawSpeed");

        public static AnimStateName anim_IdleIntensity = new AnimStateName("IdleIntensity");
        public static AnimStateName anim_WalkIntensity = new AnimStateName("WalkIntensity");

    }
}
