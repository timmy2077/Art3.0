using UnityEngine;
using UnityEngine.UI;

/// <summary>奖励条目模板；运行时只填入资料，不创建图片/文字或重设布局。</summary>
public sealed class BrickRewardCardView : MonoBehaviour
{
    public Image artwork;
    public Text title;
    public Color missingArtworkColor = new Color(.6f, .54f, .43f);
    public void SetContent(Sprite sprite, string caption)
    {
        artwork.sprite = sprite;
        artwork.enabled = sprite != null;
        title.text = caption;
    }
}
