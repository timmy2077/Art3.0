using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>First chapter only. All graphics and layout are authored in the HUD prefab.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class ReforgeStoneHudView : MonoBehaviour
    {
        public ReforgeExplorationHUD hud;
        public GameObject titleFrame,phaseFrame,inventoryMark,keyboardHint,touchPad;
        public Text phaseText,sourceNotice,noticeText;
        public ReforgeHold[] touchDirections;
        public CanvasGroup noticeVisibility;
        [Tooltip("仅在 Unity 编辑器预览手机方向键；正式设备按平台显示。")]
        public bool previewTouchControls;
        public bool TouchMode => Application.isMobilePlatform || (Application.isEditor && previewTouchControls);
        private void LateUpdate()
        {
            if(hud==null||hud.game==null)return;
            // Counter only the parent UI's non-uniform fit; world art/navigation are untouched.
            var parent=(RectTransform)transform.parent;var rect=(RectTransform)transform;
            float sx=Mathf.Max(.01f,Mathf.Abs(parent.localScale.x)),sy=Mathf.Max(.01f,Mathf.Abs(parent.localScale.y)),fit=Mathf.Min(sx,sy);
            rect.localScale=new Vector3(fit/sx,fit/sy,1);rect.sizeDelta=new Vector2(1920*sx/fit,1080*sy/fit);
            var game=hud.game;
            bool exploring=game.Walker!=null&&!game.HasOpenOverlay&&!ReforgeTestBench.IsOpen;
            if(titleFrame!=null)titleFrame.SetActive(exploring);
            if(phaseFrame!=null)phaseFrame.SetActive(exploring);
            if(keyboardHint!=null)keyboardHint.SetActive(exploring&&!TouchMode);
            if(inventoryMark!=null)inventoryMark.SetActive(exploring&&hud.drawer!=null&&hud.drawer.activeSelf);
            if(phaseText!=null&&game.State!=null)
            {
                var state=game.State;
                phaseText.text=state.done[3]?"春耕复苏 · 修复画像砖":state.done[2]?"牛道已通 · 探索田间":state.done[1]?"木梁已定 · 察看水路":state.done[0]?"水轮已动 · 留意卡扣":"循水复耕 · 察看水轮与田渠";
            }
            if(sourceNotice!=null)sourceNotice.gameObject.SetActive(false);
            if(noticeText!=null&&sourceNotice!=null)noticeText.text=sourceNotice.text;
            if(noticeVisibility!=null)
            {
                float age=game.NoticeAge;
                bool visible=exploring&&sourceNotice!=null&&!string.IsNullOrEmpty(sourceNotice.text)&&age>=0&&age<4.5f;
                noticeVisibility.alpha=visible?Mathf.Min(Mathf.Clamp01(age/.15f),Mathf.Clamp01((4.5f-age)/.35f)):0;
                noticeVisibility.interactable=false;noticeVisibility.blocksRaycasts=false;
            }
            if(hud.desktopHidden!=null)foreach(var control in hud.desktopHidden)if(control!=null)control.SetActive(false);if(touchPad!=null)touchPad.SetActive(exploring&&TouchMode);if(touchDirections!=null)foreach(var hold in touchDirections)if(hold!=null)hold.walker=game.Walker;
            if(hud.interact!=null)hud.interact.gameObject.SetActive(exploring&&TouchMode);
        }
    }
}
