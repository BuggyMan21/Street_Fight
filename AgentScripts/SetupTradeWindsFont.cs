using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class SetupTradeWindsFont
{
    private const string FontPath = "Assets/GameAssets/Fonts/TradeWinds-Regular.ttf";
    private const string AssetPath = "Assets/GameAssets/Fonts/TradeWinds-Regular SDF.asset";
    private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    private const string FallbackPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static string Run()
    {
        var log = new StringBuilder();

        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (sourceFont == null)
        {
            throw new InvalidOperationException($"Source font not found at {FontPath}. Refresh AssetDatabase first.");
        }

        // Remove previous generated asset if re-running so sub-assets stay clean
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(AssetPath);
            AssetDatabase.Refresh();
        }

        // Create dynamic font asset first so we can populate the glyph atlas, then switch to Static
        const int samplingPointSize = 90;
        const int atlasPadding = 9; // 10% ratio matching LiberationSans SDF
        const int atlasWidth = 1024;
        const int atlasHeight = 1024;

        var renderMode = GlyphRenderMode.SDFAA;
        if (Enum.IsDefined(typeof(GlyphRenderMode), "SDF16"))
        {
            renderMode = (GlyphRenderMode)Enum.Parse(typeof(GlyphRenderMode), "SDF16");
        }

        var fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            samplingPointSize,
            atlasPadding,
            renderMode,
            atlasWidth,
            atlasHeight,
            AtlasPopulationMode.Dynamic,
            enableMultiAtlasSupport: false);

        if (fontAsset == null)
        {
            throw new InvalidOperationException("TMP_FontAsset.CreateFontAsset returned null.");
        }

        fontAsset.name = "TradeWinds-Regular SDF";

        // Build character set: printable ASCII (32..126) + UI punctuation/symbols used in project
        var chars = new StringBuilder();
        for (int c = 32; c <= 126; c++) chars.Append((char)c);
        chars.Append("\u2022\u2013\u2014\u2018\u2019\u201C\u201D\u2026\u00A9\u00B0\u00D7");

        // Ensure atlas texture and material are valid before saving
        AssetDatabase.CreateAsset(fontAsset, AssetPath);

        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
        {
            fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        }

        if (fontAsset.material != null)
        {
            fontAsset.material.name = fontAsset.name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        bool allAdded = fontAsset.TryAddCharacters(chars.ToString(), out string missingChars, includeFontFeatures: true);

        // Check if we fit at 90pt; if not, report clearly
        if (fontAsset.characterTable.Count == 0)
        {
            throw new InvalidOperationException("No characters were added to the TradeWinds-Regular SDF atlas.");
        }

        // Convert to Static now that required Latin + symbol glyphs are baked
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

        // Ensure scale is 1.0
        var faceInfo = fontAsset.faceInfo;
        faceInfo.scale = 1.0f;
        fontAsset.faceInfo = faceInfo;

        // Add LiberationSans SDF as fallback for any exotic glyphs
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
        if (fallback != null)
        {
            if (fontAsset.fallbackFontAssetTable == null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!fontAsset.fallbackFontAssetTable.Contains(fallback))
            {
                fontAsset.fallbackFontAssetTable.Add(fallback);
            }
        }

        // Ensure material points to atlas texture & save texture/asset
        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
        {
            var tex = fontAsset.atlasTextures[0];
            tex.Apply(false, false);
            if (fontAsset.material != null)
            {
                fontAsset.material.SetTexture(ShaderUtilities.ID_MainTex, tex);
            }
            EditorUtility.SetDirty(tex);
        }

        if (fontAsset.material != null)
        {
            EditorUtility.SetDirty(fontAsset.material);
        }
        EditorUtility.SetDirty(fontAsset);

        // Update TMP Settings default font asset
        var tmpSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        if (tmpSettings == null)
        {
            throw new InvalidOperationException($"TMP Settings not found at {TmpSettingsPath}.");
        }

        var so = new SerializedObject(tmpSettings);
        var defaultFontProp = so.FindProperty("m_defaultFontAsset");
        if (defaultFontProp == null)
        {
            throw new InvalidOperationException("Could not find m_defaultFontAsset on TMP Settings.");
        }
        defaultFontProp.objectReferenceValue = fontAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tmpSettings);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Read back values to confirm persistence
        var checkSettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        var checkSo = new SerializedObject(checkSettings);
        var checkFont = checkSo.FindProperty("m_defaultFontAsset").objectReferenceValue as TMP_FontAsset;
        var fontSo = new SerializedObject(fontAsset);
        bool clearDynamic = fontSo.FindProperty("m_ClearDynamicDataOnBuild")?.boolValue ?? false;
        var importer = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter;

        log.AppendLine($"Created: {AssetPath}");
        log.AppendLine($"RenderMode: {renderMode}");
        log.AppendLine($"SamplingPointSize: {fontAsset.faceInfo.pointSize}, AtlasPadding: {fontAsset.atlasPadding}");
        log.AppendLine($"Scale: {fontAsset.faceInfo.scale}");
        log.AppendLine($"AtlasPopulationMode: {fontAsset.atlasPopulationMode}");
        log.AppendLine($"ClearDynamicDataOnBuild: {clearDynamic}");
        log.AppendLine($"IncludeFontData: {importer?.includeFontData}");
        log.AppendLine($"AtlasTextures: {fontAsset.atlasTextures?.Length} ({fontAsset.atlasWidth}x{fontAsset.atlasHeight})");
        log.AppendLine($"CharacterCount: {fontAsset.characterTable.Count}");
        log.AppendLine($"AllRequestedAdded: {allAdded}");
        log.AppendLine($"MissingChars: '{missingChars}' (len={missingChars?.Length ?? 0})");
        log.AppendLine($"BoldStyle: {fontAsset.boldStyle}, BoldSpacing: {fontAsset.boldSpacing}");
        log.AppendLine($"FallbackCount: {fontAsset.fallbackFontAssetTable?.Count ?? 0}");
        log.AppendLine($"TMPSettings.defaultFontAsset: {(checkFont != null ? checkFont.name : "NULL")}");
        return log.ToString();
    }

    public static string SetBoldStyle(float boldStyle, float boldSpacing)
    {
        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (fontAsset == null) throw new InvalidOperationException($"Font asset not found at {AssetPath}");
        fontAsset.boldStyle = boldStyle;
        fontAsset.boldSpacing = boldSpacing;
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return $"Updated {fontAsset.name}: boldStyle={fontAsset.boldStyle}, boldSpacing={fontAsset.boldSpacing}";
    }
}
