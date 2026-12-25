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
        private ReforgeRoadExit nearby;
        private void Start()
        {
            journal.onClick.AddListener(() => Open("journal")); map.onClick.AddListener(() => Open("map"));
            menu.onClick.AddListener(() => Open("pause")); tools.onClick.AddListener(() => drawer.SetActive(!drawer.activeSelf));
            drawerClose.onClick.AddListener(() => drawer.SetActive(false)); hints.onClick.AddListener(() => Open("hint"));
            collection.onClick.AddListener(() => Open("collection")); restoration.onClick.AddListener(() => Open("restore"));
            evidenceMap.onClick.AddListener(() => { if(game.chapter==3){drawer.SetActive(false);game.RevisitRoadSecret();}else Open("journal"); });
            observe.onClick.AddListener(() => { if (game.roadJourney != null && game.roadJourney.Current.CanObserve(game.Walker.Position)) Open("roadclue"); });
            interact.onClick.AddListener(() => game.InteractNearby()); drawer.SetActive(false);
        }
        private void Open(string screen) { drawer.SetActive(false); game.Open(screen); }
        private void LateUpdate()
        {
            foreach (var go in suppressed) if (go != null && go.activeSelf) go.SetActive(false);
            if (!Application.isMobilePlatform) foreach (var go in desktopHidden) if (go != null && go.activeSelf) go.SetActive(false);
            var bench = ReforgeTestBench.Instance; if (bench != null && bench.launcher != null) bench.launcher.gameObject.SetActive(false);
            bool exploring = game.Walker != null && !game.HasOpenOverlay && !ReforgeTestBench.IsOpen && (game.roadJourney==null||!game.roadJourney.Ended);
            journal.gameObject.SetActive(exploring); map.gameObject.SetActive(exploring); menu.gameObject.SetActive(exploring); tools.gameObject.SetActive(exploring);
            if (!exploring) drawer.SetActive(false);
            hints.gameObject.SetActive(game.chapter!=3);
            evidenceMap.gameObject.SetActive(game.chapter!=3||(game.State!=null&&game.State.node>=4&&!game.State.egg&&game.roadJourney!=null&&!game.roadJourney.travelling));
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
