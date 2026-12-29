using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 다른 화면 위에 통째로 뜨는 화면 (순위표, 아이디 입력). Resources의 프리팹을 그때그때 불러 쓰고 닫으면 지운다.
/// 열려 있는 동안 아래 화면은 뒤로 가기(Esc·B)에 반응하지 않아야 하므로 AnyOpen을 확인한다.
/// </summary>
public abstract class OverlayScreen : MonoBehaviour
{
    private static readonly List<OverlayScreen> open = new List<OverlayScreen>();
    private static int closedFrame = -1;

    /// <summary>떠 있는 화면이 있는지 (이번 프레임에 막 닫힌 것도 포함)</summary>
    public static bool AnyOpen => open.Count > 0 || closedFrame == Time.frameCount;

    /// <summary>닫힐 때 호출</summary>
    public event Action Closed;

    private int openedFrame;
    private readonly List<CanvasGroup> covered = new List<CanvasGroup>();

    /// <summary>맨 위에 있어서 입력을 받아도 되는지</summary>
    protected bool OnTop => open.Count > 0 && open[open.Count - 1] == this && openedFrame != Time.frameCount && !ScreenFader.IsBusy;

    protected static T Show<T>(string resource) where T : OverlayScreen
    {
        T prefab = Resources.Load<T>(resource);
        return prefab != null ? Instantiate(prefab) : null;
    }

    protected virtual void Awake()
    {
        open.Add(this);
        openedFrame = Time.frameCount;
        GetComponent<Canvas>().sortingOrder += open.Count;

        // 방향키·패드로 고를 때 뒤에 가려진 버튼으로 넘어가지 않게
        foreach (UnityEngine.UI.GraphicRaycaster other in FindObjectsByType<UnityEngine.UI.GraphicRaycaster>())
        {
            if (other.gameObject == gameObject) continue;
            if (!other.TryGetComponent(out CanvasGroup group)) group = other.gameObject.AddComponent<CanvasGroup>();
            if (!group.interactable) continue;
            group.interactable = false;
            covered.Add(group);
        }
    }

    protected virtual void OnDestroy()
    {
        if (open.Remove(this)) closedFrame = Time.frameCount;
        Uncover();
    }

    /// <summary>화면 닫기 (BACK 버튼, Esc·B)</summary>
    public void Close()
    {
        if (!open.Remove(this)) return;
        closedFrame = Time.frameCount;
        Uncover();
        gameObject.SetActive(false);
        Destroy(gameObject);
        Closed?.Invoke();
    }

    private void Uncover()
    {
        foreach (CanvasGroup group in covered)
            if (group != null) group.interactable = true;
        covered.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        open.Clear();
        closedFrame = -1;
    }
}
