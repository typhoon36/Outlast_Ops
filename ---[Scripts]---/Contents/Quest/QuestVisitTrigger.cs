using UnityEngine;


namespace Scripts.Contents
{
    /*
     * File : QuestVisitTrigger.cs
     * Desc : Visit(위치 방문) 타입 퀘스트 트리거.
     * 콜라이더를 Is Trigger로 설정한 오브젝트에 부착하고,
     * targetId를 해당 QuestData.targetId와 동일하게 지정한다.
   */
    public class QuestVisitTrigger : MonoBehaviour
    {
        [SerializeField] int targetId;
        [SerializeField] bool triggerOnce = true; // 한 번 방문 처리되면 다시 발동하지 않음

        bool _triggered;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            if (triggerOnce && _triggered) return;

            _triggered = true;
            QuestManager.NotifyLocationVisited(targetId);
        }
    }
}