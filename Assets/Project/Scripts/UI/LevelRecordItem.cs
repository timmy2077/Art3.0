using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class LevelRecordItem : MonoBehaviour
{
    [SerializeField] private Image brickImage;
    [SerializeField] private Text levelNameText;
    private UnityAction currentOpenAction;

    // Button、射线目标和高亮方式在条目预制体编辑；这里只绑定自身的打开动作。
    public void SetOpenAction(UnityAction action)
    {
        Button button = GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError("画像砖条目缺少预置 Button，请在条目预制体中添加。", this);
            return;
        }
        if (currentOpenAction != null) button.onClick.RemoveListener(currentOpenAction);
        currentOpenAction = action;
        if (currentOpenAction != null) button.onClick.AddListener(currentOpenAction);
    }

    public void SetData(string brickId, string brickName, Sprite brickSprite)
    {
        gameObject.name = "BrickRecord_" + brickId;
        if (brickImage != null)
            brickImage.sprite = brickSprite;
        if (levelNameText != null)
            levelNameText.text = "《" + brickName + "》";
    }
}
