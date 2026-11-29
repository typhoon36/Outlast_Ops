/*
 * File : QuestTypeCompat.cs
 * Desc : 시트의 Mark(7)를 PlaceItem(6)으로 통합 (표식 설치 = 아이템 설치).
 * 
 * [Memo]
 *  - 아이템설치를 표식설치와 비슷하게 설치하기위해 통합.
 */
public static class QuestTypeCompat
{
    public static Define.QuestType Normalize(int raw)
    {
        var type = (Define.QuestType)raw;

        return type
            == Define.QuestType.Mark
            ? Define.QuestType.PlaceItem : type;
    }
}
