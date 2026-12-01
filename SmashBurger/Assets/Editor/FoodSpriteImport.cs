using UnityEditor;
using UnityEngine;

/// <summary>Import settings for the pixel food pack: crisp pixels, no compression, 1px = 1/32 world unit.</summary>
public sealed class FoodSpriteImport : AssetPostprocessor
{
    private const string FoodFolder = "Assets/Resources/Food";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FoodFolder)) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
