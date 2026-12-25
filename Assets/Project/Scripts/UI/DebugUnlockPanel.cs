using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>仅编辑器及 Development Build 自动启用的关卡测试入口。</summary>
[DefaultExecutionOrder(-1000)]
public sealed class DebugUnlockPanel : MonoBehaviour
{
    [SerializeField] private Font chineseFont;
    private static DebugUnlockPanel instance;
    private static int closedFrame = -1;
    public static bool IsOpen => instance != null && instance.modal != null && instance.modal.activeSelf;
    public static bool BlocksGameplayInput => IsOpen || closedFrame == Time.frameCount;
    private readonly string[] names = { "农耕", "庖厨宴饮", "车马出行", "四神灵瑞", "墓主生活" };
    private Text[] states;
    private Button[] unlockButtons;
    private RectTransform safeArea, window;
    private GameObject modal, launcher, previousSelection;
    private Text feedback;
    private int width, height;
    private Rect lastSafeArea;
    private DebugUnlockView view;
    private Vector3 windowScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; closedFrame = -1; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(Resources.Load<DustBricks.Reforge.ReforgeTestBench>("Reforge/EditableTestBench")!=null)return;
        if (instance != null) return;
        var prefab = Resources.Load<DebugUnlockPanel>("DebugUnlockPanel");
        if (prefab != null) Instantiate(prefab);
        else Debug.LogWarning("[测试工具] 缺少 Resources/DebugUnlockPanel 预制体。");
#endif
    }

    private void Awake()
    {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        Destroy(gameObject);
        return;
#else
        if(Resources.Load<DustBricks.Reforge.ReforgeTestBench>("Reforge/EditableTestBench")!=null){Destroy(gameObject);return;}
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        BindUI();
        SceneManager.sceneLoaded += SceneLoaded;
#endif
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= SceneLoaded;
        instance = null;
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode) { Close(); }

    private bool EntranceActive() => IndexPrologue.IsPlaying || FindObjectOfType<LevelVideoEntrance>() != null;

    private void Update()
    {
        if (launcher == null) return;
        bool blocked = EntranceActive();
        launcher.SetActive(!blocked && !IsOpen);
        if (blocked) { if (IsOpen) Close(); return; }
        if (Input.GetKeyDown(KeyCode.F8)) { if (IsOpen) Close(); else Open(); }
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        if (IsOpen) Refresh();
        if (width != Screen.width || height != Screen.height || lastSafeArea != Screen.safeArea) FitSafeArea();
    }

    public void Open()
    {
        if (modal == null || IsOpen || EntranceActive()) return;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        foreach (var player in FindObjectsOfType<PlayerMovement>())
        {
            player.TouchMove = Vector2.zero;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = Vector2.zero;
        }
        feedback.text = "选择要解锁的关卡。";
        modal.SetActive(true);
        launcher.SetActive(false);
        FitSafeArea();
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;
        modal.SetActive(false);
        closedFrame = Time.frameCount;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        previousSelection = null;
        launcher.SetActive(!EntranceActive());
    }

    public void UnlockLevel(int id)
    {
        if (DataSystem.instance == null || id < 1 || id > names.Length) return;
        DataSystem.instance.UnlockLevel(id);
        FinishUnlock("第 " + id + " 关已解锁");
    }

    public void UnlockAllLevels()
    {
        if (DataSystem.instance == null) return;
        for (int id = 1; id <= names.Length; id++) DataSystem.instance.UnlockLevel(id);
        FinishUnlock("全部 5 个关卡已解锁");
    }

    private void FinishUnlock(string result)
    {
        foreach (var brick in FindObjectsOfType<LevelUnlock>(true)) brick.RefreshLevelState();
        bool persistent = DataSystem.instance.enablePersistence;
        bool saved = !persistent || SaveManager.Instance.SaveNow();
        feedback.text = result + (persistent ? (saved ? "，已保存。" : "，但存档写入失败；退出后可能丢失。") : "（当前为临时测试数据）。");
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < names.Length; i++)
        {
            bool unlocked = DataSystem.instance != null && DataSystem.instance.IsLevelUnlocked(i + 1);
            states[i].text = unlocked ? "已解锁" : "未解锁";
            states[i].color = unlocked ? view.unlockedColor : view.lockedColor;
            unlockButtons[i].interactable = !unlocked && DataSystem.instance != null;
        }
    }

    private void BindUI()
    {
        view = GetComponent<DebugUnlockView>();
        if (view == null) throw new System.InvalidOperationException("DebugUnlockPanel 缺少完整的 DebugUnlockView 预制体层级。");
        safeArea = view.safeArea; window = view.window; modal = view.modal;
        launcher = view.launcher.gameObject; feedback = view.feedback;
        states = view.states; unlockButtons = view.unlockButtons;
        windowScale = window.localScale;
        view.launcher.onClick.AddListener(Open); view.close.onClick.AddListener(Close);
        view.unlockAll.onClick.AddListener(UnlockAllLevels);
        for (int i = 0; i < unlockButtons.Length; i++)
        {
            int id = i + 1;
            unlockButtons[i].onClick.AddListener(() => UnlockLevel(id));
        }
        modal.SetActive(false);
        FitSafeArea();
    }

    private void FitSafeArea()
    {
        width = Screen.width; height = Screen.height; lastSafeArea = Screen.safeArea;
        if (width <= 0 || height <= 0) return;
        Vector2 min = new Vector2(lastSafeArea.xMin / width, lastSafeArea.yMin / height);
        Vector2 max = new Vector2(lastSafeArea.xMax / width, lastSafeArea.yMax / height);
        safeArea.anchorMin = min; safeArea.anchorMax = max; safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        var content = (RectTransform)window.parent;
        content.anchorMin = min; content.anchorMax = max; content.offsetMin = content.offsetMax = Vector2.zero;
        Canvas.ForceUpdateCanvases();
        float scale = Mathf.Min(1f, content.rect.width / (window.sizeDelta.x * windowScale.x + view.safePadding.x), content.rect.height / (window.sizeDelta.y * windowScale.y + view.safePadding.y));
        window.localScale = windowScale * scale;
    }

}
