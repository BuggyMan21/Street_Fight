using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SetupAssets
{
    public static string RunAll()
    {
        ImportTmpEssentials();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        int slicedCount = 0;
        slicedCount += ConfigureBackgrounds();
        slicedCount += ConfigureSingleSprites();
        slicedCount += SliceAllFighters();
        slicedCount += SliceAtlasFromManifest(
            "Assets/GameAssets/UI/fighting/fighting-ui-atlas-transparent.png",
            "Assets/GameAssets/UI/fighting/fighting-ui-atlas-transparent.manifest.json",
            100f
        );
        slicedCount += SliceAtlasFromManifest(
            "Assets/GameAssets/Stages/rooftop-twilight/props-atlas-transparent.png",
            "Assets/GameAssets/Stages/rooftop-twilight/props-atlas-transparent.manifest.json",
            100f
        );

        GenerateAllAudio();
        CreateWhiteSquareTexture();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        PopulateRegistry();
        AssetDatabase.SaveAssets();

        return $"SetupAssets complete. Sliced/configured {slicedCount} sprite assets + generated WAV audio + built GameAssetRegistry.";
    }

    static void CreateWhiteSquareTexture()
    {
        string path = "Assets/GameAssets/UI/white_square.png";
        if (File.Exists(path)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var px = new Color[64];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
        }
    }

    static void PopulateRegistry()
    {
        const string regPath = "Assets/GameAssets/GameAssetRegistry.asset";
        var reg = AssetDatabase.LoadAssetAtPath<VibeFighter.GameAssetRegistry>(regPath);
        if (reg == null)
        {
            reg = ScriptableObject.CreateInstance<VibeFighter.GameAssetRegistry>();
            AssetDatabase.CreateAsset(reg, regPath);
        }

        reg.fighters.Clear();
        string[] fighterIds = { "red-brawler", "green-boxer", "jiujitsu-fighter", "dragon-striker", "retsu", "psylocke", "crane-monk", "crimson-striker" };
        foreach (var fid in fighterIds)
        {
            var bundle = new VibeFighter.GameAssetRegistry.FighterSpriteBundle
            {
                fighterId = fid,
                portrait = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/GameAssets/Fighters/{fid}/portrait.png"),
                anchor = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/GameAssets/Fighters/{fid}/anchor-w.png")
            };

            string dir = $"Assets/GameAssets/Fighters/{fid}";
            foreach (var filePath in Directory.GetFiles(dir, "*.png"))
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);
                if (fileName == "portrait" || fileName == "anchor-w") continue;
                string assetPath = filePath.Replace('\\', '/');
                var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
                var sprites = new List<Sprite>();
                foreach (var o in objs)
                {
                    if (o is Sprite sp) sprites.Add(sp);
                }
                sprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                bundle.actions.Add(new VibeFighter.GameAssetRegistry.ActionSpriteSet
                {
                    action = fileName,
                    frames = sprites.ToArray()
                });
            }
            reg.fighters.Add(bundle);
        }

        reg.rooftopTwilightBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameAssets/Backgrounds/rooftop-twilight-stage.png");
        reg.rooftopSunsetBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameAssets/Backgrounds/rooftop-sunset-stage.png");
        reg.mode1v1Card = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameAssets/UI/mode-cards/mode-1v1-card.png");
        reg.mode1vCpuCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameAssets/UI/mode-cards/mode-1vcpu-card.png");
        reg.whiteSquareSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/GameAssets/UI/white_square.png");

        reg.stageProps.Clear();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Stages/rooftop-twilight/props-atlas-transparent.png"))
        {
            if (o is Sprite sp) reg.stageProps.Add(new VibeFighter.GameAssetRegistry.NamedSprite { name = sp.name, sprite = sp });
        }

        reg.uiSprites.Clear();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/UI/fighting/fighting-ui-atlas-transparent.png"))
        {
            if (o is Sprite sp) reg.uiSprites.Add(new VibeFighter.GameAssetRegistry.NamedSprite { name = sp.name, sprite = sp });
        }

        reg.uiConfirmOriginal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/sfx/ui-confirm.mp3");
        reg.uiClick = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_ui_click.wav");
        reg.jump = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_jump.wav");
        reg.lightSwing = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_light_swing.wav");
        reg.heavySwing = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_heavy_swing.wav");
        reg.hitLight = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_hit_light.wav");
        reg.hitHeavy = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_hit_heavy.wav");
        reg.block = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_block.wav");
        reg.specialCharge = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_special_charge.wav");
        reg.ko = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_ko.wav");
        reg.roundStart = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_round_start.wav");
        reg.victory = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/sfx_victory.wav");
        reg.bgmRooftop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Audio/Generated/bgm_rooftop.wav");

        EditorUtility.SetDirty(reg);
    }

    static void ImportTmpEssentials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.Log("[SetupAssets] Imported TMP Essential Resources.");
        }
    }

    static int ConfigureBackgrounds()
    {
        string[] paths =
        {
            "Assets/GameAssets/Backgrounds/rooftop-twilight-stage.png",
            "Assets/GameAssets/Backgrounds/rooftop-sunset-stage.png"
        };
        int count = 0;
        foreach (var path in paths)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            count++;
        }
        return count;
    }

    static int ConfigureSingleSprites()
    {
        var paths = new List<string>
        {
            "Assets/GameAssets/UI/mode-cards/mode-1v1-card.png",
            "Assets/GameAssets/UI/mode-cards/mode-1vcpu-card.png"
        };
        string[] fighters = { "red-brawler", "green-boxer", "jiujitsu-fighter", "dragon-striker", "retsu", "psylocke", "crane-monk", "crimson-striker" };
        foreach (var f in fighters)
        {
            string portraitPath = $"Assets/GameAssets/Fighters/{f}/portrait.png";
            if (File.Exists(portraitPath)) paths.Add(portraitPath);
            string anchorPath = $"Assets/GameAssets/Fighters/{f}/anchor-w.png";
            if (File.Exists(anchorPath)) paths.Add(anchorPath);
        }

        int count = 0;
        foreach (var path in paths)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            count++;
        }
        return count;
    }

    static int SliceAllFighters()
    {
        var common = new (string file, string action, int frames)[]
        {
            ("idle.png", "idle", 12),
            ("walk-forward.png", "walk-forward", 8),
            ("walk-backward.png", "walk-backward", 8),
            ("crouch.png", "crouch", 5),
            ("jump.png", "jump", 8),
            ("block-high.png", "block-high", 4),
            ("block-low.png", "block-low", 4),
            ("hit-high.png", "hit-high", 6),
            ("light-punch.png", "light-punch", 6),
            ("knockdown.png", "knockdown", 10)
        };

        var perFighter = new Dictionary<string, (string file, string action, int frames)[]>
        {
            ["red-brawler"] = new[]
            {
                ("heavy-kick.png", "heavy-kick", 10),
                ("special-charge.png", "special-charge", 5),
                ("special.png", "special", 12)
            },
            ["green-boxer"] = new[]
            {
                ("heavy-punch.png", "heavy-punch", 8)
            },
            ["jiujitsu-fighter"] = new[]
            {
                ("heavy-kick.png", "heavy-kick", 10),
                ("special-charge.png", "special-charge", 5),
                ("special.png", "special", 12)
            }
        };

        var classicFighters = new Dictionary<string, (string file, string action, int frames)[]>
        {
            ["dragon-striker"] = new[]
            {
                ("idle.png", "idle", 4), ("walk-forward.png", "walk-forward", 4), ("walk-backward.png", "walk-backward", 4),
                ("crouch.png", "crouch", 2), ("jump.png", "jump", 4), ("block-high.png", "block-high", 2),
                ("block-low.png", "block-low", 2), ("hit-high.png", "hit-high", 2), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 5), ("special-charge.png", "special-charge", 3), ("special.png", "special", 9),
                ("knockdown.png", "knockdown", 4)
            },
            ["retsu"] = new[]
            {
                ("idle.png", "idle", 6), ("walk-forward.png", "walk-forward", 4), ("walk-backward.png", "walk-backward", 4),
                ("crouch.png", "crouch", 2), ("jump.png", "jump", 4), ("block-high.png", "block-high", 3),
                ("block-low.png", "block-low", 2), ("hit-high.png", "hit-high", 2), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 5), ("special-charge.png", "special-charge", 3), ("special.png", "special", 7),
                ("knockdown.png", "knockdown", 4)
            },
            ["psylocke"] = new[]
            {
                ("idle.png", "idle", 4), ("walk-forward.png", "walk-forward", 6), ("walk-backward.png", "walk-backward", 6),
                ("crouch.png", "crouch", 2), ("jump.png", "jump", 5), ("block-high.png", "block-high", 2),
                ("block-low.png", "block-low", 2), ("hit-high.png", "hit-high", 3), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 5), ("special-charge.png", "special-charge", 3), ("special.png", "special", 8),
                ("knockdown.png", "knockdown", 4)
            },
            ["crane-monk"] = new[]
            {
                ("idle.png", "idle", 4), ("walk-forward.png", "walk-forward", 5), ("walk-backward.png", "walk-backward", 5),
                ("crouch.png", "crouch", 2), ("jump.png", "jump", 4), ("block-high.png", "block-high", 2),
                ("block-low.png", "block-low", 2), ("hit-high.png", "hit-high", 2), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 5), ("special-charge.png", "special-charge", 4), ("special.png", "special", 8),
                ("knockdown.png", "knockdown", 3)
            },
            ["crimson-striker"] = new[]
            {
                ("idle.png", "idle", 8), ("walk-forward.png", "walk-forward", 6), ("walk-backward.png", "walk-backward", 6),
                ("crouch.png", "crouch", 2), ("jump.png", "jump", 4), ("block-high.png", "block-high", 2),
                ("block-low.png", "block-low", 2), ("hit-high.png", "hit-high", 3), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 5), ("special-charge.png", "special-charge", 3), ("special.png", "special", 8),
                ("knockdown.png", "knockdown", 4)
            }
        };

        int count = 0;
        foreach (var kv in perFighter)
        {
            string fighterId = kv.Key;
            var list = new List<(string file, string action, int frames)>(common);
            list.AddRange(kv.Value);

            foreach (var item in list)
            {
                string path = $"Assets/GameAssets/Fighters/{fighterId}/{item.file}";
                if (SliceGridSheet(path, $"{fighterId}_{item.action}", 256, 256, item.frames, new Vector2(0.5f, 1f / 256f), FilterMode.Bilinear))
                {
                    count++;
                }
            }
        }
        foreach (var kv in classicFighters)
        {
            string fighterId = kv.Key;
            var filter = (fighterId == "crane-monk" || fighterId == "crimson-striker")
                ? FilterMode.Point
                : FilterMode.Bilinear;
            foreach (var item in kv.Value)
            {
                string path = $"Assets/GameAssets/Fighters/{fighterId}/{item.file}";
                if (SliceGridSheet(path, $"{fighterId}_{item.action}", 256, 256, item.frames, new Vector2(0.5f, 1f / 256f), filter))
                {
                    count++;
                }
            }
        }
        return count;
    }

    static bool SliceGridSheet(string assetPath, string prefix, int cellW, int cellH, int frameCount, Vector2 pivot, FilterMode filterMode = FilterMode.Bilinear)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[SetupAssets] Missing TextureImporter at {assetPath}");
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.filterMode = filterMode;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        var capProvider = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (capProvider == null)
            throw new Exception($"ISpriteFrameEditCapability not supported on {assetPath}");

        var cap = capProvider.GetEditCapability();
        if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !cap.HasCapability(EEditCapability.EditSpriteRect) ||
            !cap.HasCapability(EEditCapability.EditPivot) ||
            !cap.HasCapability(EEditCapability.EditSpriteName))
        {
            throw new Exception($"Required sprite edit capabilities missing on {assetPath}");
        }

        var texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
        texProvider.GetTextureActualWidthAndHeight(out int texW, out int texH);

        int cols = Math.Max(1, texW / cellW);
        var rects = new List<SpriteRect>(frameCount);
        var pairs = new List<SpriteNameFileIdPair>(frameCount);

        for (int i = 0; i < frameCount; i++)
        {
            int col = i % cols;
            int rowFromTop = i / cols;
            int x = col * cellW;
            int y = texH - (rowFromTop + 1) * cellH;

            var guid = GUID.Generate();
            string name = $"{prefix}_{i:D2}";
            rects.Add(new SpriteRect
            {
                name = name,
                spriteID = guid,
                rect = new Rect(x, y, cellW, cellH),
                pivot = pivot,
                alignment = SpriteAlignment.Custom
            });
            pairs.Add(new SpriteNameFileIdPair(name, guid));
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdProvider.SetNameFileIdPairs(pairs);
        dataProvider.Apply();
        importer.SaveAndReimport();
        return true;
    }

    static int SliceAtlasFromManifest(string pngAssetPath, string manifestAssetPath, float ppu)
    {
        var importer = AssetImporter.GetAtPath(pngAssetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[SetupAssets] Missing atlas TextureImporter at {pngAssetPath}");
            return 0;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        var capProvider = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (capProvider == null)
            throw new Exception($"ISpriteFrameEditCapability not supported on {pngAssetPath}");

        var cap = capProvider.GetEditCapability();
        if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !cap.HasCapability(EEditCapability.EditSpriteRect) ||
            !cap.HasCapability(EEditCapability.EditPivot) ||
            !cap.HasCapability(EEditCapability.EditBorder) ||
            !cap.HasCapability(EEditCapability.EditSpriteName))
        {
            throw new Exception($"Required sprite edit capabilities missing on {pngAssetPath}");
        }

        var texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
        texProvider.GetTextureActualWidthAndHeight(out int texW, out int texH);

        string jsonText = File.ReadAllText(manifestAssetPath);
        var root = JObject.Parse(jsonText);
        var frames = (JArray)root["frames"];

        var rects = new List<SpriteRect>(frames.Count);
        var pairs = new List<SpriteNameFileIdPair>(frames.Count);

        foreach (JObject f in frames)
        {
            string name = f.Value<string>("name");
            var b = (JObject)f["bounds"];
            float x = b.Value<float>("x");
            float yTop = b.Value<float>("y");
            float w = b.Value<float>("width");
            float h = b.Value<float>("height");
            float yBottom = texH - (yTop + h);

            Vector2 pivot = new Vector2(0.5f, 0.5f);
            if (f["anchor"] is JObject anchor)
            {
                pivot = new Vector2(anchor.Value<float>("x"), 1f - anchor.Value<float>("y"));
            }

            Vector4 border = Vector4.zero;
            if (f["nineSlice"] is JObject ns)
            {
                // Unity SpriteRect.border = (left, bottom, right, top)
                border = new Vector4(
                    ns.Value<float>("left"),
                    ns.Value<float>("bottom"),
                    ns.Value<float>("right"),
                    ns.Value<float>("top")
                );
            }

            var guid = GUID.Generate();
            rects.Add(new SpriteRect
            {
                name = name,
                spriteID = guid,
                rect = new Rect(x, yBottom, w, h),
                pivot = pivot,
                alignment = SpriteAlignment.Custom,
                border = border
            });
            pairs.Add(new SpriteNameFileIdPair(name, guid));
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdProvider.SetNameFileIdPairs(pairs);
        dataProvider.Apply();
        importer.SaveAndReimport();
        return 1;
    }

    static void GenerateAllAudio()
    {
        string outDir = "Assets/GameAssets/Audio/Generated";
        Directory.CreateDirectory(outDir);

        const int sr = 44100;

        // 1. UI Click: 20 ms crisp filtered click
        WriteWav(Path.Combine(outDir, "sfx_ui_click.wav"), sr, SynthSamples(sr, 0.025f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.002f, 0.015f);
            float n = (float)(NextRand() * 2.0 - 1.0);
            float tone = Mathf.Sin(2f * Mathf.PI * 1200f * t);
            return (0.45f * tone + 0.35f * n) * env * 0.6f;
        }));

        // 2. Jump whoosh
        WriteWav(Path.Combine(outDir, "sfx_jump.wav"), sr, SynthSamples(sr, 0.13f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.005f, 0.06f);
            float freq = Mathf.Lerp(260f, 620f, t / dur);
            float n = (float)(NextRand() * 2.0 - 1.0) * 0.2f;
            return (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f + n) * env * 0.5f;
        }));

        // 3. Light swing
        WriteWav(Path.Combine(outDir, "sfx_light_swing.wav"), sr, SynthSamples(sr, 0.09f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.005f, 0.04f);
            float n = (float)(NextRand() * 2.0 - 1.0);
            float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(700f, 220f, t / dur) * t);
            return (n * 0.45f + sweep * 0.35f) * env * 0.45f;
        }));

        // 4. Heavy swing
        WriteWav(Path.Combine(outDir, "sfx_heavy_swing.wav"), sr, SynthSamples(sr, 0.15f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.005f, 0.06f);
            float n = (float)(NextRand() * 2.0 - 1.0);
            float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(480f, 120f, t / dur) * t);
            return (n * 0.5f + sweep * 0.45f) * env * 0.55f;
        }));

        // 5. Light hit impact
        WriteWav(Path.Combine(outDir, "sfx_hit_light.wav"), sr, SynthSamples(sr, 0.12f, (t, dur) =>
        {
            float env = Mathf.Exp(-t * 28f) * Envelope(t, dur, 0.002f, 0.02f);
            float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 75f, t / dur) * t);
            float snap = (float)(NextRand() * 2.0 - 1.0) * Mathf.Exp(-t * 55f);
            return Mathf.Clamp((punch * 0.8f + snap * 0.6f) * env, -0.95f, 0.95f);
        }));

        // 6. Heavy hit impact
        WriteWav(Path.Combine(outDir, "sfx_hit_heavy.wav"), sr, SynthSamples(sr, 0.22f, (t, dur) =>
        {
            float env = Mathf.Exp(-t * 15f) * Envelope(t, dur, 0.002f, 0.04f);
            float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 48f, t / dur) * t);
            float crunch = (float)(NextRand() * 2.0 - 1.0) * Mathf.Exp(-t * 35f);
            return Mathf.Clamp((boom * 0.9f + crunch * 0.7f) * env, -0.95f, 0.95f);
        }));

        // 7. Block clang
        WriteWav(Path.Combine(outDir, "sfx_block.wav"), sr, SynthSamples(sr, 0.14f, (t, dur) =>
        {
            float env = Mathf.Exp(-t * 22f) * Envelope(t, dur, 0.002f, 0.03f);
            float m1 = Mathf.Sin(2f * Mathf.PI * 920f * t);
            float m2 = Mathf.Sin(2f * Mathf.PI * 1380f * t);
            float n = (float)(NextRand() * 2.0 - 1.0) * Mathf.Exp(-t * 60f);
            return (m1 * 0.45f + m2 * 0.35f + n * 0.3f) * env * 0.7f;
        }));

        // 8. Special charge surge
        WriteWav(Path.Combine(outDir, "sfx_special_charge.wav"), sr, SynthSamples(sr, 0.38f, (t, dur) =>
        {
            float p = t / dur;
            float env = Envelope(t, dur, 0.01f, 0.06f);
            float f1 = Mathf.Lerp(220f, 880f, p * p);
            float f2 = Mathf.Lerp(330f, 1320f, p * p);
            float s = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.35f;
            return s * env * 0.65f;
        }));

        // 9. KO sting
        WriteWav(Path.Combine(outDir, "sfx_ko.wav"), sr, SynthSamples(sr, 0.55f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.005f, 0.18f);
            float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 38f, t / dur) * t) * Mathf.Exp(-t * 5f);
            float sting = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(523f, 261f, t / dur) * t) * 0.3f * Mathf.Exp(-t * 4f);
            return Mathf.Clamp((boom * 0.85f + sting) * env, -0.95f, 0.95f);
        }));

        // 10. Round Start bell / chime
        WriteWav(Path.Combine(outDir, "sfx_round_start.wav"), sr, SynthSamples(sr, 0.36f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.004f, 0.12f);
            float f = t < 0.14f ? 523.25f : 783.99f;
            float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
            return s * env * 0.45f;
        }));

        // 11. Victory ascending triad fanfare
        WriteWav(Path.Combine(outDir, "sfx_victory.wav"), sr, SynthSamples(sr, 0.65f, (t, dur) =>
        {
            float env = Envelope(t, dur, 0.005f, 0.22f);
            float note = t < 0.14f ? 523.25f : (t < 0.28f ? 659.25f : (t < 0.42f ? 783.99f : 1046.5f));
            float s = Mathf.Sin(2f * Mathf.PI * note * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * note * 2f * t);
            return s * env * 0.45f;
        }));

        // 12. Rooftop arcade synth BGM loop (8 seconds seamless at 120 BPM = 16 beats)
        float bgmDur = 8.0f;
        float[] bassNotes = { 110f, 110f, 130.81f, 146.83f, 110f, 110f, 164.81f, 146.83f };
        float[] padNotes = { 220f, 261.63f, 329.63f };
        WriteWav(Path.Combine(outDir, "bgm_rooftop.wav"), sr, SynthSamples(sr, bgmDur, (t, dur) =>
        {
            float fade = Envelope(t, dur, 0.02f, 0.02f);
            int step = Mathf.FloorToInt(t * 2f) % bassNotes.Length;
            float stepT = (t * 2f) % 1f;
            float bassFreq = bassNotes[step];
            float bassEnv = Mathf.Exp(-stepT * 4.5f);
            float bass = (Mathf.Sin(2f * Mathf.PI * bassFreq * t) * 0.65f +
                          Mathf.Sign(Mathf.Sin(2f * Mathf.PI * bassFreq * t)) * 0.18f) * bassEnv;

            float pad = 0f;
            for (int i = 0; i < padNotes.Length; i++)
                pad += Mathf.Sin(2f * Mathf.PI * padNotes[i] * t) * 0.14f;
            float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);

            // Subtle snare/kick pulse on beats
            float beatT = (t * 2f) % 1f;
            float kick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 45f, Mathf.Min(1f, beatT * 6f)) * beatT) * Mathf.Exp(-beatT * 18f) * 0.45f;

            return Mathf.Clamp((bass * 0.42f + pad * swell * 0.45f + kick) * fade * 0.45f, -0.9f, 0.9f);
        }));
    }

    static readonly System.Random s_rand = new System.Random(1337);
    static double NextRand() => s_rand.NextDouble();

    static float Envelope(float t, float dur, float fadeIn, float fadeOut)
    {
        float a = fadeIn > 0f ? Mathf.Clamp01(t / fadeIn) : 1f;
        float b = fadeOut > 0f ? Mathf.Clamp01((dur - t) / fadeOut) : 1f;
        return a * b;
    }

    static float[] SynthSamples(int sr, float dur, Func<float, float, float> fn)
    {
        int n = Mathf.RoundToInt(sr * dur);
        float[] samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            samples[i] = fn(t, dur);
        }
        return samples;
    }

    static void WriteWav(string path, int sampleRate, float[] samples)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        int byteRate = sampleRate * 2;
        int dataSize = samples.Length * 2;

        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + dataSize);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1); // PCM
        bw.Write((short)1); // mono
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataSize);

        for (int i = 0; i < samples.Length; i++)
        {
            short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), -32768, 32767);
            bw.Write(pcm);
        }
    }
}
