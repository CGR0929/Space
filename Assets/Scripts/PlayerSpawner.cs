using UnityEngine;

/// <summary>
/// 게임 시작 시 플레이어를 플레이 영역 아래쪽 가운데로 옮긴다.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
    [Header("시작 위치 (플레이 영역 안의 비율 좌표)")]
    public Vector2 startPosition = new Vector2(0.5f, 0.14f);

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            GameLog.Warn("PlayerSpawner: 씬에서 Player를 찾지 못했습니다.");
            return;
        }

        Vector2 p = Playfield.FromNormalized(startPosition);
        player.transform.position = new Vector3(p.x, p.y, player.transform.position.z);
    }
}
