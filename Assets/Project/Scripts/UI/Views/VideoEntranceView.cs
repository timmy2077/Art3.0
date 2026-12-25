using UnityEngine;
using UnityEngine.UI;

public sealed class VideoEntranceView : MonoBehaviour
{
    public Image background;
    public RawImage picture;
    public AspectRatioFitter pictureAspect;
    public Text message;
    public GameObject actions;
    public Button retry, cancel;
    public Color playbackBackground = Color.black;
}
