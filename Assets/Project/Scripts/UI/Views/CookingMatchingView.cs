using UnityEngine;
using UnityEngine.UI;

public sealed class CookingMatchingView : MonoBehaviour
{
    public Text hint;
    public Button[] items, slots;
    public Button close;
    public Color selectedColor = new Color(.75f, .52f, .3f);
}
