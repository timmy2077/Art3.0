using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 所有关卡的通用基类。
/// 封装了 5 关共用的逻辑：修砖拼图、打字机提示、对话 UI 适配、文字加载、存档、世界标签定位。
/// 子类（如 FarmingPuzzle、CookingPuzzle）只需实现本关特有的交互/提示/物体恢复逻辑。
/// </summary>
public abstract class LevelBase : MonoBehaviour
{
    // ==================== Inspector 配置（所有关卡共用） ====================
    public PlayerMovement player;
    public PlayerTaskManager tasks;
    public TaskDataStorage storage;
    public Font font;
    public Sprite restoredBrick;
    public NextLevelButton nextLevel;
    [Header("可编辑界面（优先使用关卡中的预制体实例）")]
    [SerializeField] private LevelUIView uiPrefab;
    protected LevelUIView levelUI;
    private Color[] normalPieceColors;

    [Header("提示文字打字机")]
    [Tooltip("提示文字每个字出现的间隔（秒），越小越快")]
    public float noticeTypeInterval = 0.045f;

    // ==================== 公共状态 ====================
    public bool ModalOpen => modal != null && modal.activeSelf;
    public bool BrickSolved { get; protected set; }
    public bool HasMissingPiece => tasks.IsTaskCompleted(storage.finalTaskId);
    public int MissingPieceIndex { get; protected set; }
    public string CurrentHint { get; protected set; }
    public int[] PieceOrder => (int[])pieceOrder.Clone();
    public bool Accepted => tasks.CurrentState != PlayerTaskManager.QuestState.NotAccepted;
    public virtual bool IsInteractionBlocked => ModalOpen;
    public virtual bool AllowNPCDialogue(NPCInteraction npc) => !IsInteractionBlocked &&
        !(npc.dialogueData.isCoreNPC && tasks.CurrentState >= PlayerTaskManager.QuestState.ObjectivesCompleted);
    public virtual void OnDialogueFinished(NPCInteraction npc) { }

    // ==================== 子类需实现的抽象成员 ====================
    /// <summary>关卡 ID，用于从 Resources/LevelText/{id}.json 加载文字</summary>
    protected abstract string LevelId { get; }
    /// <summary>存档中记录的继续游戏场景名，如 "Level1"</summary>
    protected abstract string ResumeSceneName { get; }
    /// <summary>文字配置兜底（JSON 丢失时使用）</summary>
    protected abstract LevelTextBase BuildDefaultText();
    /// <summary>加载本关文字（子类在此调用 LevelTextLoader.Load 并赋值给 texts）</summary>
    protected abstract void LoadTexts();
    /// <summary>恢复本关特有的物体状态（如牛栏、耕具）</summary>
    protected abstract void RestoreLevelProgress();
    /// <summary>每帧本关特有的逻辑（如赶牛检测）</summary>
    protected abstract void UpdateLevel();
    /// <summary>当前顶部提示文字</summary>
    protected abstract string GetCurrentHint();
    /// <summary>处理 E 键交互，返回是否处理</summary>
    protected abstract bool TryInteract();
    /// <summary>定位本关的世界标签（NPC 头顶名等）</summary>
    protected abstract void PositionWorldLabels(Camera camera);
    /// <summary>构建本关特有的 UI（如 NPC 头顶名、道具名）</summary>
    protected abstract void BindLevelUI(Transform canvasTransform);
    /// <summary>DataSystem 解锁画像砖用的 key，如 "gengzhong"</summary>
    protected abstract string BrickKey { get; }
    /// <summary>通关后解锁的下一关索引，如 2</summary>
    protected abstract int NextLevelIndex { get; }

    // ==================== 文字配置 ====================
    protected LevelTextBase texts;

    // ==================== 私有状态 ====================
    private string SaveKey(string suffix) => "Quest." + storage.questId + ".Puzzle." + suffix;
    private readonly int[] pieceOrder = new int[9];
    private Sprite[] brickPieces;
    private Image[] pieceImages;
    private Button[] pieceButtons;
    private Text[] missingLabels;
    private int selectedPiece = -1;
    private GameObject modal, puzzleContent, victoryContent;
    protected Text noticeText, puzzleHint, puzzleStory, puzzleEntry;
    private RectTransform canvasRect;
    private Camera fieldCamera;
    private readonly Queue<(string message, float seconds)> notices = new Queue<(string, float)>();
    private float noticeUntil, interactionReadyAt;
    private string activeNotice = "";
    private bool wasAccepted;
    private Coroutine noticeTypeCoroutine;
    private bool isTypingNotice;

