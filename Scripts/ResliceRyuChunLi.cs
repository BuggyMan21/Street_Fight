using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ResliceRyuChunLi
{
    public static string Run()
    {
        var specs = new Dictionary<string, (string file, string action, int frames)[]>
        {
            ["crane-monk"] = new[]
            {
                ("idle.png", "idle", 5), ("walk-forward.png", "walk-forward", 5), ("walk-backward.png", "walk-backward", 5),
                ("crouch.png", "crouch", 3), ("jump.png", "jump", 8), ("block-high.png", "block-high", 6),
                ("block-low.png", "block-low", 3), ("hit-high.png", "hit-high", 5), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 7), ("special-charge.png", "special-charge", 3), ("special.png", "special", 7),
                ("knockdown.png", "knockdown", 7)
            },
            ["crimson-striker"] = new[]
            {
                ("idle.png", "idle", 5), ("walk-forward.png", "walk-forward", 5), ("walk-backward.png", "walk-backward", 5),
                ("crouch.png", "crouch", 3), ("jump.png", "jump", 7), ("block-high.png", "block-high", 5),
                ("block-low.png", "block-low", 3), ("hit-high.png", "hit-high", 5), ("light-punch.png", "light-punch", 5),
                ("heavy-kick.png", "heavy-kick", 7), ("special-charge.png", "special-charge", 3), ("special.png", "special", 8),
                ("knockdown.png", "knockdown", 7)
            }
        };

        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        int sliced = 0;
        foreach (var kv in specs)
        {
            string fid = kv.Key;
            string portPath = $"Assets/GameAssets/Fighters/{fid}/portrait.png";
            var pImp = AssetImporter.GetAtPath(portPath) as TextureImporter;
            if (pImp != null)
            {
                pImp.textureType = TextureImporterType.Sprite;
                pImp.spriteImportMode = SpriteImportMode.Single;
                pImp.spritePixelsPerUnit = 100f;
                pImp.mipmapEnabled = false;
                pImp.filterMode = FilterMode.Bilinear;
                pImp.maxTextureSize = 2048;
                pImp.textureCompression = TextureImporterCompression.CompressedHQ;
                pImp.SaveAndReimport();
            }

            foreach (var item in kv.Value)
            {
                string path = $"Assets/GameAssets/Fighters/{fid}/{item.file}";
                SliceGrid(path, $"{fid}_{item.action}", 256, 256, item.frames, new Vector2(0.5f, 1f / 256f));
                sliced++;
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // Rebuild only crane-monk and crimson-striker bundles inside GameAssetRegistry.asset
        var reg = AssetDatabase.LoadAssetAtPath<VibeFighter.GameAssetRegistry>("Assets/GameAssets/GameAssetRegistry.asset");
        if (reg == null) throw new InvalidOperationException("GameAssetRegistry.asset not found");

        foreach (var fid in specs.Keys)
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
                var objs = AssetDatabase.LoadAllAssetsAtPath(filePath.Replace('\\', '/'));
                var sprites = new List<Sprite>();
                foreach (var o in objs) if (o is Sprite sp) sprites.Add(sp);
                sprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                bundle.actions.Add(new VibeFighter.GameAssetRegistry.ActionSpriteSet
                {
                    action = fileName,
                    frames = sprites.ToArray()
                });
            }

            int idx = reg.fighters.FindIndex(f => f.fighterId == fid);
            if (idx >= 0) reg.fighters[idx] = bundle;
            else reg.fighters.Add(bundle);
        }

        EditorUtility.SetDirty(reg);
        AssetDatabase.SaveAssets();
        return $"Resliced {sliced} sheets and updated GameAssetRegistry for crane-monk (Ryu) & crimson-striker (Chun-Li).";
    }

    static void SliceGrid(string assetPath, string prefix, int cellW, int cellH, int frameCount, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) throw new Exception($"Missing importer: {assetPath}");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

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
        dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }
}
