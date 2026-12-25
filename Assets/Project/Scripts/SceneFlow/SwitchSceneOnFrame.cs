using UnityEngine;
using UnityEngine.SceneManagement;

public class SwitchSceneOnFrame : MonoBehaviour
{
    public string targetSceneName;

    // 返回按钮的独立 Canvas、排序和 GraphicRaycaster 已保存在场景/预制体中。

    public void OnAnimationFrame()
    {
        // 选关场景中的返回按钮：有关卡副本时先退出关卡，不跳主页。
        var level = FindObjectOfType<LevelBase>();
        if (level != null && targetSceneName == "Index")
        {
            var pages = FindObjectOfType<UIPageSwitch>(true);
            level.CloseModal();
            if (pages == null) { SceneManager.LoadScene("Select"); return; }
            var group = pages.GetComponentInParent<CanvasGroup>(true);
            for (Transform parent = pages.transform; parent != null; parent = parent.parent)
                parent.gameObject.SetActive(true);
            if (group != null) { group.alpha = 1; group.interactable = true; group.blocksRaycasts = true; }
            level.gameObject.SetActive(false);
            Destroy(level.gameObject);
            bool audioRestored = false;
            foreach (var listener in FindObjectsOfType<AudioListener>())
            {
                listener.enabled = !audioRestored;
                audioRestored = true;
            }
            return;
        }
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("Target scene name is empty!");
            return;
        }

        if (gameObject.scene.name == "Start" && targetSceneName == "Index") IndexPrologue.Request();
        SceneManager.LoadScene(targetSceneName);
    }
}
