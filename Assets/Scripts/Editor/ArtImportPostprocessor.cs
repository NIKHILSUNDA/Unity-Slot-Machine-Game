using UnityEditor;
using UnityEngine;

namespace SlotGame.Editor
{
    /// <summary>
    /// Imports everything under Assets/Art as a UI-ready Sprite.
    /// Pixel-art folders (machine, symbols) use point filtering so the supplied art stays crisp when scaled;
    /// the vector-style button/popup art uses bilinear filtering. Compression is off to avoid artefacts on
    /// the small, flat-coloured sprites (total art size is only ~1.5 MB).
    /// </summary>
    public sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        private static readonly string[] SpriteRoots = { "Assets/Art/", "Assets/UI/" };
        private static readonly string[] PixelArtFolders = { "Assets/Art/Machine/", "Assets/Art/Symbols/" };

        private void OnPreprocessTexture()
        {
            if (!IsSpriteAsset(assetPath)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = IsPixelArt(assetPath) ? FilterMode.Point : FilterMode.Bilinear;
        }

        private static bool IsSpriteAsset(string path)
        {
            if (path.EndsWith(".gif")) return false;
            foreach (var root in SpriteRoots)
                if (path.StartsWith(root)) return true;
            return false;
        }

        private static bool IsPixelArt(string path)
        {
            foreach (var folder in PixelArtFolders)
                if (path.StartsWith(folder)) return true;
            return false;
        }
    }
}