    // ==================== 生命周期 ====================
    protected virtual void Start()
    {
        LoadTexts();
        if (DataSystem.instance != null && DataSystem.instance.enablePersistence)
        {
            SaveManager.Instance.SetString("Game.ResumeScene", ResumeSceneName);
            SaveManager.Instance.SetInt("Game.Started", 1);
            SaveManager.Instance.Save();
        }
        RestoreProgress();
        PreparePieces();
        BuildUI();
        foreach (DialogueManager dialogue in FindObjectsOfType<DialogueManager>(true)) ConfigureDialogueUI(dialogue);
        ShowOpening();
        RefreshPieces();
    }

    /// <summary>对话开始时调用：清掉打字机提示，避免与对话文字冲突。子类可覆写添加本关逻辑。</summary>
    public virtual void OnDialogueStarted(NPCInteraction npc)
    {
        ClearNotices();
    }

    protected void ClearNotices()
    {
        activeNotice = "";
        noticeUntil = 0;
        notices.Clear();
        if (noticeTypeCoroutine != null) { StopCoroutine(noticeTypeCoroutine); noticeTypeCoroutine = null; }
        isTypingNotice = false;
    }

    // ==================== 存档恢复 ====================
    public void RestoreProgress()
    {
        tasks.RestoreTask(storage);
        BrickSolved = tasks.PersistenceEnabled && SaveManager.Instance.GetInt(SaveKey("Solved"), HasMissingPiece ? 1 : 0) == 1;
        MissingPieceIndex = tasks.PersistenceEnabled ? SaveManager.Instance.GetInt(SaveKey("MissingPiece"), -1) : -1;
        if (MissingPieceIndex < 0 || MissingPieceIndex >= 9)
        {
            MissingPieceIndex = Random.Range(0, 9);
            SavePuzzleValue("MissingPiece", MissingPieceIndex);
        }
        wasAccepted = Accepted;
        notices.Clear(); noticeUntil = 0; activeNotice = ""; selectedPiece = -1;
        RestoreLevelProgress();
        if (pieceImages != null) { ShowOpening(); RefreshPieces(); }
    }

    // ==================== 开场提示 ====================
    protected virtual void ShowOpening()
    {
        if (!Accepted && texts != null && texts.opening != null)
        {
            foreach (OpeningNotice line in texts.opening)
                Notice(line.text, line.seconds);
        }
    }

    // ==================== 对话 UI 适配 ====================
    public void ConfigureDialogueUI(DialogueManager dialogue)
    {
        if (dialogue == null || dialogue.dialogueUI == null) return;

        if (dialogue.dialogueUI.interactionHint != null)
        {
            GameObject legacyHint = dialogue.dialogueUI.interactionHint;
            HideLegacyOverlay(legacyHint);
            if (dialogue.dialogueUI.continueHint == legacyHint) dialogue.dialogueUI.continueHint = null;
            dialogue.dialogueUI.interactionHint = null;
        }

        if (dialogue.taskInfoPanel != null)
        {
            if (dialogue.taskInfoPanel.congratulationsPanel != null)
                dialogue.taskInfoPanel.congratulationsPanel.SetActive(false);
            dialogue.taskInfoPanel.congratulationsPanel = null;
        }
    }

