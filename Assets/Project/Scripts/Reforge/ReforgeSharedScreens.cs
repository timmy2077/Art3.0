using System;
using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    public sealed partial class ReforgeGame
    {
        private ReforgeUIContent uiContent;
        private ReforgeSharedUI sharedUI;
        public ReforgeUIContent UIContent
        {
            get
            {
                if(uiContent==null)uiContent=Resources.Load<ReforgeUIContent>("Reforge/UIContent");
                if(uiContent==null)throw new InvalidOperationException("请先迁移通用界面与内容数据。");
                return uiContent;
            }
        }
        private ReforgeUIContent.Chapter ChapterContent => UIContent.chapters[chapter-1];
        private ReforgeSharedUI SharedLibrary
        {
            get
            {
                if (sharedUI == null) sharedUI = Resources.Load<ReforgeSharedUI>("Reforge/SharedUI");
                if (sharedUI == null) throw new InvalidOperationException("缺少通用界面模板。");
                return sharedUI;
            }
        }

        private Transform SharedOverlay(string name)
        {
            var template = name == "settings" && !home && !menu ? SharedLibrary.chapterSettings : SharedLibrary.Find(name);
            var instance = Instantiate(template, DesignRoot, false);
            instance.name="界面_"+name+"_0";
            return instance.transform;
        }

        private bool settingsBound;
        private void BindChapterSettings()
        {
            var panel = overlay.Find("Panel");
            if (!settingsBound)
            {
                panel.Find("CloseSettingsButton").GetComponent<Button>().onClick.AddListener(Close);
                panel.Find("ReturnToPaintingButton").GetComponent<Button>().onClick.AddListener(Close);
                panel.Find("LeavePaintingButton").GetComponent<Button>().onClick.AddListener(() => LoadScene("Select"));
                settingsBound = true;
            }
            var music = panel.Find("MusicVolumeSlider").GetComponent<Slider>();
            var sound = panel.Find("SoundVolumeSlider").GetComponent<Slider>();
            var data = DataSystem.instance;
            if (data == null) return;
            music.SetValueWithoutNotify(data.GetSettingsMusicVolume());
            sound.SetValueWithoutNotify(data.GetSettingsSoundVolume());
            music.onValueChanged.RemoveAllListeners();
            sound.onValueChanged.RemoveAllListeners();
            music.onValueChanged.AddListener(data.SaveSettingsMusicVolume);
            sound.onValueChanged.AddListener(data.SaveSettingsSoundVolume);
        }

        private void ShowChapterHint(string message)
        {
            var title = overlay.Find("近景标题").GetComponent<Text>();
            title.text = "提示  " + (hintLevel + 1) + " / 3";
            var description = content.Find("地图说明").GetComponent<Text>();
            description.text = message;
            var next = content.Find("NextHint");
            if (next == null)
            {
                next = Instantiate(overlay.Find("CloseOverlay"), content, false);
                next.name = "NextHint";
                next.GetComponent<ReforgeViewNode>().binding = "NextHint#0";
                var rect = (RectTransform)next;
                rect.anchoredPosition = new Vector2(1290, -665);
                rect.sizeDelta = new Vector2(410, 65);
                var label = next.Find("Label").GetComponent<Text>();
                label.rectTransform.sizeDelta = new Vector2(390, 65);
                next.GetComponent<Button>().onClick.RemoveAllListeners();
                next.GetComponent<Button>().onClick.AddListener(() =>
                {
                    hintLevel = (hintLevel + 1) % 3;
                    RenderOverlay();
                });
            }
            next.gameObject.SetActive(true);
            next.Find("Label").gameObject.SetActive(true);
            next.Find("Label").GetComponent<Text>().text = hintLevel < 2 ? "再给一点提示" : "回到第一层提示";
            var picture = content.Find("可编辑全景图").GetComponent<Image>();
            picture.gameObject.SetActive(true);
            picture.sprite = art.backgrounds[chapter - 1];
        }

        internal Button CreateInvestigationLabel(Transform parent, string title, Action action)
        {
            var label = Instantiate(SharedLibrary.investigationLabel, parent, false);
            label.name = "调查标记";
            var marker = label.GetComponent<ReforgeViewNode>();
            marker.binding = "调查标记#0";
            var button = label.GetComponent<Button>();
            button.onClick.AddListener(() => action());
            button.GetComponentInChildren<Text>(true).text = title;
            return button;
        }
    }
}
