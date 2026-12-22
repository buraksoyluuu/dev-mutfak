using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace DevMutfak.EditorTools
{
    /// <summary>
    /// Proje ayarlarını koddan uygular ve APK / AAB / Xcode projesi üretir. CI (GameCI buildMethod) ve menü aynı yolu kullanır.
    /// Ad ve paket kimliği Burak'ın kararı (22.12.2026). DM_NAME, DM_BUNDLE_ID, DM_ANDROID_PACKAGE (CI değişkenleri) varsayılanı ezer.
    /// </summary>
    public static class BuildScript
    {
        private const string ScenePath = "Assets/DevMutfak/Scenes/Main.unity", IdFile = "ProjectSettings/dm_ids.txt";
        /// <summary>Önce ortam değişkeni, sonra CI'nin yazdığı KEY=değer dosyası (GameCI ortamı kapsayıcıya taşımaz), sonra varsayılan.</summary>
        private static string Env(string k, string d)
        {
            var v = Environment.GetEnvironmentVariable(k); if (!string.IsNullOrEmpty(v)) return v;
            if (File.Exists(IdFile)) foreach (var l in File.ReadAllLines(IdFile)) { int i = l.IndexOf('='); if (i > 0 && l.Substring(0, i) == k && l.Substring(i + 1).Trim().Length > 0) return l.Substring(i + 1).Trim(); }
            return d;
        }

        [MenuItem("Dev Mutfak/Proje ayarlarını uygula")]
        public static void Configure()
        {
            PlayerSettings.companyName = "Burak Soylu"; PlayerSettings.productName = Env("DM_NAME", "Giant Juice");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Env("DM_ANDROID_PACKAGE", "com.kilimgames.devmutfak")); PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Env("DM_BUNDLE_ID", "com.kilimgames.devmutfak"));
            PlayerSettings.bundleVersion = Env("DM_VERSION", "0.1.0"); int build = int.TryParse(Env("DM_BUILD", "1"), out var b) ? b : 1; PlayerSettings.Android.bundleVersionCode = build; PlayerSettings.iOS.buildNumber = build.ToString();
            PlayerSettings.SplashScreen.show = false; PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.statusBarHidden = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly; PlayerSettings.iOS.appleEnableAutomaticSigning = true; PlayerSettings.iOS.appleDeveloperTeamID = Env("APPLE_TEAM_ID", "3UTU4G8NGA");
            Icons(); LegacyInput(); Scene(); AssetDatabase.SaveAssets(); Debug.Log("[DM] Proje ayarları uygulandı");
        }
        /// <summary>Uygulama ikonu (Tools/Icon/icon.py çizer). iOS 1024 px kare ikon ister, yoksa TestFlight yüklemesi reddedilir; Android'de ayrıca uyarlanabilir ikon.</summary>
        private static void Icons()
        {
            var icon = Icon("icon"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#if UNITY_ANDROID
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive; var set = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind); var bg = Icon("icon_bg"); var fg = Icon("icon_fg");
            foreach (var i in set) i.SetTextures(bg, fg); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, set);
#endif
        }
        private static Texture2D Icon(string n)
        {
            var path = "Assets/DevMutfak/Icon/" + n + ".png"; AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter t) { t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 1024; t.alphaIsTransparency = n == "icon_fg"; t.SaveAndReimport(); }
            var x = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (x == null) throw new Exception("İkon yok: " + path); return x;
        }
        /// <summary>Oyun Input.touches kullanıyor: eski giriş sistemi açık kalmalı (0).</summary>
        private static void LegacyInput()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(); if (ps == null) return; var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler"); if (p == null || p.intValue == 0) return; p.intValue = 0; so.ApplyModifiedProperties();
        }
        /// <summary>Boş sahne yeter: App kendini kurar. Kamera ve ışık sahnede durur ki gölge derlemeleri ayıklanmasın.</summary>
        private static void Scene()
        {
            if (!File.Exists(ScenePath)) { Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)); var s = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single); EditorSceneManager.SaveScene(s, ScenePath); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Dev Mutfak/Android APK")] public static void Apk() { EditorUserBuildSettings.buildAppBundle = false; Build(BuildTarget.Android, "build/Android/DevMutfak.apk"); }
        [MenuItem("Dev Mutfak/iOS (Xcode projesi)")] public static void Ios() => Build(BuildTarget.iOS, "build/iOS/DevMutfak");

        /// <summary>CI giriş noktası (GameCI argümanları).</summary>
        public static void BuildFromCommandLine()
        {
            var a = Environment.GetCommandLineArgs(); string Arg(string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            var target = Arg("-buildTarget") ?? "Android"; var output = Arg("-customBuildPath"); if (target.ToLowerInvariant() == "ios") { Build(BuildTarget.iOS, output ?? "build/iOS/DevMutfak"); return; }
            bool aab = Arg("-androidExportType") == "androidAppBundle" || (output != null && output.EndsWith(".aab")); EditorUserBuildSettings.buildAppBundle = aab; var ks = Arg("-androidKeystoreName");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks) && !string.IsNullOrEmpty(Arg("-androidKeystorePass"))) { PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Path.GetFullPath(ks); PlayerSettings.Android.keystorePass = Arg("-androidKeystorePass"); PlayerSettings.Android.keyaliasName = Arg("-androidKeyaliasName"); PlayerSettings.Android.keyaliasPass = Arg("-androidKeyaliasPass"); }
            else if (aab) throw new Exception("AAB için ANDROID_SIGNING gerekli");
            Build(BuildTarget.Android, output ?? (aab ? "build/Android/DevMutfak.aab" : "build/Android/DevMutfak.apk"), int.TryParse(Arg("-androidVersionCode"), out var c) ? c : 0);
        }
        private static void Build(BuildTarget t, string path, int code = 0)
        {
            Configure(); if (code > 0) PlayerSettings.Android.bundleVersionCode = code; if (t == BuildTarget.Android && !EditorUserBuildSettings.buildAppBundle) PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64; // test APK'sı emülatörde de açılsın
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = t, options = BuildOptions.None });
            Debug.Log($"[DM] {t}: {r.summary.result}, {r.summary.totalSize / 1048576} MB → {path}"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
#if UNITY_IOS
        [PostProcessBuild(100)]
        public static void OnPostprocess(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return; var f = Path.Combine(path, "Info.plist"); var p = new PlistDocument(); p.ReadFromFile(f); p.root.SetBoolean("ITSAppUsesNonExemptEncryption", false); p.root.SetString("CFBundleDevelopmentRegion", "en"); var l = p.root.CreateArray("CFBundleLocalizations"); foreach (var x in new[] { "en", "tr" }) l.AddString(x); p.WriteToFile(f);
        }
#endif
    }
}