    private static void HideLegacyOverlay(GameObject target)
    {
        // 不能用 ?? 操作符——Unity 的"假空"组件不会被 CLR 的 ?? 识别
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 0; group.interactable = false; group.blocksRaycasts = false;
        }
        foreach (Graphic graphic in target.GetComponentsInChildren<Graphic>(true)) graphic.enabled = false;
        target.SetActive(false);
    }

    // ==================== 每帧更新 ====================
    private void Update()
    {
        if (DebugUnlockPanel.BlocksGameplayInput) return;
        if (ModalOpen)
        {
            noticeUntil += Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape)) CloseModal();
            return;
        }
        bool talking = DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive;
        if (Accepted && !wasAccepted)
            Notice(texts != null ? texts.accepted : "", 7f);
        wasAccepted = Accepted;

        UpdateLevel();

        CurrentHint = GetCurrentHint();

        if (talking)
        {
            noticeUntil += Time.unscaledDeltaTime;
            noticeText.text = "";
            if (isTypingNotice)
            {
                if (noticeTypeCoroutine != null) { StopCoroutine(noticeTypeCoroutine); noticeTypeCoroutine = null; }
                isTypingNotice = false;
            }
        }
        else
        {
            if (Time.unscaledTime >= noticeUntil && notices.Count > 0)
            {
                var notice = notices.Dequeue();
                ShowNotice(notice.message, notice.seconds);
            }
            if (!isTypingNotice)
                noticeText.text = Time.unscaledTime < noticeUntil ? activeNotice : CurrentHint;
        }

        if (!talking && Time.unscaledTime >= interactionReadyAt && Input.GetKeyDown(KeyCode.E))
            TryInteract();
    }

    private void LateUpdate()
    {
        if (fieldCamera == null)
            foreach (Camera candidate in Camera.allCameras)
                if (candidate.gameObject.scene == gameObject.scene && candidate.targetTexture == null &&
                    (fieldCamera == null || candidate.depth > fieldCamera.depth)) fieldCamera = candidate;
        if (fieldCamera != null)
            PositionWorldLabels(fieldCamera);
    }

    /// <summary>把世界坐标的标签定位到屏幕对应位置（供子类 PositionWorldLabels 调用）</summary>
    protected void PositionWorldLabel(Text label, Vector3 head, Camera camera, bool available)
    {
        if (label == null) return;
        Vector3 screen = camera.WorldToScreenPoint(head);
        bool visible = available && !ModalOpen && screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
        label.gameObject.SetActive(visible);
        if (visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
            label.rectTransform.anchoredPosition = local + levelUI.worldLabelOffset;
    }

    // ==================== 打字机提示 ====================
    public void Notice(string message, float seconds = 5f)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (Time.unscaledTime < noticeUntil) { notices.Enqueue((message, seconds)); return; }
        ShowNotice(message, seconds);
    }

    private void ShowNotice(string message, float seconds)
    {
        activeNotice = message;
        if (noticeTypeCoroutine != null) { StopCoroutine(noticeTypeCoroutine); noticeTypeCoroutine = null; }
        isTypingNotice = false;

        if (noticeText == null)
        {
            noticeUntil = Time.unscaledTime + seconds;
            return;
        }
        noticeUntil = float.MaxValue;
        noticeTypeCoroutine = StartCoroutine(TypeNotice(message, seconds));
    }

    private IEnumerator TypeNotice(string message, float seconds)
    {
        isTypingNotice = true;
        noticeText.text = "";
        foreach (char c in message)
        {
            if (noticeText == null) break;
            noticeText.text += c;
            yield return new WaitForSecondsRealtime(noticeTypeInterval);
        }
        isTypingNotice = false;
        noticeTypeCoroutine = null;
        noticeUntil = Time.unscaledTime + seconds;
    }

    // ==================== 拼图面板 ====================
    public void OpenRestoration()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return;
        modal.SetActive(true); player.InputLocked = true;
        player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        puzzleContent.SetActive(!BrickSolved); victoryContent.SetActive(BrickSolved); RefreshPieces();
    }

    public void CloseModal()
    {
        modal.SetActive(false); player.InputLocked = false;
        selectedPiece = -1;
        interactionReadyAt = Time.unscaledTime + 0.2f;
    }

    public void SelectPiece(int index)
    {
        if (!ModalOpen || !HasMissingPiece || BrickSolved || index < 0 || index >= pieceOrder.Length) return;
        if (selectedPiece < 0) selectedPiece = index;
        else
        {
            int value = pieceOrder[selectedPiece]; pieceOrder[selectedPiece] = pieceOrder[index]; pieceOrder[index] = value;
            selectedPiece = -1;
            if (IsArrangementCorrect())
            {
                BrickSolved = true;
                SavePuzzleValue("Solved", 1);
                DataSystem.instance?.UnlockBrick(BrickKey);
                DataSystem.instance?.UnlockLevel(NextLevelIndex);
                if (nextLevel != null) nextLevel.GrantBrickRewards();
                puzzleContent.SetActive(false); victoryContent.SetActive(true);
            }
        }
        RefreshPieces();
    }

    protected void RefreshPieces()
    {
        for (int i = 0; i < pieceImages.Length; i++)
        {
            bool missing = !HasMissingPiece && pieceOrder[i] == MissingPieceIndex;
            pieceImages[i].sprite = missing ? null : brickPieces[pieceOrder[i]];
            pieceImages[i].color = missing ? levelUI.missingColor : selectedPiece == i ? levelUI.selectedColor : normalPieceColors[i];
            pieceButtons[i].interactable = HasMissingPiece && !BrickSolved;
            missingLabels[i].gameObject.SetActive(missing);
        }
        PuzzleText p = texts != null ? texts.puzzle : null;
        puzzleStory.text = HasMissingPiece ? (p?.storyWithPiece ?? "") : (p?.storyWithoutPiece ?? "");
        puzzleHint.text = !HasMissingPiece ? (p?.hintLocked ?? "") : selectedPiece < 0 ? (p?.hintUnlocked ?? "") : (p?.hintSelected ?? "");
        puzzleEntry.text = BrickSolved ? (p?.entrySolved ?? "") : HasMissingPiece ? (p?.entryUnlocked ?? "") : (p?.entryMissing ?? "");
    }

    protected void SavePuzzleValue(string suffix, int value)
    {
        if (!tasks.PersistenceEnabled) return;
        SaveManager.Instance.SetInt(SaveKey(suffix), value);
        SaveManager.Instance.Save();
    }

    public void ContinueChapter()
    {
        if (!BrickSolved) return;
        CloseModal(); nextLevel.UnlockAndShowNextLevel();
    }

    // ==================== UI 构建 ====================
    private void BuildUI()
    {
        levelUI = GetComponentInChildren<LevelUIView>(true);
        if (levelUI == null)
        {
            LevelUIView prefab = uiPrefab != null ? uiPrefab : Resources.Load<LevelUIView>("UI/" + (LevelId == "farming" ? "FarmingLevelUI" : "CookingLevelUI"));
            if (prefab == null) throw new System.InvalidOperationException("缺少关卡 UI 预制体，请检查 LevelBase 的 Ui Prefab。");
            levelUI = Instantiate(prefab, transform, false);
        }
        canvasRect = levelUI.GetComponent<RectTransform>();
        noticeText = levelUI.notice; puzzleEntry = levelUI.entry;
        puzzleStory = levelUI.story; puzzleHint = levelUI.hint;
        modal = levelUI.modal; puzzleContent = levelUI.puzzleContent; victoryContent = levelUI.victoryContent;
        pieceImages = levelUI.pieces; pieceButtons = levelUI.pieceButtons; missingLabels = levelUI.missingLabels;
        normalPieceColors = new Color[pieceImages.Length];
        for (int i = 0; i < pieceButtons.Length; i++)
        {
            int index = i;
            normalPieceColors[i] = pieceImages[i].color;
            pieceButtons[i].onClick.AddListener(() => SelectPiece(index));
        }
        levelUI.openPuzzle.onClick.AddListener(OpenRestoration);
        levelUI.closePuzzle.onClick.AddListener(CloseModal);
        levelUI.continueChapter.onClick.AddListener(ContinueChapter);
        if (levelUI.rewards != null)
        {
            levelUI.rewards.source = nextLevel;
            levelUI.rewards.Build(nextLevel != null ? nextLevel.RewardBrickIds : null);
        }
        BindLevelUI(levelUI.transform);
        modal.SetActive(false);
    }

    private void PreparePieces()
    {
        brickPieces = new Sprite[9];
        Rect source = restoredBrick.rect;
        for (int i = 0; i < 9; i++)
        {
            float x0 = Mathf.Floor(source.width * (i % 3) / 3), x1 = Mathf.Floor(source.width * (i % 3 + 1) / 3);
            float y0 = Mathf.Floor(source.height * (2 - i / 3) / 3), y1 = Mathf.Floor(source.height * (3 - i / 3) / 3);
            brickPieces[i] = Sprite.Create(restoredBrick.texture, new Rect(source.x + x0, source.y + y0, x1 - x0, y1 - y0), Vector2.one * 0.5f, 100);
            pieceOrder[i] = i;
        }
        do
        {
            for (int i = 8; i > 0; i--) { int j = Random.Range(0, i + 1); int value = pieceOrder[i]; pieceOrder[i] = pieceOrder[j]; pieceOrder[j] = value; }
        } while (IsArrangementCorrect());
    }

    private bool IsArrangementCorrect()
    {
        for (int i = 0; i < pieceOrder.Length; i++) if (pieceOrder[i] != i) return false;
        return true;
    }

    private void OnDestroy()
    {
        if (brickPieces != null) foreach (Sprite piece in brickPieces) if (piece != null)
        {
            if (Application.isPlaying) Destroy(piece); else DestroyImmediate(piece);
        }
    }

}
