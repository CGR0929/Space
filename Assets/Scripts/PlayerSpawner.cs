using UnityEngine;

/// <summary>
/// 게임 시작 시 씬에 있는 플레이어를 시작 위치로 옮긴다.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
    [Header("시작 위치")]
    public Transform spawnPoint;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && spawnPoint != null)
            player.transform.position = spawnPoint.position;
        else
            GameLog.Warn("PlayerSpawner: Player 또는 시작 위치가 연결되지 않았습니다.");
    }
}
