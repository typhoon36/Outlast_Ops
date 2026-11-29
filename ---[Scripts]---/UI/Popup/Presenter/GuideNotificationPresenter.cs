using UnityEngine;

/*
 * File : GuideNotificationPresenter.cs
 * Desc: 서비스(Core) -> UI 알림 연결 지점
 * 
 * [Memo]
 * 서비스는 UI를 참조하지 않고 이벤트만 발행하며, 표시 방식(UI_Guide)은 이 클래스만 안다.
 * 알림을 내는 서비스가 늘어나면 Bind 오버로드를 여기에 추가한다
 * (예: Health, Quest, Insurance -> 같은 UI_Guide 토스트로 통일).
 */

public static class GuideNotificationPresenter
{
    public static void Bind(StatsService stats)
    {
        if (stats == null) return;
        stats.Notified += Show;
    }

    /// <summary>
    /// 알림을 표시합니다.
    /// </summary>
    /// <param name="message">표시할 메시지</param>
    /// <param name="color">메시지 색상</param>
    static void Show(string message, Color color)
    {
        Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, color);
    }
}
