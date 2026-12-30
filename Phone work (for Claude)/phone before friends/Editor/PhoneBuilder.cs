using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// This makes the phone game! In Unity's menu at the top:  ABOMINABLE WAVES > Make the phone game
// It works for a while, and then the file is in the folder "Phone game".
public static class PhoneBuilder
{
    public const string PhoneName = "ABOMINABLE WAVES";      // the name under the icon on your phone
    const string Id = "com.abominablewaves.race";       // every app in the world needs its own name like this
    const string Icon = "Assets/Yeti Race/Pictures/App Icon.png";

    [MenuItem("ABOMINABLE WAVES/Make the phone game")]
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
            locationPathName = "Phone game/ABOMINABLE WAVES.apk",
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
