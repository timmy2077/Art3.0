using System;
using System.IO;
using System.Linq;
using DustBricks.Reforge;
using UnityEditor;
using UnityEngine;

/// <summary>Explicit prefab sound bindings. Never reconstructs roads or evidence.</summary>
public static class ReforgeRoadSoundConfiguration
{
    public const string AudioFolder = "Assets/Project/Audio/ThirdJourney/";
    public static readonly string[] Locations = { "枯柳水渠", "分岔山口", "林间水磨", "沙地足迹", "双烽渡口", "驿站与客舍" };
    public static readonly string[][] Cues = {
        new[] { "sword-clash", "silver-drop", "hooves" },
        new[] { "woodwheel", "hooves", "harness-bell" },
        new string[] { null, null, null },
        new string[] { null, null, null },
        new[] { "beacon-fire", "sword-clash", null },
        new string[] { null, null, null }
    };
    public static string StagePath(int node) => "Assets/Project/Prefabs/Reforged/Parts/Level3/Routes/路口_" + node + "_" + Locations[node] + ".prefab";
    public static bool HasCue(int node, int branch) => Cues[node][branch] != null;

    [MenuItem("尘封砖语/第三关/应用路口声音配置（保留布局）")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出运行模式。");
        foreach (string name in new[] { "sword-clash", "silver-drop", "beacon-fire", "battle" }) EnsureDesignedClip(name);
        foreach (string name in Cues.SelectMany(c => c).Where(c => c != null).Concat(new[] { "battle" }).Distinct())
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + name + ".wav") == null) throw new InvalidOperationException("缺少音效：" + name);
        for (int node = 0; node < Locations.Length; node++)
        {
            string path = StagePath(node); Backup(path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var stage = root.GetComponent<ReforgeRoadStage>();
                foreach (var route in stage.routeLabels)
                {
                    if (route.ambience == null) route.ambience = route.gameObject.AddComponent<AudioSource>();
                    string cue = Cues[node][route.branch];
                    route.ambience.clip = cue == null ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + cue + ".wav");
                    route.ambience.playOnAwake = false; route.ambience.loop = true;
                    route.ambience.spatialBlend = 0; route.ambience.volume = 0;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        const string level = "Assets/Project/Prefabs/Reforged/Level3.prefab"; Backup(level);
        var gameRoot = PrefabUtility.LoadPrefabContents(level);
        try
        {
            var source = gameRoot.GetComponent<ReforgeGame>().roadJourney.ambushSound;
            if (source == null) throw new InvalidOperationException("遇袭音源丢失。");
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "battle.wav");
            source.loop = false; source.playOnAwake = false;
            PrefabUtility.SaveAsPrefabAsset(gameRoot, level);
        }
        finally { PrefabUtility.UnloadPrefabContents(gameRoot); }
        AssetDatabase.SaveAssets();
    }
    public static void ApplyAndVerify() { Apply(); ReforgeRoadLabelAudioVerification.Verify(); }
    private static void Backup(string path)
    {
        string target = "Artifacts/Reforge/BeforeRoadSoundMap/" + path;
        if (File.Exists(target)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(target)); File.Copy(path, target);
    }

    // Locally designed Foley approximations, not recordings. Kept as replaceable WAV assets.
    private const int Rate = 44100;
    private static void EnsureDesignedClip(string name)
    {
        string path = AudioFolder + name + ".wav";
        if (File.Exists(path)) return; // Preserve a designer's replacement.
        Directory.CreateDirectory(AudioFolder);
        int seed = name == "sword-clash" ? 3101 : name == "silver-drop" ? 3102 : name == "beacon-fire" ? 3103 : 3104;
        var random = new System.Random(seed);
        double duration = name == "battle" ? 5.5 : 8;
        var samples = new double[(int)(Rate * duration)];
        if (name == "sword-clash")
        {
            foreach (double start in new[] { .03, .29, 1.15, 1.44, 2.70, 3.04, 4.20, 4.58, 5.95, 6.25, 7.12 })
                Blade(samples, random, start, .65 + random.NextDouble() * .3, .86 + random.NextDouble() * .3);
        }
        else if (name == "silver-drop")
        {
            foreach (double cluster in new[] { .03, 2.85, 5.55 })
                for (int coin = 0; coin < 5; coin++)
                {
                    double start = cluster + random.NextDouble() * .44;
                    double size = .80 + random.NextDouble() * .5;
                    for (int bounce = 0; bounce < 4; bounce++)
                    {
                        double at = start + .13 * (1 - Math.Pow(.58, bounce)) / .42;
                        Metal(samples, random, at, Math.Pow(.54, bounce) * .45, size, true);
                    }
                }
        }
        else if (name == "beacon-fire")
        {
            double low = 0, body = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double n = random.NextDouble() * 2 - 1;
                low += .018 * (n - low); body += .14 * (n - body);
                double t = (double)i / Rate;
                samples[i] = (low * 2.5 + body * .23) * (.65 + .16 * Math.Sin(t * 3.1) + .1 * Math.Sin(t * 7.7));
            }
            for (int i = 0; i < 110; i++) Burst(samples, random, random.NextDouble() * duration, .006 + random.NextDouble() * .025, .10 + random.NextDouble() * .40, 1700);
        }
        else
        {
            foreach (double start in new[] { .02, .23, .59, .88, 1.10, 1.45, 1.85, 2.20, 2.46, 2.90, 3.25, 3.60, 4.0, 4.30, 4.68 })
                Blade(samples, random, start, .30 + random.NextDouble() * .4, .65 + random.NextDouble() * .6);
            for (double start = .04; start < duration - .5; start += .48 + random.NextDouble() * .2)
            {
                Burst(samples, random, start, .30, .22, 250);
                Tone(samples, start, .45, .28, 66 + random.NextDouble() * 14, 9);
            }
        }
        double peak = samples.Max(v => Math.Abs(v));
        using (var writer = new BinaryWriter(File.Create(path)))
        {
            int size = samples.Length * 2;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + size);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(size);
            for (int i = 0; i < samples.Length; i++)
            {
                double edge = Math.Min(1, Math.Min(i, samples.Length - 1 - i) / (Rate * .008));
                writer.Write((short)(samples[i] / Math.Max(.01, peak) * .86 * edge * short.MaxValue));
            }
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.PCM;
        settings.preloadAudioData = true; importer.defaultSampleSettings = settings;
        importer.userData = "Locally synthesized Foley approximation; replace Audio Clip to use recorded sound.";
        importer.SaveAndReimport();
    }
    private static void Blade(double[] s, System.Random random, double start, double gain, double pitch)
    {
        Burst(s, random, Math.Max(0, start - .025), .10, gain * .22, 2400);
        Metal(s, random, start, gain, pitch, false);
    }
    private static void Metal(double[] s, System.Random random, double start, double gain, double pitch, bool coin)
    {
        double[] modes = coin ? new[] { 2170d, 3383, 5170, 6890 } : new[] { 690d, 1138, 1987, 3296, 4810, 6290 };
        for (int k = 0; k < modes.Length; k++)
            Tone(s, start, coin ? .42 : .85, gain * .16 / (1 + k * .48), modes[k] * pitch, (coin ? 13 : 6) + k * 3);
        Burst(s, random, start, .035, gain * .36, coin ? 5500 : 3500);
    }
    private static void Tone(double[] s, double start, double duration, double gain, double hz, double decay)
    {
        int offset = (int)(start * Rate), length = (int)(duration * Rate);
        for (int i = 0; i < length && offset + i < s.Length; i++)
        {
            double t = (double)i / Rate;
            s[offset + i] += gain * Math.Sin(2 * Math.PI * hz * t) * Math.Exp(-decay * t) * Math.Min(1, t / .0015);
        }
    }
    private static void Burst(double[] s, System.Random random, double start, double duration, double gain, double cutoff)
    {
        int offset = (int)(start * Rate), length = (int)(duration * Rate); double low = 0;
        double alpha = 1 - Math.Exp(-2 * Math.PI * cutoff / Rate);
        for (int i = 0; i < length && offset + i < s.Length; i++)
        {
            low += alpha * (random.NextDouble() * 2 - 1 - low);
            double t = (double)i / Rate;
            s[offset + i] += low * gain * Math.Exp(-6 * t / duration) * Math.Min(1, t / .0008);
        }
    }
}