using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>展示资料与列表数量由代码控制，控件、卡片模板和排版全部保存在预制体中。</summary>
public class BrickRewardView : MonoBehaviour
{
    public RecordWindow catalog;
    public Font font;
    public NextLevelButton source;
    public bool buildOnEnable;
    public Text collectionHint;
    public RectTransform content;
    public BrickRewardCardView cardTemplate;
    [TextArea] public string emptyMessage = "本关暂无新增砖画，已收藏的成果可回主页的画像砖录查看。";
    [TextArea] public string rewardMessage = "本关解锁了{0}个石像砖，快回主页的画像砖录瞧瞧吧！";
    public int ActiveCardCount
    {
        get
        {
            int count = 0;
            if (content != null) foreach (Transform child in content)
                if (child.gameObject.activeSelf && child.GetComponent<BrickRewardCardView>() != null) count++;
            return count;
        }
    }
    private void OnEnable()
    {
        if (!Application.isPlaying || !buildOnEnable) return;
        if (source != null) source.GrantBrickRewards();
        Build(source != null ? source.RewardBrickIds : null);
    }
    // size 参数保留以兼容既有调用；界面尺寸现在由预制体决定。
    public static void Show(Transform parent, NextLevelButton source, Vector2 size)
    {
        BrickRewardView existing = parent.GetComponentInChildren<BrickRewardView>(true);
        if (existing != null) { existing.source = source; existing.Build(source != null ? source.RewardBrickIds : null); return; }
        BrickRewardView prefab = Resources.Load<BrickRewardView>("BrickRewardView");
        if (prefab == null) { Debug.LogError("缺少 BrickRewardView 奖励界面预制体"); return; }
        BrickRewardView view = Instantiate(prefab, parent, false);
        view.name = "本关砖画收藏"; view.source = source;
        view.Build(source != null ? source.RewardBrickIds : null);
    }
    public void Build(string[] ids)
    {
        if (content == null || cardTemplate == null || collectionHint == null)
            throw new System.InvalidOperationException("奖励界面未绑定卡片模板，请使用完整的 BrickRewardView.prefab。");
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Transform child = content.GetChild(i);
            if (child == cardTemplate.transform || child.GetComponent<BrickRewardCardView>() == null) continue;
            child.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(child.gameObject); else DestroyImmediate(child.gameObject);
        }
        cardTemplate.gameObject.SetActive(false);
        var rewards = new List<string>(); var seen = new HashSet<string>();
        if (ids != null) foreach (string raw in ids)
            if (!string.IsNullOrWhiteSpace(raw) && seen.Add(raw.Trim())) rewards.Add(raw.Trim());
        collectionHint.text = rewards.Count == 0 ? emptyMessage : string.Format(rewardMessage, rewards.Count);
        foreach (string id in rewards)
        {
            Sprite sprite = null; string title = id;
            if (catalog != null && !catalog.TryGetBrick(id, out sprite, out title)) Debug.LogWarning("画像砖录未登记奖励：" + id);
            BrickRewardCardView card = Instantiate(cardTemplate, content, false);
            card.name = id; card.SetContent(sprite, title); card.gameObject.SetActive(true);
        }
    }
}
