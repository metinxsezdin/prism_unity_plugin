using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Prism.Unity.Editor
{
    /// <summary>
    /// The texture files a Prism product version carries next to its model (e.g. a Substance "Unity URP" export:
    /// &lt;name&gt;_AlbedoTransparency.png, _MetallicSmoothness.png, _Normal.png). They are copied to
    /// Assets/Prism/&lt;entity&gt;/&lt;product&gt;/Textures/ before the model is imported, and
    /// <see cref="PrismMaterialPostprocessor"/> binds them to the model's materials by name.
    /// Paths never contain a version, so GUIDs and references survive updates.
    /// </summary>
    public static class ProductTextures
    {
        public const string FolderName = "Textures";
        static readonly string[] Extensions = { ".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".exr", ".psd" };

        // Suffix (case-insensitive, before the extension) -> role. Longest suffixes first.
        public static readonly (string Suffix, string Role)[] Suffixes =
        {
            ("_AlbedoTransparency", "base"), ("_BaseColor", "base"), ("_BaseMap", "base"), ("_Albedo", "base"), ("_Diffuse", "base"),
            ("_MetallicSmoothness", "metallic"), ("_MetallicGloss", "metallic"),
            ("_NormalGL", "normal"), ("_Normal", "normal"),
            ("_Occlusion", "occlusion"), ("_AO", "occlusion"),
            ("_Emission", "emission"), ("_Emissive", "emission"),
        };

        public static bool IsTexture(string path) => Extensions.Contains(Path.GetExtension(path ?? "").ToLowerInvariant());

        /// <summary>Role of a texture from its file name, or null.</summary>
        public static string RoleOf(string fileName)
        {
            var stem = Path.GetFileNameWithoutExtension(fileName ?? "");
            foreach (var (suffix, role) in Suffixes)
                if (stem.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return role;
            return null;
        }

        /// <summary>The name a texture set shares (file stem without its role suffix).</summary>
        public static string SetNameOf(string fileName)
        {
            var stem = Path.GetFileNameWithoutExtension(fileName ?? "");
            foreach (var (suffix, _) in Suffixes)
                if (stem.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return stem.Substring(0, stem.Length - suffix.Length);
            return stem;
        }

        /// <summary>Texture files in the version folder of this model (none for a model alone).</summary>
        public static string[] InVersionFolder(string modelSourcePath)
        {
            var dir = Path.GetDirectoryName(modelSourcePath ?? "");
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return Array.Empty<string>();
            return Directory.GetFiles(dir).Where(IsTexture).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public static string FolderFor(string productAssetFolder) => $"{productAssetFolder}/{FolderName}";

        /// <summary>Copies the version's textures into the product's Textures folder and imports them. Returns asset paths.</summary>
        public static List<string> CopyFromVersion(string modelSourcePath, string productAssetFolder)
        {
            var copied = new List<string>();
            var sources = InVersionFolder(modelSourcePath);
            if (sources.Length == 0) return copied;
            var folder = FolderFor(productAssetFolder);
            ProductImporter.EnsureFolder(folder);
            foreach (var src in sources)
            {
                var asset = $"{folder}/{Path.GetFileName(src)}";
                ProductImporter.CopyAtomically(src, Path.Combine(PrismSettings.ProjectRoot, asset));
                copied.Add(asset);
            }
            foreach (var asset in copied)
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            return copied;
        }

        /// <summary>
        /// The textures of one material: role -> asset path. A set whose name matches the material (with "_mat"
        /// removed) wins; otherwise, when the folder holds a single set, that one.
        /// </summary>
        public static Dictionary<string, string> ForMaterial(string texturesFolder, string materialName)
        {
            var result = new Dictionary<string, string>();
            if (!AssetDatabase.IsValidFolder(texturesFolder)) return result;
            var files = AssetDatabase.FindAssets("t:Texture2D", new[] { texturesFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => string.Equals(Path.GetDirectoryName(p)?.Replace('\\', '/'), texturesFolder, StringComparison.OrdinalIgnoreCase))
                .Where(p => RoleOf(p) != null).ToList();
            if (files.Count == 0) return result;
            var sets = files.GroupBy(p => SetNameOf(p), StringComparer.OrdinalIgnoreCase).ToList();
            var want = MaterialStem(materialName);
            var set = sets.FirstOrDefault(g => string.Equals(g.Key, want, StringComparison.OrdinalIgnoreCase))
                      ?? (sets.Count == 1 ? sets[0] : null);
            if (set == null) return result;
            foreach (var p in set)
            {
                var role = RoleOf(p);
                if (!result.ContainsKey(role)) result[role] = p;
            }
            return result;
        }

        public static string MaterialStem(string materialName)
        {
            var n = materialName ?? "";
            foreach (var s in new[] { "_mat", "_material", "_mtl", "_MAT" })
                if (n.EndsWith(s, StringComparison.OrdinalIgnoreCase)) return n.Substring(0, n.Length - s.Length);
            return n;
        }
    }

    /// <summary>
    /// Texture settings and material binding for Prism imports (only under Assets/Prism/):
    /// normal maps are imported as normal maps, data maps (metallic, occlusion) as linear; the model's materials get
    /// base colour, metallic/smoothness, normal, occlusion and emission maps by name (URP Lit names, plus _MainTex).
    /// </summary>
    public class PrismMaterialPostprocessor : AssetPostprocessor
    {
        static bool IsPrismPath(string path) =>
            path != null && path.StartsWith(ProductImporter.Root + "/", StringComparison.OrdinalIgnoreCase);

        // Part of every import's dependency hash: bump it when the binding rules change, so cached imports are redone.
        public override uint GetVersion() => 2;

        // After the render pipeline's own material description preprocessors (URP's builds the Lit material first).
        public override int GetPostprocessOrder() => 1000;

        // Models imported with "Import via MaterialDescription" (the default) build their materials here.
        void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription description, Material material,
            AnimationClip[] animations) => Bind(material);

        void OnPreprocessTexture()
        {
            if (!IsPrismPath(assetPath) || !assetPath.Contains("/" + ProductTextures.FolderName + "/")) return;
            var importer = (TextureImporter)assetImporter;
            switch (ProductTextures.RoleOf(assetPath))
            {
                case "normal":
                    importer.textureType = TextureImporterType.NormalMap;
                    break;
                case "metallic":
                case "occlusion":
                    importer.sRGBTexture = false;
                    break;
            }
        }

        // Models imported in the legacy material mode.
        void OnPostprocessMaterial(Material material) => Bind(material);

        void Bind(Material material)
        {
            if (!IsPrismPath(assetPath)) return;
            var folder = ProductTextures.FolderFor(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            var maps = ProductTextures.ForMaterial(folder, material.name);
            if (maps.Count == 0) return;
            // The model's import result now depends on these textures: a changed texture redoes the binding.
            foreach (var p in maps.Values) context.DependsOnSourceAsset(p);
            Texture2D Load(string role) => maps.TryGetValue(role, out var p) ? AssetDatabase.LoadAssetAtPath<Texture2D>(p) : null;

            var baseMap = Load("base");
            if (baseMap != null)
            {
                Set(material, "_BaseMap", baseMap);
                Set(material, "_MainTex", baseMap);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            }
            var metallic = Load("metallic");
            if (metallic != null && Set(material, "_MetallicGlossMap", metallic))
            {
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);         // map alpha x 1
                if (material.HasProperty("_GlossMapScale")) material.SetFloat("_GlossMapScale", 1f);
                if (material.HasProperty("_SmoothnessTextureChannel")) material.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            var normal = Load("normal");
            if (normal != null && Set(material, "_BumpMap", normal))
            {
                material.EnableKeyword("_NORMALMAP");
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1f);
            }
            var occlusion = Load("occlusion");
            if (occlusion != null && Set(material, "_OcclusionMap", occlusion))
                material.EnableKeyword("_OCCLUSIONMAP");
            var emission = Load("emission");
            if (emission != null && Set(material, "_EmissionMap", emission))
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.white);
            }
        }

        static bool Set(Material m, string property, Texture texture)
        {
            if (!m.HasProperty(property)) return false;
            m.SetTexture(property, texture);
            return true;
        }
    }
}
