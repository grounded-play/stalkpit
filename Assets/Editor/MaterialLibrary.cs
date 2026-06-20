using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Creates and saves URP Lit .mat assets from PBR texture sets in Art/Imports/Textures.
/// Run StalkPit > Refresh Material Library, or it auto-runs at the start of Build Menu Scene.
/// </summary>
public static class MaterialLibrary
{
    const string MatDir  = "Assets/Materials/";
    const string TexDir  = "Assets/Art/Imports/Textures/";
    const string PBRDir  = TexDir + "PBR/";

    // ── Material definitions ─────────────────────────────────────────────────

    struct Def
    {
        public string name, bc, nm, mr, em;
        public Color baseColor;
        public Color emTint;
        public float met, smo;
        public Vector2 tiling;

        public Def(string n, string bc, string nm, string mr,
                   string em = null, Color emC = default, float met = 0.7f, float smo = 0.4f,
                   Color bcC = default, Vector2 tiling = default)
        {
            name = n; this.bc = bc; this.nm = nm; this.mr = mr; this.em = em;
            emTint = emC == default ? Color.black : emC;
            this.met = met; this.smo = smo;
            baseColor  = bcC   == default ? Color.white  : bcC;
            this.tiling = tiling;
        }
    }

    static readonly Def[] Defs =
    {
        new Def("Mat_Desk",
            TexDir + "table_baseColor.png",
            TexDir + "table_normal.png",
            TexDir + "table_metallicRoughness.png",
            TexDir + "table_emissive.png",
            new Color(0.08f, 0.06f, 0.01f), 0.8f, 0.35f),

        new Def("Mat_Floor",
            PBRDir + "metal_plate_albedo.jpg",
            PBRDir + "metal_plate_normal.jpg",
            null, null, Color.black, 0.85f, 0.35f, Color.white, new Vector2(3f, 3f)),

        new Def("Mat_WallPanel",
            PBRDir + "factory_wall_albedo.jpg",
            PBRDir + "factory_wall_normal.jpg",
            null, null, Color.black, 0.75f, 0.2f, Color.white, new Vector2(3f, 1.75f)),

        new Def("Mat_MetalDark",
            TexDir + "01___Default_baseColor.jpeg",
            TexDir + "01___Default_normal.png",
            TexDir + "01___Default_metallicRoughness.png",
            null, Color.black, 0.9f, 0.45f),

        new Def("Mat_ControlSurface",
            TexDir + "M_ControlPanel_baseColor.jpeg",
            TexDir + "M_ControlPanel_normal.png",
            TexDir + "M_ControlPanel_metallicRoughness.png",
            TexDir + "M_ControlPanel_emissive.jpeg",
            new Color(0f, 0.18f, 0.30f), 0.65f, 0.55f),

        new Def("Mat_Display",
            TexDir + "T_bed_display_baseColor.png",
            TexDir + "T_bed_display_normal.png",
            TexDir + "T_bed_display_metallicRoughness.png",
            TexDir + "T_bed_display_emissive.png",
            new Color(0f, 0.55f, 0.30f), 0.2f, 0.85f),

        new Def("Mat_HologramGlass",
            TexDir + "hologram_glass_baseColor.png",
            TexDir + "hologram_glass_normal.png",
            TexDir + "hologram_glass_metallicRoughness.png",
            TexDir + "hologram_glass_emissive.png",
            new Color(0f, 0.38f, 0.75f), 0.1f, 0.95f),

        new Def("Mat_WallTrim",
            TexDir + "Material_001_baseColor.png",
            TexDir + "Material_001_normal.png",
            TexDir + "Material_001_metallicRoughness.png",
            TexDir + "Material_001_emissive.jpeg",
            new Color(0f, 0.10f, 0.20f), 0.8f, 0.55f),

        new Def("Mat_DistBoard",
            TexDir + "DistributionBoard_baseColor.png",
            TexDir + "DistributionBoard_normal.png",
            TexDir + "DistributionBoard_metallicRoughness.png",
            null, Color.black, 0.85f, 0.4f),

        new Def("Mat_Glove_Neutral",
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null, null, Color.black, 0.3f, 0.6f, new Color(0.2f, 0.2f, 0.22f)),

        new Def("Mat_Glove_Scout",
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            new Color(0f, 0.7f, 1f), 0.3f, 0.6f, new Color(0.5f, 0.85f, 1f)),

        new Def("Mat_Glove_Engineer",
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            new Color(0f, 0.5f, 0.25f), 0.3f, 0.6f, new Color(0.6f, 1f, 0.75f)),

        new Def("Mat_Glove_Tank",
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color.jpg",
            new Color(0.5f, 0.25f, 0f), 0.3f, 0.6f, new Color(1f, 0.7f, 0.4f)),

        new Def("Mat_Glove_Neutral_Injured",
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null, null, Color.black, 0.3f, 0.6f, new Color(0.2f, 0.2f, 0.22f)),

        new Def("Mat_Glove_Scout_Injured",
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            new Color(0f, 0.7f, 1f), 0.3f, 0.6f, new Color(0.5f, 0.85f, 1f)),

        new Def("Mat_Glove_Engineer_Injured",
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            new Color(0f, 0.5f, 0.25f), 0.3f, 0.6f, new Color(0.6f, 1f, 0.75f)),

        new Def("Mat_Glove_Tank_Injured",
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            "Assets/SteamVR/Models/Materials/vr_glove_normal.png",
            null,
            "Assets/SteamVR/Models/Materials/vr_glove_color_injured.png",
            new Color(0.5f, 0.25f, 0f), 0.3f, 0.6f, new Color(1f, 0.7f, 0.4f)),

        new Def("Mat_Suit_Scout",
            "Assets/Materials/scout_suit_color.png",
            null, null,
            "Assets/Materials/scout_suit_color.png",
            new Color(0f, 0.7f, 1f), 0.5f, 0.5f),

        new Def("Mat_Suit_Engineer",
            "Assets/Materials/engineer_suit_color.png",
            null, null,
            "Assets/Materials/engineer_suit_color.png",
            new Color(1f, 0.5f, 0f), 0.5f, 0.5f),

        new Def("Mat_Suit_Tank",
            "Assets/Materials/tank_suit_color.png",
            null, null,
            "Assets/Materials/tank_suit_color.png",
            new Color(0f, 1f, 0.2f), 0.6f, 0.4f),
    };

