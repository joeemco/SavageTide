using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Puts the new painters into the settings of the project. You only need this once.
public static class LooksSetup
{
    [MenuItem("SAVAGE TIDE/Set up the beautiful look")]
    public static void Menu() { Debug.Log(Go()); }

    public static string Go()
    {
        string said = "";
        Material wake = Paint("Assets/Yeti Race/Resources/Wake.mat", "Hidden/Yeti Race/Wake"), finish = Paint("Assets/Yeti Race/Materials/Finish.mat", "Hidden/Yeti Race/Finish");
        foreach (string name in new[] { "PC", "Mobile" })
        {
            string way = "Assets/Settings/" + name + "_Renderer.asset", plainWay = "Assets/Settings/" + name + "_Mirror.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(plainWay) == null) AssetDatabase.CopyAsset(way, plainWay);
            UniversalRendererData plain = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(plainWay), full = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(way);
            foreach (ScriptableRendererFeature one in plain.rendererFeatures) if (one != null) Object.DestroyImmediate(one, true);
            plain.rendererFeatures.Clear(); Map(plain);

            ScreenSpaceAmbientOcclusion corners = null; FullScreenPassRendererFeature film = null;
            foreach (ScriptableRendererFeature one in full.rendererFeatures) { if (one is ScreenSpaceAmbientOcclusion a) corners = a; if (one is FullScreenPassRendererFeature f) film = f; }
            if (corners == null) { corners = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); corners.name = "Dark corners"; AssetDatabase.AddObjectToAsset(corners, full); full.rendererFeatures.Add(corners); }
            if (film == null) { film = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); film.name = "Film"; AssetDatabase.AddObjectToAsset(film, full); full.rendererFeatures.Add(film); }
            film.passMaterial = finish; film.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing; film.fetchColorBuffer = true; film.requirements = ScriptableRenderPassInput.None;
            SerializedObject c = new SerializedObject(corners);
            void Int(string what, int number) { SerializedProperty p = c.FindProperty("m_Settings." + what); if (p != null) p.intValue = number; }
            void Float(string what, float number) { SerializedProperty p = c.FindProperty("m_Settings." + what); if (p != null) p.floatValue = number; }
            Int("Source", 0); Int("NormalSamples", 0); Int("Samples", 1); Int("BlurQuality", 1); Float("Intensity", 1.1f); Float("Radius", 0.45f); Float("DirectLightingStrength", 0.2f); Float("Falloff", 60f);
            SerializedProperty half = c.FindProperty("m_Settings.Downsample"); if (half != null) half.boolValue = true;
            c.ApplyModifiedPropertiesWithoutUndo();
            corners.SetActive(true); film.SetActive(true);
            EditorUtility.SetDirty(corners); EditorUtility.SetDirty(film); Map(full);

            SerializedObject asset = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/" + name + "_RPAsset.asset"));
            SerializedProperty list = asset.FindProperty("m_RendererDataList");
            list.arraySize = 2; list.GetArrayElementAtIndex(1).objectReferenceValue = plain;
            asset.FindProperty("m_SoftShadowsSupported").boolValue = true;
            asset.ApplyModifiedPropertiesWithoutUndo();
            said += name + ": " + full.rendererFeatures.Count + " features, " + list.arraySize + " painters. ";
        }
        AssetDatabase.SaveAssets();
        return said;
    }

    static Material Paint(string way, string shader)
    {
        Material one = AssetDatabase.LoadAssetAtPath<Material>(way);
        if (one == null) { one = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(one, way); }
        return one;
    }

    // Unity keeps a second list with the numbers of all the features.
    static void Map(UniversalRendererData data)
    {
        SerializedObject so = new SerializedObject(data);
        SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
        map.arraySize = data.rendererFeatures.Count;
        for (int i = 0; i < data.rendererFeatures.Count; i++) { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out string _, out long id); map.GetArrayElementAtIndex(i).longValue = id; }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
    }
}
