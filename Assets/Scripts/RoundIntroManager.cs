using System.Collections;
using UnityEngine;

/// <summary>
/// 라운드 시작 연출: 화면을 멈추거나 가리지 않고, 기체가 아래에서 날아 들어오는 동안
/// 플레이 화면 위에 ROUND 글자가 떠오른다. 기체가 자리를 잡으면 바로 조작할 수 있다.
/// </summary>
public class RoundIntroManager : MonoBehaviour
{
    public RoundBanner banner;
    public Sprite roundSprite;
    public Color lineColor = new Color(1f, 0.55f, 0.12f);
    [Tooltip("기체가 들어오기 시작한 뒤 글자가 나올 때까지 (초)")]
    public float titleDelay = 0.3f;
    [Tooltip("글자가 머무는 시간 (초)")]
    public float titleHold = 1f;
    [Tooltip("글자가 사라진 뒤에 게임을 시작할지 (보스: WARNING 표시와 겹치지 않게)")]
    public bool waitForTitle;
    [Tooltip("글자와 함께 나오는 교신 (Resources/Voice의 파일 이름)")]
    public string voiceLine;

    /// <summary>라운드 시작 연출 중인지 (오프닝 스토리 시간 포함)</summary>
    public static bool IsPlaying { get; private set; }

    private void Awake()
    {
        // 다른 오브젝트의 첫 Update보다 먼저 켜 둠 (적·보스·사격이 연출 중에 시작하지 않도록)
        IsPlaying = true;
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private IEnumerator Start()
    {
        // PlayerSpawner가 시작 위치를 잡고 오프닝 스토리가 켜질 때까지 한 프레임 기다림
        yield return null;

        PlayerFlight flight = FindAnyObjectByType<PlayerFlight>();
        Vector2 startPosition = flight != null ? (Vector2)flight.transform.position : Vector2.zero;
        if (flight != null) flight.PrepareFlyIn();

        while (StoryIntroManager.IsPlaying) yield return null;

        if (Practice.ChooseWeapon)
        {
            PlayerShooting shooting = FindAnyObjectByType<PlayerShooting>();
            yield return WeaponSelect.Choose(shooting);
            shooting.CarryToNextStage();
            Practice.ChooseWeapon = false;
        }

        BGMManager.Instance?.PlayBGM(BGMType.InGame);
        CursorManager.SetVisible(false);
        yield return null; // 음악을 불러오느라 끊긴 프레임은 연출 전에 흘려보냄

        Coroutine title = StartCoroutine(ShowTitle());
        if (flight != null) yield return flight.FlyIn(startPosition);
        if (waitForTitle) yield return title;

        IsPlaying = false;
        if (flight != null && !waitForTitle) ControlGuide.ShowOnce(flight.transform);
    }

    private IEnumerator ShowTitle()
    {
        if (banner == null || roundSprite == null) yield break;
        yield return new WaitForSeconds(titleDelay);
        Narrator.Say(voiceLine, interrupt: true);
        yield return banner.Play(roundSprite, lineColor, titleHold);
    }
}
