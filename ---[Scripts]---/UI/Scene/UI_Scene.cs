using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace Scripts.UI.Scene
{
    /*
     * File: UI_Scene.cs
     * Desc : 모든 UI Scene의 부모
     */
    public class UI_Scene : UI_Base
    {
        public override bool Init()
        {
            if (base.Init() == false)
                return false;

            Managers.UI.SetCanvas(gameObject, false);
            return true;
        }
    }
}