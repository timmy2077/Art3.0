using UnityEngine;
using UnityEngine.UI;

public sealed class DebugUnlockView : MonoBehaviour
{
    public RectTransform safeArea, window;
    public GameObject modal;
    public Button launcher, close, unlockAll;
    public Button[] unlockButtons;
    public Text[] states;
    public Text feedback;
    public Color unlockedColor = new Color(.36f, .85f, .69f);
    public Color lockedColor = new Color(.7f, .72f, .77f);
    public Vector2 safePadding = new Vector2(40, 40);
}
