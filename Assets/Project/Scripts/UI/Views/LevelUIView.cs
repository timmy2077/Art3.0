using UnityEngine;
using UnityEngine.UI;

/// <summary>关卡界面只保存控件引用与显示状态；布局、字体和颜色在预制体编辑。</summary>
public sealed class LevelUIView : MonoBehaviour
{
    public Text notice, entry, story, hint;
    public Button openPuzzle, closePuzzle, continueChapter;
    public GameObject modal, puzzleContent, victoryContent;
    public Image[] pieces;
    public Button[] pieceButtons;
    public Text[] missingLabels;
    public BrickRewardView rewards;
    [Header("关卡特有控件")]
    public Text[] worldLabels;
    public Vector2 worldLabelOffset = new Vector2(0, 34);
    public CookingMatchingView matching;
    public CookingTouchControlsView touchControls;
    [Header("交互状态颜色（普通颜色取自各图片自身）")]
    public Color missingColor = new Color(.27f, .22f, .16f, .25f);
    public Color selectedColor = new Color(1f, .76f, .5f);
}
