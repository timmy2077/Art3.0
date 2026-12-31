using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>探索时精简，详细功能收进预置抽屉；所有布局仍可在预制体编辑。</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ReforgeExplorationHUD : MonoBehaviour
    {
        public ReforgeGame game;
        public GameObject[] suppressed;
        public GameObject[] desktopHidden;
        public Button journal, map, menu, tools, observe, interact;
        public GameObject drawer;
        public Button drawerClose, hints, collection, restoration, evidenceMap;
        public Text location, context;
        public CanvasGroup noticeGroup;
        public bool compactTopBar;
        private ReforgeRoadExit nearby;
        private void Start()
        {
            if (game == null) game = GetComponentInParent<ReforgeGame>();
            if(compactTopBar){
                HideOriginalControls();
                if (map != null) map.onClick.AddListener(()=>Open("map"));
                if (observe != null) observe.onClick.AddListener(ObserveNearby);
                menu.onClick.AddListener(()=>Open("settings"));
                hints.onClick.AddListener(()=>Open("hint"));restoration.onClick.AddListener(()=>Open("restore"));
                if(interact!=null)interact.onClick.AddListener(()=>game.InteractNearby());
                return;
            }
            journal.onClick.AddListener(() => Open("journal")); map.onClick.AddListener(() => Open("map"));
            menu.onClick.AddListener(() => Open("pause")); tools.onClick.AddListener(() => drawer.SetActive(!drawer.activeSelf));
            drawerClose.onClick.AddListener(() => drawer.SetActive(false)); hints.onClick.AddListener(() => Open("hint"));
            collection.onClick.AddListener(() => Open("collection")); restoration.onClick.AddListener(() => Open("restore"));
            evidenceMap.onClick.AddListener(() => { if(game.chapter==3){drawer.SetActive(false);game.RevisitRoadSecret();}else Open("journal"); });
            observe.onClick.AddListener(() => { if (game.roadJourney != null && game.roadJourney.Current.CanObserve(game.Walker.Position)) Open("roadclue"); });
            interact.onClick.AddListener(() => game.InteractNearby()); drawer.SetActive(false);
        }
        private void ObserveNearby()
        {
            if (game.roadJourney != null) Open("roadclue");
            else game.InteractNearby();
        }

        private void HideOriginalControls()
        {
            // Some chapters have no per-instance suppression references.
            var design = game.DesignRoot;
            if (design == null) return;
            foreach (string key in new[] { "全屏顶栏底", "全屏底栏底", "题签", "章节名",
                "ChapterJournal", "ChapterPause", "全屏浮动操作栏", "Interact", "Move0", "Move1", "Move2", "Move3" })
            {
                var control = design.Find(key);
                if (control != null) control.gameObject.SetActive(false);
            }
            foreach (Transform child in design)
                if (child.name == "墨线") child.gameObject.SetActive(false);
        }
        private void Open(string screen) { if(drawer!=null)drawer.SetActive(false); game.Open(screen); }
        private void LateUpdate()
        {
            if (game == null) return;
            foreach (var go in suppressed) if (go != null && go.activeSelf) go.SetActive(false);
            if (!Application.isMobilePlatform) foreach (var go in desktopHidden) if (go != null && go.activeSelf) go.SetActive(false);
            var bench = ReforgeTestBench.Instance; if (bench != null && bench.launcher != null) bench.launcher.gameObject.SetActive(false);
            bool exploring = game.Walker != null && !game.HasOpenOverlay && !ReforgeTestBench.IsOpen && (game.roadJourney==null||!game.roadJourney.Ended);
            if (map != null) map.gameObject.SetActive(exploring);
            menu.gameObject.SetActive(exploring);
            if(compactTopBar){
                hints.gameObject.SetActive(exploring);restoration.gameObject.SetActive(exploring);
                if (observe != null) observe.gameObject.SetActive(exploring);
                if (interact != null) interact.gameObject.SetActive(exploring && Application.isMobilePlatform);
                if (location != null)
                {
                    var stage = game.roadJourney != null ? game.roadJourney.Current : null;
                    if (stage != null) location.text = stage.locationName;
                    location.gameObject.SetActive(exploring);
                }
                if (context != null) context.gameObject.SetActive(false);
                return;
            }else{
                journal.gameObject.SetActive(exploring);tools.gameObject.SetActive(exploring);
                if(!exploring)drawer.SetActive(false);
                hints.gameObject.SetActive(game.chapter!=3);
                evidenceMap.gameObject.SetActive(game.chapter!=3||(game.State!=null&&game.State.node>=4&&!game.State.egg&&game.roadJourney!=null&&!game.roadJourney.travelling));
            }
            if (location != null)
            {
                var stage = game.roadJourney != null ? game.roadJourney.Current : null;
                location.text = stage != null ? stage.locationName : ReforgeRules.Titles[game.chapter - 1]; location.gameObject.SetActive(exploring);
            }
            bool road = game.chapter == 3 && game.roadJourney != null && game.roadJourney.Current != null;
            if (road && exploring)
            {
                var stage = game.roadJourney.Current; nearby = stage.NearestRoute(game.Walker.Position);
                observe.gameObject.SetActive(false);context.text="";
                interact.gameObject.SetActive(Application.isMobilePlatform&&(nearby!=null||game.State.node>=6));
            }
            else { nearby = null; observe.gameObject.SetActive(false); context.text = ""; interact.gameObject.SetActive(exploring && Application.isMobilePlatform); }
            context.gameObject.SetActive(exploring && context.text.Length > 0);
            if (noticeGroup != null)
            {
                noticeGroup.alpha = game.chapter!=3&&game.NoticeAge < 4.5f ? 1 : 0;
                noticeGroup.blocksRaycasts = false; noticeGroup.interactable = false;
            }
        }
    }
}
