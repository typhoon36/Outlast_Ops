using UnityEngine;

/*
 * Unity의 Resources.Load()를 사용하여 리소스를 읽어오는 기능을 제공하는 클래스
 */
public class ResourceManager
{
    /// <summary>
    /// 지정된 경로의 리소스를 로드합니다.
    /// </summary>
    /// <typeparam name="T">로드할 리소스의 타입</typeparam>
    /// <param name="path">로드할 리소스의 경로</param>
    /// <returns>로드된 리소스</returns>
    public T Load<T>(string path) where T : Object
    {
        // 찾으려는 타입이 GameObject일 경우 Pool에서 찾음.
        if (typeof(T) == typeof(GameObject))
        {
            string name = path;
            int index = name.LastIndexOf('/');
            if (index >= 0)
                name = name.Substring(index + 1);

            GameObject go = Managers.Pool.GetOriginal(name);
            if (go.IsNull() == false)
                return go as T;
        }


        return Resources.Load<T>(path);
    }

    public GameObject Instantiate(GameObject obj, Transform parent = null)
    {
        if (obj.IsNull() == true)
        {
            Debug.Log("객체가 존재하지 않습니다.");
            return null;
        }

        // 원본 프리팹이 풀링이 적용된 객체인지 확인
        if (obj.GetComponent<Poolable>() != null)
        {
            return Managers.Pool.Pop(obj, parent).gameObject;
        }

        // 해당 original 프리팹을 parent의 자식 객체로 생성하기
        GameObject go = Object.Instantiate(obj, parent);
        go.name = obj.name; //(Clone)이름 없애고 생성

        return go;
    }

    /// <summary>
    /// 프리팹을 생성합니다.
    /// </summary>
    /// <param name="path">생성할 프리팹의 경로</param>
    /// <param name="parent">부모 객체</param>
    /// <returns>생성된 GameObject</returns>
    public GameObject Instantiate(string path, Transform parent = null)
    {
        // original 프리팹 객체 읽어오기.
        GameObject original = Load<GameObject>($"Prefabs/{path}");

        if (original.IsNull() == true)
        {
            Debug.Log($"Failed to load prefab : {path}");
            return null;
        }

        // 원본 프리팹이 풀링이 적용된 객체인지 확인
        if (original.GetComponent<Poolable>() != null)
        {
            // UI 팝업이면 하나만 생성
            if (original.GetComponent<UI_Popup>() != null)
            {
                Managers.Pool.CreatePool(original, 1);
            }

            return Managers.Pool.Pop(original, parent).gameObject;
        }

        // 해당 original 프리팹을 parent의 자식 객체로 생성하기
        GameObject go = Object.Instantiate(original, parent);
        go.name = original.name;    // (Clone) 이름을 없애기 위한 코드

        return go;
    }

    /// <summary>
    /// 오브젝트를 삭제합니다.
    /// </summary>
    /// <param name="go">삭제할 GameObject</param>
    public void Destroy(GameObject go)
    {
        if (go.IsNull() == true) return;


        Poolable poolable = go.GetComponent<Poolable>();
        if (poolable.IsNull() == false)
        {
            Managers.Pool.Push(poolable);
            return;
        }

        Object.Destroy(go);
    }
}