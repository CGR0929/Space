using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>지금까지 모은 보조 무기 4칸과 능력 6칸, 그리고 계열 세트. 카드 화면과 플레이 화면 옆에서 함께 쓴다</summary>
public class AbilityBuildView : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        public Image back, icon;
        public TMP_Text level;
    }

    public Slot[] weapons, passives;
    public TMP_Text sets;

    private static readonly Color empty = new Color(0.09f, 0.12f, 0.2f, 0.75f), evolvedColor = new Color(1f, 0.78f, 0.3f);

    private void OnEnable()
    {
        Abilities.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => Abilities.Changed -= Refresh;

    private void Refresh()
    {
        Fill(weapons, Abilities.Weapons);
        Fill(passives, Abilities.Passives);
        if (sets == null) return;
        // 계열이 셋이면 한 줄에 다 안 들어갈 수 있으므로, 단어 중간에서 꺾이지 않게 글자를 줄임
        sets.textWrappingMode = TextWrappingModes.NoWrap;
        sets.enableAutoSizing = true;
        if (sets.fontSizeMin > sets.fontSize * 0.5f || sets.fontSizeMax < sets.fontSize) { sets.fontSizeMax = sets.fontSize; sets.fontSizeMin = sets.fontSize * 0.5f; }
        sets.text = AbilityText.Sets();
    }

    private static void Fill(Slot[] slots, IReadOnlyList<AbilityId> owned)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            bool has = i < owned.Count;
            slot.icon.enabled = has;
            slot.level.enabled = has;
            if (!has) { slot.back.color = empty; continue; }
            AbilityId id = owned[i];
            bool evolved = Abilities.IsEvolved(id);
            slot.icon.sprite = AbilityArt.Instance.Icon(id);
            Color family = AbilityText.ColorOf(Abilities.Get(id).family);
            slot.back.color = evolved ? evolvedColor : Color.Lerp(empty, family, 0.45f);
            slot.level.text = evolved ? "EVO" : Abilities.LevelOf(id) >= Abilities.MaxLevel ? "MAX" : Abilities.LevelOf(id).ToString();
            slot.level.color = Abilities.LevelOf(id) >= Abilities.MaxLevel ? new Color(1f, 0.89f, 0.48f) : Color.white;
        }
    }
}
