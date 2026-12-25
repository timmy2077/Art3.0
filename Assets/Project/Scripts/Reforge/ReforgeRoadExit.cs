using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>只显示离玩家最近的道路名；进入出口区域才能换景。</summary>
    public sealed class ReforgeRoadExit : MonoBehaviour
    {
        public ReforgeRoadJourney journey;
        public int branch;
        [Tooltip("沙地路口的鹿蹄彩蛋支路；抵达后打开彩蛋近景，跳过错路及遇袭判定。")]
        public bool opensSecret;
        public Vector2 approachPoint;
        public Vector2 labelPoint;
        [Tooltip("路名与该路音效共用的感应半径。")]
        public float revealRadius = 200;
        public float crossingRadius = 62;
        public CanvasGroup visibility;
        public Button button;
        [Tooltip("仅在此路文字显示时播放的循环声音。")]
        public AudioSource ambience;
        [Range(0,1)] public float minimumCueVolume=.28f;
        [Range(0,1)] public float maximumCueVolume=.78f;
        [HideInInspector] public Vector2 listeningPoint;
        [HideInInspector] public float listeningRadius = 340;
        public Vector2[] centreLine;
        public float CueDistance(Vector2 position) => LabelDistance(position);
        public float LabelDistance(Vector2 position) => Vector2.Distance(position, labelPoint == Vector2.zero ? approachPoint : labelPoint);
        public bool IsRevealed { get; private set; }
        private Text caption;
        private string normalCaption;
        private float feedbackUntil;
        public void ReportBlocked()
        {
            if(button==null)return;if(caption==null)caption=button.GetComponentInChildren<Text>(true);if(caption==null)return;if(normalCaption==null)normalCaption=caption.text;caption.text="此路暂时走不通";feedbackUntil=Time.unscaledTime+3;
        }
        private void Update(){if(feedbackUntil>0&&Time.unscaledTime>=feedbackUntil){if(caption!=null)caption.text=normalCaption;feedbackUntil=0;}}
        private void Start()
        {
            if (journey == null) journey = GetComponentInParent<ReforgeRoadJourney>();
            if (button != null) button.onClick.AddListener(Choose);
        }
        private void Choose() { if (IsRevealed && journey != null) journey.Choose(branch); }
        public void SetRevealed(bool value, bool instant = false)
        {
            IsRevealed = value;
            if (visibility == null) return;
            visibility.alpha = instant ? (value ? 1 : 0) : Mathf.MoveTowards(visibility.alpha, value ? 1 : 0, Time.unscaledDeltaTime * 8);
            visibility.interactable = value; visibility.blocksRaycasts = value;
        }
        public void Listen(float strength, float pan)
        {
            if (ambience == null) return;
            if (ambience.clip == null) { ambience.volume = 0; if (ambience.isPlaying) ambience.Stop(); return; }
            float volume = strength;
            var data = DataSystem.instance;
            if (data != null) volume *= data.GetSettingsSFX() ? data.GetSettingsVolume()*data.GetSettingsSoundVolume() : 0;
            if(volume<=.001f){ambience.volume=0;if(ambience.isPlaying)ambience.Stop();return;}
            ambience.volume = Mathf.MoveTowards(ambience.volume, volume, Time.unscaledDeltaTime*2);
            ambience.panStereo = pan;
            if (ambience.volume > .001f && !ambience.isPlaying) ambience.Play();
            else if (ambience.volume <= .001f && ambience.isPlaying) ambience.Stop();
        }
        private void OnDisable() { SetRevealed(false, true);if(feedbackUntil>0&&caption!=null)caption.text=normalCaption;feedbackUntil=0;if(ambience!=null){ambience.Stop();ambience.volume=0;} }
    }
}
