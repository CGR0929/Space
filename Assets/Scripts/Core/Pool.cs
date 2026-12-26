using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 총알·폭발처럼 자주 생기고 사라지는 오브젝트를 재사용하는 오브젝트 풀.
/// Instantiate/Destroy를 반복하면 GC가 쌓여 끊김이 생기므로, 꺼 두었다가 다시 켜서 쓴다.
/// 풀은 씬마다 새로 만들어진다 (씬이 바뀌면 "[Pool]" 오브젝트와 함께 정리됨).
/// </summary>
public static class Pool
{
    private static readonly Dictionary<GameObject, Stack<PooledObject>> pools = new Dictionary<GameObject, Stack<PooledObject>>();
    private static Transform root;

    private static Transform Root
    {
        get
        {
            if (root == null)
            {
                // 씬이 바뀌어 이전 풀 오브젝트가 모두 사라진 상태
                pools.Clear();
                root = new GameObject("[Pool]").transform;
            }
            return root;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pools.Clear();
        root = null;
    }

    /// <summary>프리팹 인스턴스를 꺼내 지정 위치에 활성화한다.</summary>
    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        Transform parent = Root;
        if (!pools.TryGetValue(prefab, out Stack<PooledObject> stack))
        {
            stack = new Stack<PooledObject>();
            pools.Add(prefab, stack);
        }

        PooledObject item = null;
        while (item == null && stack.Count > 0)
            item = stack.Pop(); // 이미 파괴된 항목은 건너뜀

        if (item == null)
        {
            GameObject created = Object.Instantiate(prefab, position, rotation, parent);
            PooledObject marker = created.AddComponent<PooledObject>();
            marker.Prefab = prefab;
            return created;
        }

        item.InPool = false;
        item.transform.SetPositionAndRotation(position, rotation);
        item.gameObject.SetActive(true);
        return item.gameObject;
    }

    public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        if (prefab == null) return null;
        GameObject go = Spawn(prefab.gameObject, position, rotation);
        return go.GetComponent<T>();
    }

    /// <summary>풀에 돌려보낸다. 풀에서 나온 오브젝트가 아니면 그냥 파괴한다.</summary>
    public static void Despawn(GameObject go)
    {
        if (go == null) return;

        if (!go.TryGetComponent(out PooledObject item) || item.Prefab == null)
        {
            Object.Destroy(go);
            return;
        }
        if (item.InPool) return; // 같은 프레임에 두 번 반환되는 경우 방지

        if (root == null || !pools.TryGetValue(item.Prefab, out Stack<PooledObject> stack))
        {
            Object.Destroy(go);
            return;
        }

        item.InPool = true;
        go.SetActive(false);
        stack.Push(item);
    }

    /// <summary>첫 발사 때 끊김이 없도록 미리 만들어 둔다.</summary>
    public static void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;

        var temp = new List<GameObject>(count);
        for (int i = 0; i < count; i++)
            temp.Add(Spawn(prefab, new Vector3(0f, -1000f, 0f), Quaternion.identity));
        foreach (GameObject go in temp)
            Despawn(go);
    }
}
