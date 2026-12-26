using UnityEngine;

/// <summary>풀에서 만들어진 오브젝트에 붙는 표시용 컴포넌트</summary>
[DisallowMultipleComponent]
public sealed class PooledObject : MonoBehaviour
{
    public GameObject Prefab { get; set; }
    public bool InPool { get; set; }
}
