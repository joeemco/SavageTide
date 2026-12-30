using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// This makes the phone game! In Unity's menu at the top:  SAVAGE TIDE > Make the phone game
// It works for a while, and then the file is in the folder "Phone game".
public static class PhoneBuilder
{
    public const string PhoneName = "SAVAGE TIDE";      // the name under the icon on your phone
    const string Id = "com.abominablewaves.race";       // never change this! Then the new game goes over the old one, and you keep your medals
    const string Icon = "Assets/Yeti Race/Pictures/App Icon.png";

    [MenuItem("SAVAGE TIDE/Make the phone game")]
    public static void Make() { Debug.Log("PHONE GAME " + Build()); }

    // We never change "Company Name" and "Product Name": your saved game is hidden behind these two names.
    public static void Settings()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Id);

        // Always hold the phone sideways.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        Texture2D picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
        if (picture != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { picture }, IconKind.Any);
#if UNITY_ANDROID
        // New phones cut the cover in their own shape: a circle, or a square with round corners.
        // So we give them two pictures: the sea at the back, and Lofi on his bike in front of it.
        Texture2D back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Yeti Race/Pictures/Icon Back.png"), front = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Yeti Race/Pictures/Icon Lofi.png");
        if (back != null && front != null)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon icon in icons) icon.SetTextures(back, front, front);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, icons);
        }
#endif

        PlayerSettings.Android.forceInternetPermission = true; // or the phones may not talk to each other. It uses no data!
        PlayerSettings.Android.optimizedFramePacing = true; // every picture stays on the screen for the same time: smooth!
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; // the kind of picture a phone reads fast
        EditorUserBuildSettings.buildAppBundle = false; // an APK: a file you can put on your phone yourself
        AssetDatabase.SaveAssets();
    }

    public static string Build()
    {
        Settings();
        Directory.CreateDirectory("Phone game");
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Yeti Race/Scenes/Menu.unity", "Assets/Yeti Race/Scenes/Race.unity", "Assets/Yeti Race/Scenes/Medals.unity" },
            locationPathName = "Phone game/SAVAGE TIDE.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildSummary end = BuildPipeline.BuildPlayer(options).summary;
        return end.result + ": " + end.totalSize / 1024 / 1024 + " MB, " + end.totalErrors + " errors, " + (int)end.totalTime.TotalMinutes + " minutes";
    }
}

#if UNITY_ANDROID
// Unity would write "My project" under the icon. Here we write the real name of your game.
public class PhoneNameWriter : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 0; } }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        // Playing with friends over a hotspot: Android wants us to ask for these.
        string paper = Path.Combine(path, "src", "main", "AndroidManifest.xml"), text = File.ReadAllText(paper);
        foreach (string want in new[] { "INTERNET", "ACCESS_NETWORK_STATE", "ACCESS_WIFI_STATE" })
            if (!text.Contains("android.permission." + want + "\"")) text = text.Replace("<application", "<uses-permission android:name=\"android.permission." + want + "\" />\n  <application");
        File.WriteAllText(paper, text);

        string resources = Path.Combine(path, "..", "launcher", "src", "main", "res");
        foreach (string file in Directory.GetFiles(resources, "strings.xml", SearchOption.AllDirectories))
        {
            string words = File.ReadAllText(file);
            words = System.Text.RegularExpressions.Regex.Replace(words, "(<string name=\"app_name\">)[^<]*(</string>)", "${1}" + PhoneBuilder.PhoneName + "${2}");
            File.WriteAllText(file, words);
        }
    }
}
#endif
