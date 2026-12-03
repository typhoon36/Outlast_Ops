using System.Collections;
using UnityEngine;


namespace Scripts.Contents.Effects
{
    /*
    * File : EffectData.cs
    * Desc : 풀링되는 이펙트 오브젝트.
    *        id로 구분하며, 재생 후 disableDelayTime만큼 기다렸다가 원래 부모 위치로 돌려놓고 비활성화한다.
    */
    public class EffectData : Effect
    {
        public int id;
        public float disableDelayTime = 0;   // effect 전용 비활성화 딜레이

        // 이펙트가 실행 중인지
        bool isEffect = false;


        public void EffectDisableDelay()
        {
            // 딜레이 시간이 0이라면 바로 비활성화
            if (disableDelayTime == 0)
            {
                gameObject.SetActive(false);
                return;
            }

            // 이펙트가 실행 중이 아니면
            if (isEffect == false)
            {
                StopCoroutine(EffectDisableDelayTime());
                StartCoroutine(EffectDisableDelayTime());
            }
        }


        IEnumerator EffectDisableDelayTime()
        {
            isEffect = true;

            Transform effectParent = transform.parent;
            Vector3 effectPos = transform.localPosition;

            // 부모 빠져나오기
            transform.SetParent(null);

            // 이펙트 비활성화 기다리기
            yield return new WaitForSeconds(disableDelayTime);

            // 원위치 이동 후 비활성화
            transform.SetParent(effectParent);
            transform.localPosition = effectPos;
            transform.localRotation = Quaternion.identity;

            isEffect = false;

            gameObject.SetActive(false);
        }
    }
}