    // ── Public API ────────────────────────────────────────────────────────────

    [MenuItem("StalkPit/Refresh Material Library")]
    public static void Refresh()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");

        foreach (var d in Defs) Build(d);

        AssetDatabase.SaveAssets();
        Debug.Log($"[MaterialLibrary] Created/updated {Defs.Length} PBR materials in {MatDir}");
    }

    public static Material Get(string name)
    {
        string path = MatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            // Lazy-create on first access
            foreach (var d in Defs)
                if (d.name == name) { Build(d); break; }
            AssetDatabase.SaveAssets();
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        return mat;
    }

    // ── Internal build ────────────────────────────────────────────────────────

    static void Build(Def d)
    {
        string path = MatDir + d.name + ".mat";

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = d.name;
        }

        mat.shader     = Shader.Find("Universal Render Pipeline/Lit");
        mat.SetFloat("_WorkflowMode", 1f); // Metallic
        mat.SetFloat("_Metallic",     d.met);
        mat.SetFloat("_Smoothness",   d.smo);
        mat.SetColor("_BaseColor",    d.baseColor);

        // Albedo
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(d.bc);
        if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);

        // Normal
        var normalTex = EnsureNormalMap(d.nm);
        if (normalTex != null)
        {
            mat.SetTexture("_BumpMap", normalTex);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_BumpScale", 1f);
        }
        else mat.DisableKeyword("_NORMALMAP");

        // Metallic-Roughness (GLTF: R=AO, G=roughness, B=metallic)
        // Unity reads R=metallic, A=smoothness — mismatch acceptable for visual improvement
        if (!string.IsNullOrEmpty(d.mr))
        {
            var mrTex = AssetDatabase.LoadAssetAtPath<Texture2D>(d.mr);
            if (mrTex != null)
            {
                mat.SetTexture("_MetallicGlossMap", mrTex);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Smoothness",     1f);
                mat.SetFloat("_GlossMapScale",  0.7f);
            }
        }

        // Emission
        if (!string.IsNullOrEmpty(d.em))
        {
            var emTex = AssetDatabase.LoadAssetAtPath<Texture2D>(d.em);
            if (emTex != null)
            {
                mat.SetTexture("_EmissionMap", emTex);
                mat.SetColor("_EmissionColor", d.emTint);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else mat.DisableKeyword("_EMISSION");
        }
        else mat.DisableKeyword("_EMISSION");

        if (d.tiling != Vector2.zero)
        {
            var t = d.tiling;
            mat.SetTextureScale("_BaseMap", t);
            if (mat.HasProperty("_BumpMap"))          mat.SetTextureScale("_BumpMap",          t);
            if (mat.HasProperty("_MetallicGlossMap")) mat.SetTextureScale("_MetallicGlossMap", t);
        }

        if (isNew)
            AssetDatabase.CreateAsset(mat, path);
        else
            EditorUtility.SetDirty(mat);
    }

    static Texture2D EnsureNormalMap(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
