using UnityEditor;

namespace ProjectInk.EditorTools
{
    /// <summary>Import rules for the chapter 5 and 7 sets (tools/blender/build_road_set.py,
    /// build_epilogue_set.py) and the story's baked props (Resources/Story/Props: the walkie-talkie,
    /// tools/blender/build_walkie.py), the same as StorySetImport's for the other story sets: the FBX carries
    /// meshes only (the scene builders, or MakeWalkie, assign the baked textures), the baked PNGs are clamped
    /// and mipmapped.</summary>
    public class RoadEpilogueImport : AssetPostprocessor
    {
        static bool Ours(string path) => path.StartsWith("Assets/Art/Road/") || path.StartsWith("Assets/Art/Epilogue/") || path.StartsWith("Assets/Resources/Story/Props/") || path.StartsWith("Assets/Resources/Story/Box/");

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var m = (ModelImporter)assetImporter;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.isReadable = false;
            m.addCollider = false;
            m.importBlendShapes = false;
        }

        void OnPreprocessTexture()
        {
            if (!Ours(assetPath)) return;
            var t = (TextureImporter)assetImporter;
            t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.mipmapEnabled = true;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.sRGBTexture = true;
            if (assetPath.Contains("/Story/Box/"))                      // (box 417's photographs: as they are, the writing sharp)
            {
                t.npotScale = TextureImporterNPOTScale.None;
                t.maxTextureSize = 4096;
                t.mipmapEnabled = false;
                // (the lid and the leaf on the move: many, and each seen for a thirtieth of a second)
                bool moving = (assetPath.Contains("/Lid_") && !assetPath.Contains("Lid_00") && !assetPath.Contains("Lid_30"))
                              || (assetPath.Contains("/Page_") && !assetPath.Contains("Page_00") && !assetPath.Contains("Page_46"));
                if (moving) t.textureCompression = TextureImporterCompression.Compressed;
            }
            if (assetPath.Contains("/Props/Ring_")) t.npotScale = TextureImporterNPOTScale.None;      // (the ring's pictures: every pixel kept, not squeezed to 1024)
        }
    }
}
