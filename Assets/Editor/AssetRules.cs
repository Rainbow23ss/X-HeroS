using System.IO;
using UnityEditor;
using UnityEngine;

// Import settings for generated art and sound, so no .meta file has to be edited by hand.
public class AssetRules : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter;
        if (assetPath.StartsWith("Assets/Resources/Figures/") || assetPath.StartsWith("Assets/Resources/Scenes/"))
        {
            // Drawn sheets for the world: ink under the clear parts, so no pale seams appear.
            bool figure = assetPath.Contains("/Figures/"); t.textureType = TextureImporterType.Default; t.sRGBTexture = !assetPath.EndsWith("_mask.png"); t.alphaIsTransparency = false; t.mipmapEnabled = figure; t.npotScale = TextureImporterNPOTScale.None;
            t.maxTextureSize = 4096; t.wrapModeV = TextureWrapMode.Clamp; t.wrapModeU = assetPath.EndsWith("_cloud.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.filterMode = figure ? FilterMode.Trilinear : FilterMode.Bilinear; t.mipMapBias = -0.6f; t.textureCompression = TextureImporterCompression.CompressedHQ; return;
        }
        if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 100;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.maxTextureSize = 2048;
        t.textureCompression = assetPath.EndsWith("/card_back.png") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; // a mask needs clean edges
        t.wrapMode = TextureWrapMode.Clamp;
        t.spriteBorder = Border(assetPath);
    }

    // Art/Ui/borders.txt holds one "name left bottom right top" line per nine-slice sprite.
    static Vector4 Border(string path)
    {
        const string list = "Assets/Resources/Art/Ui/borders.txt";
        if (!path.StartsWith("Assets/Resources/Art/Ui/") || !File.Exists(list)) return Vector4.zero;
        string name = Path.GetFileNameWithoutExtension(path);
        foreach (var line in File.ReadAllLines(list))
        {
            var p = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 5 && p[0] == name) return new Vector4(int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]), int.Parse(p[4]));
        }
        return Vector4.zero;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
        var a = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/Music/");
        var s = a.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.6f;
        a.defaultSampleSettings = s;
    }
}
