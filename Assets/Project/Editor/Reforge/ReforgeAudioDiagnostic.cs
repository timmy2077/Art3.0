using System;
using System.IO;
using System.Linq;
using System.Text;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;

/// <summary>Read-only audio diagnostics. Does not change settings, playback, or saves.</summary>
[InitializeOnLoad]
public static class ReforgeAudioDiagnostic
{
    static ReforgeAudioDiagnostic(){EditorApplication.delayCall+=Write;}
    [MenuItem("尘封砖语/诊断/导出当前声音状态（只读）")]
    public static void Write()
    {
        if(Application.isBatchMode||EditorApplication.isCompiling)return;
        var text=new StringBuilder();text.AppendLine("time="+DateTime.Now.ToString("s"));text.AppendLine("playing="+EditorApplication.isPlaying+" editorMuted="+EditorUtility.audioMasterMute+" listenerPaused="+AudioListener.pause+" listenerVolume="+AudioListener.volume+" outputHz="+AudioSettings.outputSampleRate);
        var data=DataSystem.instance;if(data!=null)text.AppendLine("settings master="+data.GetSettingsVolume()+" music="+data.GetSettingsMusic()+" musicVolume="+data.GetSettingsMusicVolume()+" sfx="+data.GetSettingsSFX()+" sfxVolume="+data.GetSettingsSoundVolume());
        foreach(var listener in UnityEngine.Object.FindObjectsOfType<AudioListener>(true))text.AppendLine("listener="+listener.name+" enabled="+listener.enabled+" active="+listener.gameObject.activeInHierarchy);
        var game=UnityEngine.Object.FindObjectsOfType<ReforgeGame>().FirstOrDefault(g=>g.chapter==3&&g.State!=null);
        if(game!=null&&game.roadJourney!=null){var journey=game.roadJourney;text.AppendLine("junction="+journey.CurrentStage+" player="+game.Walker.Position+" travelling="+journey.travelling+" blocked="+game.Walker.blocked+" guideOpen="+journey.FieldGuideOpen);if(journey.Current!=null&&journey.Current.routeLabels!=null)foreach(var route in journey.Current.routeLabels)text.AppendLine("route="+route.branch+" labelDistance="+route.LabelDistance(game.Walker.Position).ToString("F1")+" sharedRadius="+route.revealRadius);}
        foreach(var source in UnityEngine.Object.FindObjectsOfType<AudioSource>(true))if(source.gameObject.activeInHierarchy)text.AppendLine("source="+source.name+" clip="+(source.clip!=null?source.clip.name:"none")+" load="+(source.clip!=null?source.clip.loadState.ToString():"none")+" playing="+source.isPlaying+" mute="+source.mute+" volume="+source.volume.ToString("F3")+" spatial="+source.spatialBlend);
        Directory.CreateDirectory("Artifacts/Reforge/AudioDiagnostic");File.WriteAllText("Artifacts/Reforge/AudioDiagnostic/current-editor.txt",text.ToString());
    }
}
