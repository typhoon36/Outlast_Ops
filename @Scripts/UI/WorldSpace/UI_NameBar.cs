using UnityEngine;



/*
 * UI_NameBar - 월드 공간에서 캐릭터의 이름을 표시하는 UI
 * 
 * Init() - UI의 초기화 및 이름 텍스트 설정
 * FixedUpdate() - 캐릭터의 위치에 따라 UI의 위치를 업데이트하고, 카메라를 바라보도록 회전
 */
public class UI_NameBar : UI_Base
{
    enum Gameobjects { Background, }

    enum Texts { NameText, }

    public string nameText;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindObject(typeof(Gameobjects));
        BindText(typeof(Texts));

        GetText((int)Texts.NameText).text = nameText;

        return true;
    }

    void FixedUpdate()
    {
        Transform parent = transform.parent;
        float valueY = (parent.GetComponent<Collider>().bounds.size.y * 1.3f);

        transform.position = parent.position + Vector3.up * valueY;
        GetObject((int)Gameobjects.Background).transform.rotation = Camera.main.transform.rotation;
    }
}
