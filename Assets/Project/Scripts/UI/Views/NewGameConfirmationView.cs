using UnityEngine;
using UnityEngine.UI;

public sealed class NewGameConfirmationView : MonoBehaviour
{
    public Text message;
    public Button cancel, confirm;
    [TextArea] public string prompt = "重新入画将清空关卡、任务与收藏进度。\n名字和音量设置保留。是否重新开始？";
}
