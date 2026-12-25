using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed class ReforgeTestBench:MonoBehaviour
    {
        public GameObject panel;
        public Button launcher,close,selection,reset,prepare;
        public Button[] unlockChapters=new Button[5];
        public Button unlockAll;
        public Button[] chapters,tools;
        public string[] toolScreens={"water","cows","smoke","vase","rubbing","seats","roadclue","gods","identity","timeline","restore"};
        public Text status;
        public Toggle noSave;
        public Text noSaveDescription;
        public static bool NoSaveEnabled => SaveManager.Instance.IsTemporarySession;
        private int[] toolChapters={1,1,2,2,2,2,3,4,5,5,0};
        private static ReforgeTestBench instance;
        public static bool IsOpen=>instance!=null&&instance.panel.activeSelf;
        public static ReforgeTestBench Instance=>instance;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetStatic(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]private static void Bootstrap(){if(instance!=null)return;var prefab=Resources.Load<ReforgeTestBench>("Reforge/EditableTestBench");if(prefab!=null)Instantiate(prefab);}
        private void Awake(){if(instance!=null){Destroy(gameObject);return;}instance=this;DontDestroyOnLoad(gameObject);launcher.onClick.AddListener(Toggle);close.onClick.AddListener(()=>panel.SetActive(false));selection.onClick.AddListener(()=>Jump("Select"));for(int i=0;i<chapters.Length;i++){int id=i+1;chapters[i].onClick.AddListener(()=>Jump("Level"+id));}for(int i=0;i<tools.Length;i++){string screen=toolScreens[i];int target=toolChapters[i];tools[i].onClick.AddListener(()=>StartCoroutine(OpenTool(target,screen)));}for(int i=0;i<unlockChapters.Length;i++){int id=i+1;if(unlockChapters[i]!=null)unlockChapters[i].onClick.AddListener(()=>UnlockChapter(id));}if(unlockAll!=null)unlockAll.onClick.AddListener(UnlockAll);reset.onClick.AddListener(()=>{var game=FindObjectOfType<ReforgeGame>();if(game!=null)game.PrepareTestStage(true);panel.SetActive(false);});prepare.onClick.AddListener(()=>{var game=FindObjectOfType<ReforgeGame>();if(game!=null)game.PrepareTestStage(false);panel.SetActive(false);});if(noSave!=null){noSave.SetIsOnWithoutNotify(NoSaveEnabled);noSave.onValueChanged.AddListener(SetNoSave);}RefreshSaveMode();panel.SetActive(false);}
        private System.Collections.IEnumerator OpenTool(int chapter,string screen){var game=FindObjectOfType<ReforgeGame>();if(chapter==0&&(game==null||game.home)){status.text="先跳入一个关卡。";yield break;}panel.SetActive(false);if(game==null||game.home||game.chapter!=chapter&&chapter>0){SceneManager.LoadScene("Level"+chapter);yield return null;yield return null;game=FindObjectOfType<ReforgeGame>();}if(game!=null)game.Open(screen);}
        private void Update(){if(Input.GetKeyDown(KeyCode.F8)||Input.GetKeyDown(KeyCode.F9))Toggle();if(panel.activeSelf&&Input.GetKeyDown(KeyCode.Escape))panel.SetActive(false);}
        public void Toggle(){panel.SetActive(!panel.activeSelf);if(panel.activeSelf){var game=FindObjectOfType<ReforgeGame>();if(game!=null&&game.Walker!=null)game.Walker.touch=Vector2.zero;RefreshSaveMode();RefreshUnlocks();}}
        public void SetNoSave(bool enabled)
        {
            if (enabled == NoSaveEnabled) return;
            if (enabled)
            {
                SaveManager.Instance.BeginTemporarySession();
                if (DataSystem.instance != null) DataSystem.instance.BeginTemporarySession();
                // Only the disposable working copy is reset. Formal chapter saves stay in the snapshot.
                for (int chapter = 1; chapter <= 5; chapter++) SaveManager.Instance.DeleteKey("Reforge.v1.chapter." + chapter);
            }
            else
            {
                SaveManager.Instance.EndTemporarySession();
                if (DataSystem.instance != null) DataSystem.instance.EndTemporarySession();
            }
            RefreshSaveMode(); panel.SetActive(false); Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        private void RefreshSaveMode()
        {
            bool temporary = NoSaveEnabled;
            if (noSave != null) noSave.SetIsOnWithoutNotify(temporary);
            if (noSaveDescription != null) noSaveDescription.text = temporary
                ? "已开启：本次试玩不存档，退出即丢弃；关闭后恢复正式进度。"
                : "开启后从头试玩当前关卡，跳关、重置和奖励均不覆盖正式存档。";
            status.text = temporary ? "当前为不存档试玩，解锁也仅本次有效。F8 收起。"
                : "当前正常存档；解锁按钮会保存。F8 收起，F9 也可打开测试台。";
        }
        public void UnlockChapter(int chapter){if(DataSystem.instance==null)return;DataSystem.instance.UnlockLevel(chapter);FinishUnlock("第 "+chapter+" 关已解锁。");}
        public void UnlockAll(){if(DataSystem.instance==null)return;for(int i=1;i<=5;i++)DataSystem.instance.UnlockLevel(i);FinishUnlock("五关已全部解锁。");}
        private void FinishUnlock(string message){foreach(var item in FindObjectsOfType<LevelUnlock>(true))item.RefreshLevelState();status.text=message+(NoSaveEnabled?"仅本次试玩有效，未写入存档。":SaveManager.Instance.SaveNow()?"已保存，收藏仍需正常取得。":"存档写入失败。");RefreshUnlocks();}
        private void RefreshUnlocks(){for(int i=0;i<unlockChapters.Length;i++){var button=unlockChapters[i];if(button==null)continue;bool unlocked=DataSystem.instance!=null&&DataSystem.instance.IsLevelUnlocked(i+1);button.interactable=!unlocked;var label=button.GetComponentInChildren<Text>();if(label!=null)label.text=unlocked?"第 "+(i+1)+" 关已解锁":"解锁第 "+(i+1)+" 关";}}
        public void Jump(string scene){panel.SetActive(false);SceneManager.LoadScene(scene);}
    }
}
