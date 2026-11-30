using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System.IO;
using System.Collections.Generic;

public class CampSceneBuilder : EditorWindow
{
    private const float TERRAIN_WIDTH = 220f;
    private const float TERRAIN_DEPTH = 220f;
    private const float TERRAIN_HEIGHT = 32f;

    private static Vector3 GetLakeLocalCenter()
    {
        return new Vector3(
            TERRAIN_WIDTH * 0.48f,
            5.0f,
            TERRAIN_DEPTH * 0.58f
        );
    }

    private static Vector2 GetLakeRadii()
    {
        return new Vector2(34f, 44f);
    }

    private static Vector3 GetCampLocalCenter()
    {
        Vector3 lake = GetLakeLocalCenter();
        Vector2 rad = GetLakeRadii();

        return new Vector3(
            lake.x - 10.5f,
            6.2f,
            lake.z - rad.y - 16.5f
        );
    }

    [MenuItem("Tools/Build Trailer Camp Scene")]
    public static void BuildFullTrailerScene()
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Full Trailer Camp Scene");

        CleanupOldGeneratedObjects();

        Terrain terrain = CreateInMemoryTerrain();
        TerrainData data = terrain.terrainData;

        SculptSmoothValleyAndLake(data);
        ApplyPersistentTerrainLayers(terrain, data);
        SaveTerrainDataAsset(terrain, data);

        BuildCrystalRealisticLake(terrain);
        BuildHeroCampsiteWithCampers(terrain);
        BuildShorelineRocksAndGrassTufts(terrain);
        BuildRealGreenForest(terrain);
        ConfigureClearBlueSkyAndLighting();
        SetupCinematicTrailerCamera(terrain);
        SetupForestBirdsAndCampAudio(terrain);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Undo.CollapseUndoOperations(group);
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(data);

        Debug.Log("[CampSceneBuilder] Build completed!");
    }

    private static void CleanupOldGeneratedObjects()
    {
        string[] namesToRemove =
        {
            "Terrain",
            "CampLake_Water",
            "CampSite_Group",
            "NaturalFoliage_Group",
            "LogicalFoliage_Group",
            "ScenicForest_Group",
            "ShorelineRocks_Group",
            "TrailerAmbientAudio",
            "ForestBirdsAudio",
            "Cube",
            "Plane"
        };

        foreach (string objName in namesToRemove)
        {
            GameObject found = GameObject.Find(objName);

            while (found != null)
            {
                Undo.DestroyObjectImmediate(found);
                found = GameObject.Find(objName);
            }
        }
    }

    private static Terrain CreateInMemoryTerrain()
    {
        TerrainData data = new TerrainData();
        data.heightmapResolution = 513;
        data.alphamapResolution = 512;

        data.size = new Vector3(
            TERRAIN_WIDTH,
            TERRAIN_HEIGHT,
            TERRAIN_DEPTH
        );

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = "Terrain";
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        Undo.RegisterCreatedObjectUndo(go, "Create Terrain");

        Terrain terrain = go.GetComponent<Terrain>();

        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;

        if (rp != null && rp.defaultTerrainMaterial != null)
        {
            terrain.materialTemplate = rp.defaultTerrainMaterial;
        }

        return terrain;
    }

    private static void SaveTerrainDataAsset(Terrain terrain, TerrainData data)
    {
        string folder = "Assets/GeneratedCamp";

        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedCamp");
        }

        string assetPath = folder + "/TrailerValleyTerrain.asset";

        if (AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }

        AssetDatabase.CreateAsset(data, assetPath);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        TerrainCollider col = terrain.GetComponent<TerrainCollider>();

        if (col != null)
        {
            col.terrainData = data;
        }

        terrain.Flush();
    }

    private static void SculptSmoothValleyAndLake(TerrainData data)
    {
        int res = data.heightmapResolution;
        float[,] heights = new float[res, res];

        Vector3 lakeLocal = GetLakeLocalCenter();
        Vector2 lakeRad = GetLakeRadii();
        Vector3 campLocal = GetCampLocalCenter();

        float waterNormY = lakeLocal.y / TERRAIN_HEIGHT;
        float meadowNormY = 6.2f / TERRAIN_HEIGHT;
        float lakeBedNormY = 1.4f / TERRAIN_HEIGHT;

        float lakeNormX = lakeLocal.x / TERRAIN_WIDTH;
        float lakeNormZ = lakeLocal.z / TERRAIN_DEPTH;

        float lakeRadNormX = lakeRad.x / TERRAIN_WIDTH;
        float lakeRadNormZ = lakeRad.y / TERRAIN_DEPTH;

        float campNormX = campLocal.x / TERRAIN_WIDTH;
        float campNormZ = campLocal.z / TERRAIN_DEPTH;

        float campRadNorm = 11.5f / TERRAIN_WIDTH;

        for (int z = 0; z < res; z++)
        {
            float nz = (float)z / (res - 1);

            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1);

                float sideDist = Mathf.Abs(nx - 0.48f) * 2f;
                float sideHills = Mathf.SmoothStep(0.36f, 0.98f, sideDist) * 0.42f;
                float backHills = Mathf.SmoothStep(0.68f, 0.98f, nz) * 0.38f;

                float n1 = Mathf.PerlinNoise(nx * 3.2f + 1.8f, nz * 3.2f + 2.4f);
                float n2 = Mathf.PerlinNoise(nx * 7.5f + 5.3f, nz * 7.5f + 8.1f) * 0.28f;
                float ridge = Mathf.Clamp01((n1 + n2) / 1.28f);

                float meadowUndulation = (Mathf.PerlinNoise(nx * 14f + 2.1f, nz * 14f + 6.7f) - 0.5f) * 0.009f;

                float hillHeight =
                    meadowNormY +
                    meadowUndulation +
                    (sideHills + backHills) * (0.42f + ridge * 0.58f) +
                    ridge * 0.020f;

                float shoreWarp = (Mathf.PerlinNoise(nx * 5f + 3.2f, nz * 5f + 4.9f) - 0.5f) * 0.11f;

                float lx = (nx - lakeNormX) / lakeRadNormX;
                float lz = (nz - lakeNormZ) / lakeRadNormZ;

                float lakeDist = Mathf.Sqrt(lx * lx + lz * lz) + shoreWarp;

                float h = hillHeight;

                if (lakeDist < 1f)
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(lakeDist));
                    float bedRipple = (Mathf.PerlinNoise(nx * 24f, nz * 24f) - 0.5f) * 0.004f * (1f - t);

                    h = Mathf.Lerp(lakeBedNormY, waterNormY, t) + bedRipple;
                }
                else if (lakeDist < 1.38f)
                {
                    float bankT = Mathf.SmoothStep(0f, 1f, (lakeDist - 1f) / 0.38f);
                    float targetHillH = Mathf.Max(meadowNormY + meadowUndulation, hillHeight);
                    h = Mathf.Lerp(waterNormY, targetHillH, bankT);
                }

                float cx = (nx - campNormX) / campRadNorm;
                float cz = (nz - campNormZ) / campRadNorm;
                float campDist = Mathf.Sqrt(cx * cx + cz * cz);

                if (campDist < 1.45f)
                {
                    float campBlend = Mathf.SmoothStep(0.75f, 1.45f, campDist);
                    h = Mathf.Lerp(meadowNormY, h, campBlend);
                }

                heights[z, x] = Mathf.Clamp01(h);
            }
        }

        data.SetHeights(0, 0, heights);
    }

    private enum TerrainSurfaceType
    {
        Grass,
        ForestFloor,
        SandGravel,
        Rock
    }

    private static void ApplyPersistentTerrainLayers(Terrain terrain, TerrainData data)
    {
        string baseFolder = "Assets/GeneratedCamp";
        string layerFolder = baseFolder + "/TerrainLayers";
        string texFolder = baseFolder + "/Textures";

        if (!AssetDatabase.IsValidFolder(baseFolder))
            AssetDatabase.CreateFolder("Assets", "GeneratedCamp");

        if (!AssetDatabase.IsValidFolder(layerFolder))
            AssetDatabase.CreateFolder(baseFolder, "TerrainLayers");

        if (!AssetDatabase.IsValidFolder(texFolder))
            AssetDatabase.CreateFolder(baseFolder, "Textures");

        TerrainLayer grassLayer = CreateDetailedTerrainLayer(
            layerFolder + "/TL_ForestMeadow.terrainlayer",
            texFolder + "/Tex_ForestMeadow.png",
            texFolder + "/Tex_ForestMeadow_N.png",
            new Color(0.14f, 0.28f, 0.10f),
            new Color(0.28f, 0.44f, 0.16f),
            new Color(0.36f, 0.38f, 0.17f),
            6.5f,
            TerrainSurfaceType.Grass
        );

        TerrainLayer forestSoilLayer = CreateDetailedTerrainLayer(
            layerFolder + "/TL_ForestSoil.terrainlayer",
            texFolder + "/Tex_ForestSoil.png",
            texFolder + "/Tex_ForestSoil_N.png",
            new Color(0.22f, 0.16f, 0.10f),
            new Color(0.36f, 0.27f, 0.16f),
            new Color(0.26f, 0.28f, 0.14f),
            5.0f,
            TerrainSurfaceType.ForestFloor
        );

        TerrainLayer shoreSandLayer = CreateDetailedTerrainLayer(
            layerFolder + "/TL_ShoreSandEarth.terrainlayer",
            texFolder + "/Tex_ShoreSandEarth.png",
            texFolder + "/Tex_ShoreSandEarth_N.png",
            new Color(0.46f, 0.34f, 0.20f),
            new Color(0.76f, 0.63f, 0.42f),
            new Color(0.62f, 0.50f, 0.33f),
            3.8f,
            TerrainSurfaceType.SandGravel
        );

        TerrainLayer rockLayer = CreateDetailedTerrainLayer(
            layerFolder + "/TL_HillRock.terrainlayer",
            texFolder + "/Tex_HillRock.png",
            texFolder + "/Tex_HillRock_N.png",
            new Color(0.28f, 0.29f, 0.27f),
            new Color(0.45f, 0.44f, 0.40f),
            new Color(0.36f, 0.34f, 0.30f),
            9.0f,
            TerrainSurfaceType.Rock
        );

        data.terrainLayers = new TerrainLayer[]
        {
            grassLayer,
            forestSoilLayer,
            shoreSandLayer,
            rockLayer
        };

        int res = data.alphamapResolution;
        float[,,] map = new float[res, res, 4];

        Vector3 lakeLocal = GetLakeLocalCenter();
        Vector2 lakeRad = GetLakeRadii();
        Vector3 campLocal = GetCampLocalCenter();

        float meadowNormY = 6.2f / TERRAIN_HEIGHT;

        float lakeNormX = lakeLocal.x / TERRAIN_WIDTH;
        float lakeNormZ = lakeLocal.z / TERRAIN_DEPTH;
        float lakeRadNormX = lakeRad.x / TERRAIN_WIDTH;
        float lakeRadNormZ = lakeRad.y / TERRAIN_DEPTH;

        float campNormX = campLocal.x / TERRAIN_WIDTH;
        float campNormZ = campLocal.z / TERRAIN_DEPTH;

        for (int z = 0; z < res; z++)
        {
            float nz = (float)z / (res - 1);

            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1);

                float h = data.GetInterpolatedHeight(nx, nz) / TERRAIN_HEIGHT;
                float steep = data.GetSteepness(nx, nz);

                float shoreWarp = (Mathf.PerlinNoise(nx * 5f + 3.2f, nz * 5f + 4.9f) - 0.5f) * 0.11f;
                float fineEdgeNoise = (Mathf.PerlinNoise(nx * 26f + 1.4f, nz * 26f + 8.2f) - 0.5f) * 0.06f;

                float lx = (nx - lakeNormX) / lakeRadNormX;
                float lz = (nz - lakeNormZ) / lakeRadNormZ;
                float lakeDist = Mathf.Sqrt(lx * lx + lz * lz) + shoreWarp;

                float sandT = Mathf.InverseLerp(1.26f + fineEdgeNoise, 1.04f, lakeDist);
                float shoreW = Mathf.SmoothStep(0f, 1f, sandT);

                if (h > meadowNormY + 0.018f)
                {
                    shoreW *= Mathf.InverseLerp(meadowNormY + 0.045f, meadowNormY + 0.018f, h);
                }

                float patchMacro = Mathf.PerlinNoise(nx * 9.5f + 4.1f, nz * 9.5f + 2.7f);
                float patchMicro = Mathf.PerlinNoise(nx * 28f + 11.3f, nz * 28f + 6.9f) * 0.35f;
                float forestPatch = Mathf.Clamp01((patchMacro + patchMicro - 0.52f) * 2.1f);

                float hillFactor = Mathf.SmoothStep(meadowNormY - 0.002f, meadowNormY + 0.06f, h);
                float soilW = Mathf.Clamp01(forestPatch * (0.35f + hillFactor * 0.55f));

                float dCamp = Vector2.Distance(new Vector2(nx, nz), new Vector2(campNormX, campNormZ));
                if (dCamp < 0.022f)
                {
                    float campSoil = Mathf.SmoothStep(0.022f, 0.006f, dCamp) * 0.72f;
                    soilW = Mathf.Max(soilW, campSoil);
                }

                float remain = Mathf.Clamp01(1f - shoreW);
                soilW *= remain;
                float grassW = Mathf.Max(0f, remain - soilW);

                float rockW = 0f;
                if (h > meadowNormY + 0.025f && steep > 22f)
                {
                    rockW = Mathf.Clamp01((steep - 22f) / 14f);
                    grassW *= (1f - rockW);
                    soilW *= (1f - rockW);
                    shoreW *= (1f - rockW);
                }

                float sum = Mathf.Max(0.0001f, grassW + soilW + shoreW + rockW);
                map[z, x, 0] = grassW / sum;
                map[z, x, 1] = soilW / sum;
                map[z, x, 2] = shoreW / sum;
                map[z, x, 3] = rockW / sum;
            }
        }

        data.SetAlphamaps(0, 0, map);
    }

    private static TerrainLayer CreateDetailedTerrainLayer(
        string layerPath,
        string albedoPngPath,
        string normalPngPath,
        Color colDark,
        Color colMid,
        Color colAccent,
        float tileSize,
        TerrainSurfaceType surfaceType)
    {
        if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath) != null)
            AssetDatabase.DeleteAsset(layerPath);

        int size = 512;
        Color[] albedoCols = new Color[size * size];
        float[,] heightField = new float[size, size];

        int seed = surfaceType == TerrainSurfaceType.Grass ? 101 :
                   surfaceType == TerrainSurfaceType.ForestFloor ? 202 :
                   surfaceType == TerrainSurfaceType.SandGravel ? 303 : 404;

        System.Random rng = new System.Random(seed);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nMacro = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                float nMed = Mathf.PerlinNoise(x * 0.12f + 5.7f, y * 0.12f + 2.3f);
                float nFine = Mathf.PerlinNoise(x * 0.45f + 11.2f, y * 0.45f + 8.6f);
                float grain = (float)rng.NextDouble();

                float hVal = 0.5f;
                Color pixelCol = colMid;

                if (surfaceType == TerrainSurfaceType.Grass)
                {
                    float bladeA = Mathf.PerlinNoise(x * 0.95f, y * 0.24f);
                    float bladeB = Mathf.PerlinNoise(x * 0.26f + 4.1f, y * 0.92f + 7.3f);
                    float blades = Mathf.Max(bladeA, bladeB);

                    hVal = nMed * 0.35f + blades * 0.45f + grain * 0.20f;
                    Color baseGrass = Color.Lerp(colDark, colMid, Mathf.Clamp01(nMacro * 0.55f + blades * 0.45f));
                    float dryMask = Mathf.SmoothStep(0.66f, 0.88f, nMed * 0.7f + nFine * 0.3f);
                    pixelCol = Color.Lerp(baseGrass, colAccent, dryMask * 0.65f);
                }
                else if (surfaceType == TerrainSurfaceType.ForestFloor)
                {
                    float twigs = Mathf.SmoothStep(0.74f, 0.92f, Mathf.PerlinNoise(x * 0.75f, y * 0.32f));
                    hVal = nMed * 0.4f + nFine * 0.35f + grain * 0.25f;
                    pixelCol = Color.Lerp(colDark, colMid, Mathf.Clamp01(nMacro * 0.6f + nFine * 0.4f));
                    pixelCol = Color.Lerp(pixelCol, colAccent, twigs * 0.75f);
                }
                else if (surfaceType == TerrainSurfaceType.SandGravel)
                {
                    float ripple = Mathf.Sin((x * 0.14f + nMacro * 4.5f)) * 0.5f + 0.5f;
                    float pebbles = grain > 0.93f ? 1f : 0f;

                    hVal = ripple * 0.35f + nFine * 0.35f + grain * 0.20f + pebbles * 0.35f;
                    pixelCol = Color.Lerp(colDark, colMid, Mathf.Clamp01(nMacro * 0.65f + ripple * 0.35f));
                    pixelCol = Color.Lerp(pixelCol, colAccent, Mathf.Max(pebbles * 0.85f, Mathf.SmoothStep(0.55f, 0.85f, nFine) * 0.45f));
                }
                else
                {
                    float crack = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 2f;
                    hVal = nMacro * 0.5f + nFine * 0.3f + crack * 0.2f;
                    pixelCol = Color.Lerp(colDark, colMid, Mathf.Clamp01(nMacro * 0.5f + nFine * 0.5f));
                    pixelCol = Color.Lerp(pixelCol, colAccent, Mathf.SmoothStep(0.6f, 0.9f, nFine) * 0.4f);
                }

                heightField[y, x] = hVal;
                albedoCols[y * size + x] = pixelCol;
            }
        }

        Texture2D albedoTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        albedoTex.SetPixels(albedoCols);
        albedoTex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), albedoPngPath), albedoTex.EncodeToPNG());
        Object.DestroyImmediate(albedoTex);

        Color[] normalCols = new Color[size * size];
        float bumpStrength = surfaceType == TerrainSurfaceType.Rock ? 3.2f :
                             surfaceType == TerrainSurfaceType.SandGravel ? 2.4f : 1.9f;

        for (int y = 0; y < size; y++)
        {
            int ym = (y - 1 + size) % size;
            int yp = (y + 1) % size;

            for (int x = 0; x < size; x++)
            {
                int xm = (x - 1 + size) % size;
                int xp = (x + 1) % size;

                float dX = (heightField[y, xp] - heightField[y, xm]) * bumpStrength;
                float dY = (heightField[yp, x] - heightField[ym, x]) * bumpStrength;
                Vector3 n = new Vector3(-dX, -dY, 1f).normalized;

                normalCols[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        }

        Texture2D normalTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        normalTex.SetPixels(normalCols);
        normalTex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), normalPngPath), normalTex.EncodeToPNG());
        Object.DestroyImmediate(normalTex);

        AssetDatabase.ImportAsset(albedoPngPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(normalPngPath, ImportAssetOptions.ForceUpdate);

        TextureImporter tiAlbedo = AssetImporter.GetAtPath(albedoPngPath) as TextureImporter;
        if (tiAlbedo != null)
        {
            tiAlbedo.wrapMode = TextureWrapMode.Repeat;
            tiAlbedo.anisoLevel = 8;
            tiAlbedo.SaveAndReimport();
        }

        TextureImporter tiNormal = AssetImporter.GetAtPath(normalPngPath) as TextureImporter;
        if (tiNormal != null)
        {
            tiNormal.textureType = TextureImporterType.NormalMap;
            tiNormal.wrapMode = TextureWrapMode.Repeat;
            tiNormal.anisoLevel = 8;
            tiNormal.SaveAndReimport();
        }

        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPngPath);
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPngPath);
        layer.normalScale = 1.0f;
        layer.tileSize = new Vector2(tileSize, tileSize);

        AssetDatabase.CreateAsset(layer, layerPath);
        return layer;
    }

    private static void BuildCrystalRealisticLake(Terrain terrain)
    {
        Vector3 worldCenter = terrain.transform.position + GetLakeLocalCenter();
        Vector2 rad = GetLakeRadii();

        GameObject lakeGo = new GameObject("CampLake_Water");
        lakeGo.transform.position = worldCenter;
        lakeGo.transform.localScale = Vector3.one;

        Undo.RegisterCreatedObjectUndo(lakeGo, "Create Lake");

        MeshFilter mf = lakeGo.AddComponent<MeshFilter>();
        MeshRenderer mr = lakeGo.AddComponent<MeshRenderer>();

        mf.sharedMesh = CreateFeatheredLakeMesh(rad.x * 1.12f, rad.y * 1.12f, 160, 80);
        mr.sharedMaterial = CreateCustomCrystalWaterMaterial();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        LakeWaveMotion wave = lakeGo.AddComponent<LakeWaveMotion>();
        wave.amplitude = 0.035f;
        wave.frequency = 0.42f;
        wave.speed = 1.45f;
    }

    private static Material CreateCustomCrystalWaterMaterial()
    {
        string baseFolder = "Assets/GeneratedCamp";
        string shaderFolder = baseFolder + "/Shaders";

        if (!AssetDatabase.IsValidFolder(baseFolder))
            AssetDatabase.CreateFolder("Assets", "GeneratedCamp");

        if (!AssetDatabase.IsValidFolder(shaderFolder))
            AssetDatabase.CreateFolder(baseFolder, "Shaders");

        string shaderPath = shaderFolder + "/CrystalLakeWater.shader";

        string shaderCode = @"Shader ""Custom/CrystalLakeWater""
{
    Properties
    {
        _ShallowColor (""Shallow Water Color"", Color) = (0.06, 0.52, 0.64, 0.62)
        _DeepColor (""Deep Water Color"", Color) = (0.015, 0.22, 0.44, 0.92)
        _WaveCrestColor (""Wave Crest Color"", Color) = (0.36, 0.82, 0.94, 1.0)
        _SkyReflectColor (""Sky Reflection Color"", Color) = (0.45, 0.76, 0.96, 1.0)
        _WaveScale (""Wave Scale"", Float) = 0.36
        _WaveSpeed (""Wave Speed"", Float) = 0.68
        _SparkleIntensity (""Sun Sparkle"", Float) = 2.0
    }

    SubShader
    {
        Tags
        {
            ""RenderType""=""Transparent""
            ""Queue""=""Transparent""
            ""RenderPipeline""=""UniversalPipeline""
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name ""ForwardLit""
            Tags { ""LightMode""=""UniversalForward"" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl""

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _WaveCrestColor;
                float4 _SkyReflectColor;
                float _WaveScale;
                float _WaveSpeed;
                float _SparkleIntensity;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbmWater(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);

                for (int i = 0; i < 4; i++)
                {
                    v += amp * vnoise(p);
                    p = mul(rot, p) * 2.08;
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.positionWS.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;

                float eps = 0.065;
                float hC = fbmWater(uv + float2(t, t * 0.65)) + fbmWater(uv * 1.48 - float2(t * 0.85, -t * 0.55));
                float hX = fbmWater(uv + float2(eps + t, t * 0.65)) + fbmWater((uv + float2(eps, 0.0)) * 1.48 - float2(t * 0.85, -t * 0.55));
                float hZ = fbmWater(uv + float2(t, eps + t * 0.65)) + fbmWater((uv + float2(0.0, eps)) * 1.48 - float2(t * 0.85, -t * 0.55));

                float3 N = normalize(float3((hC - hX) * 2.4, 1.0, (hC - hZ) * 2.4));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.0);
                float depthFactor = saturate(IN.color.a * 1.3);

                float3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                float waveRidge = smoothstep(0.86, 1.30, hC);
                waterBody = lerp(waterBody, _WaveCrestColor.rgb, waveRidge * 0.34);

                float3 finalCol = lerp(waterBody, _SkyReflectColor.rgb, fresnel * 0.52);

                float spec = pow(saturate(dot(N, H)), 100.0) * _SparkleIntensity;
                finalCol += mainLight.color * spec;

                float shoreWave = sin(IN.color.a * 26.0 - _Time.y * 2.3) * 0.5 + 0.5;
                float shoreFoam = smoothstep(0.20, 0.03, IN.color.a) * smoothstep(0.0, 0.04, IN.color.a) * shoreWave;
                finalCol = lerp(finalCol, float3(0.94, 0.98, 1.0), shoreFoam * 0.42);

                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthFactor) * smoothstep(0.0, 0.15, IN.color.a);
                return half4(finalCol, saturate(alpha));
            }
            ENDHLSL
        }
    }
}";

        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), shaderPath), shaderCode);
        AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceUpdate);

        Shader customWaterShader = Shader.Find("Custom/CrystalLakeWater");
        Material mat;

        if (customWaterShader != null && customWaterShader.isSupported)
        {
            mat = new Material(customWaterShader);
        }
        else
        {
            mat = CloneActivePipelineLitMaterial();
            Color fallbackAqua = new Color(0.03f, 0.38f, 0.58f, 0.85f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackAqua);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.96f);
        }

        string matPath = baseFolder + "/CrystalLakeWater.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null)
            AssetDatabase.DeleteAsset(matPath);

        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    private static void BuildHeroCampsiteWithCampers(Terrain terrain)
    {
        Vector3 lakeWorld = terrain.transform.position + GetLakeLocalCenter();
        Vector3 campLocal = GetCampLocalCenter();

        float groundY = SampleTerrainHeight(
            terrain,
            terrain.transform.position.x + campLocal.x,
            terrain.transform.position.z + campLocal.z
        );

        Vector3 campWorld = new Vector3(
            terrain.transform.position.x + campLocal.x,
            groundY,
            terrain.transform.position.z + campLocal.z
        );

        GameObject root = new GameObject("CampSite_Group");
        root.transform.position = campWorld;

        Vector3 lookDir = (lakeWorld + new Vector3(0f, 0f, 14f)) - campWorld;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.001f)
            root.transform.rotation = Quaternion.LookRotation(lookDir.normalized);

        Undo.RegisterCreatedObjectUndo(root, "Create Hero Campsite");

        Material tentOrange = CreatePipelineLitMaterial(new Color(0.90f, 0.42f, 0.12f), 0.22f);
        Material tentDarkInner = CreatePipelineLitMaterial(new Color(0.12f, 0.09f, 0.07f), 0.1f);
        Material woodMat = CreatePipelineLitMaterial(new Color(0.32f, 0.19f, 0.09f), 0.18f);
        Material stoneMat = CreatePipelineLitMaterial(new Color(0.42f, 0.41f, 0.39f), 0.25f);

        GameObject tent = new GameObject("CampingTent");
        tent.transform.SetParent(root.transform);
        tent.transform.localPosition = new Vector3(-3.8f, 0f, 0.6f);
        tent.transform.localRotation = Quaternion.Euler(0f, 36f, 0f);
        SnapTransformToTerrain(terrain, tent.transform, 0f);

        CreateBoxPart(tent.transform, "TentSide_L", new Vector3(-0.74f, 0.96f, 0f), new Vector3(0.08f, 2.15f, 3.1f), new Vector3(0f, 0f, -35f), tentOrange);
        CreateBoxPart(tent.transform, "TentSide_R", new Vector3(0.74f, 0.96f, 0f), new Vector3(0.08f, 2.15f, 3.1f), new Vector3(0f, 0f, 35f), tentOrange);
        CreateBoxPart(tent.transform, "TentBack", new Vector3(0f, 0.85f, -1.48f), new Vector3(1.65f, 1.7f, 0.08f), Vector3.zero, tentOrange);
        CreateBoxPart(tent.transform, "TentInteriorShadow", new Vector3(0f, 0.72f, -0.2f), new Vector3(1.3f, 1.4f, 2.2f), Vector3.zero, tentDarkInner);

        float[] logAngles = { -140f, -45f, 35f, 140f };
        Transform[] benchLogs = new Transform[logAngles.Length];

        for (int i = 0; i < logAngles.Length; i++)
        {
            float radA = logAngles[i] * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(radA) * 2.65f, 0.19f, Mathf.Sin(radA) * 2.65f);

            GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            log.name = $"BenchLog_{i + 1}";
            log.transform.SetParent(root.transform);
            log.transform.localPosition = pos;
            log.transform.localScale = new Vector3(0.40f, 0.95f, 0.40f);
            log.transform.localRotation = Quaternion.Euler(0f, -logAngles[i], 90f);
            log.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            SnapTransformToTerrain(terrain, log.transform, 0.19f);

            benchLogs[i] = log.transform;
        }

        CreateAnatomicalCamper(terrain, root.transform, "Camper_1", benchLogs[0].position,
            new Color(0.84f, 0.22f, 0.16f), new Color(0.16f, 0.22f, 0.32f), new Color(0.14f, 0.09f, 0.06f), 0, 0.0f);

        CreateAnatomicalCamper(terrain, root.transform, "Camper_2", benchLogs[1].position,
            new Color(0.14f, 0.46f, 0.58f), new Color(0.34f, 0.30f, 0.24f), new Color(0.08f, 0.08f, 0.09f), 1, 1.5f);

        CreateAnatomicalCamper(terrain, root.transform, "Camper_3", benchLogs[2].position,
            new Color(0.88f, 0.64f, 0.16f), new Color(0.18f, 0.20f, 0.23f), new Color(0.26f, 0.15f, 0.08f), 2, 3.1f);

        GameObject fireRoot = new GameObject("Campfire");
        fireRoot.transform.SetParent(root.transform);
        fireRoot.transform.localPosition = Vector3.zero;
        SnapTransformToTerrain(terrain, fireRoot.transform, 0f);

        System.Random rockRng = new System.Random(77);
        int stoneCount = 14;

        for (int i = 0; i < stoneCount; i++)
        {
            float a = (i / (float)stoneCount) * Mathf.PI * 2f;
            float r = 0.88f + (float)(rockRng.NextDouble() - 0.5f) * 0.1f;

            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stone.name = $"FireRingStone_{i + 1}";
            stone.transform.SetParent(fireRoot.transform);
            stone.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0.11f, Mathf.Sin(a) * r);
            stone.transform.localScale = new Vector3(
                0.30f + (float)rockRng.NextDouble() * 0.12f,
                0.24f + (float)rockRng.NextDouble() * 0.06f,
                0.28f + (float)rockRng.NextDouble() * 0.12f
            );
            stone.transform.localRotation = Quaternion.Euler(0f, (float)rockRng.NextDouble() * 360f, 0f);
            stone.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
            SnapTransformToTerrain(terrain, stone.transform, 0.10f);
        }

        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stick.name = $"Firewood_{i + 1}";
            stick.transform.SetParent(fireRoot.transform);
            stick.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.24f, 0.24f, Mathf.Sin(a) * 0.24f);
            stick.transform.localScale = new Vector3(0.11f, 0.56f, 0.11f);
            stick.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 36f, i * 45f, Mathf.Cos(a) * 36f);
            stick.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        }

        GameObject embers = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        embers.name = "GlowingEmbers";
        embers.transform.SetParent(fireRoot.transform);
        embers.transform.localPosition = new Vector3(0f, 0.24f, 0f);
        embers.transform.localScale = new Vector3(0.58f, 0.24f, 0.58f);
        embers.GetComponent<MeshRenderer>().sharedMaterial = CreatePipelineEmissiveMaterial(new Color(1f, 0.42f, 0.05f), 3.2f);

        GameObject flameGo = new GameObject("FlameParticles");
        flameGo.transform.SetParent(fireRoot.transform);
        flameGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);

        ParticleSystem flamePs = flameGo.AddComponent<ParticleSystem>();
        ParticleSystemRenderer flameRenderer = flameGo.GetComponent<ParticleSystemRenderer>();
        flameRenderer.sharedMaterial = CreatePersistentParticleMaterial("Tex_FlameParticle.png", new Color(1f, 0.62f, 0.14f, 0.95f));

        var fMain = flamePs.main;
        fMain.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        fMain.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
        fMain.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
        fMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.82f, 0.24f, 0.96f),
            new Color(1f, 0.36f, 0.04f, 0.88f)
        );
        fMain.gravityModifier = -0.14f;

        var fEmit = flamePs.emission;
        fEmit.rateOverTime = 34f;

        var fShape = flamePs.shape;
        fShape.shapeType = ParticleSystemShapeType.Cone;
        fShape.angle = 13f;
        fShape.radius = 0.26f;

        GameObject smokeGo = new GameObject("SmokeParticles");
        smokeGo.transform.SetParent(fireRoot.transform);
        smokeGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);

        ParticleSystem smokePs = smokeGo.AddComponent<ParticleSystem>();
        ParticleSystemRenderer smokeRenderer = smokeGo.GetComponent<ParticleSystemRenderer>();
        smokeRenderer.sharedMaterial = CreatePersistentParticleMaterial("Tex_SmokeParticle.png", new Color(0.80f, 0.82f, 0.84f, 0.24f));

        var sMain = smokePs.main;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.58f, 1.30f);
        sMain.startColor = new Color(0.84f, 0.86f, 0.88f, 0.22f);

        var sEmit = smokePs.emission;
        sEmit.rateOverTime = 9f;

        var sShape = smokePs.shape;
        sShape.shapeType = ParticleSystemShapeType.Cone;
        sShape.angle = 16f;
        sShape.radius = 0.26f;

        GameObject lightGo = new GameObject("CampfireLight");
        lightGo.transform.SetParent(fireRoot.transform);
        lightGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);

        Light pointLight = lightGo.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1f, 0.58f, 0.20f);
        pointLight.intensity = 5.4f;
        pointLight.range = 15f;

        CampfireFlickerLight flicker = lightGo.AddComponent<CampfireFlickerLight>();
        flicker.targetLight = pointLight;
        flicker.baseIntensity = 5.4f;
    }

    private static void CreateAnatomicalCamper(
        Terrain terrain, Transform parent, string name, Vector3 logWorldPos,
        Color jacketColor, Color pantsColor, Color hairColor,
        int camperRole, float phaseOffset)
    {
        float groundY = SampleTerrainHeight(terrain, logWorldPos.x, logWorldPos.z);

        GameObject person = new GameObject(name);
        person.transform.SetParent(parent);
        person.transform.position = new Vector3(logWorldPos.x, groundY + 0.42f, logWorldPos.z);

        Vector3 toFire = parent.position - person.transform.position;
        toFire.y = 0f;
        if (toFire.sqrMagnitude > 0.001f)
            person.transform.rotation = Quaternion.LookRotation(toFire.normalized);

        Material skinMat = CreatePipelineLitMaterial(new Color(0.93f, 0.74f, 0.59f), 0.24f);
        Material jacketMat = CreatePipelineLitMaterial(jacketColor, 0.22f);
        Material collarMat = CreatePipelineLitMaterial(jacketColor * 0.75f, 0.20f);
        Material pantsMat = CreatePipelineLitMaterial(pantsColor, 0.18f);
        Material hairMat = CreatePipelineLitMaterial(hairColor, 0.20f);
        Material eyeMat = CreatePipelineLitMaterial(new Color(0.08f, 0.08f, 0.09f), 0.6f);
        Material bootMat = CreatePipelineLitMaterial(new Color(0.22f, 0.14f, 0.08f), 0.25f);
        Material stickMat = CreatePipelineLitMaterial(new Color(0.45f, 0.28f, 0.12f), 0.15f);
        Material marshmallowMat = CreatePipelineLitMaterial(new Color(0.98f, 0.94f, 0.84f), 0.30f);

        GameObject pelvis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        pelvis.name = "Pelvis";
        pelvis.transform.SetParent(person.transform);
        pelvis.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        pelvis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        pelvis.transform.localScale = new Vector3(0.20f, 0.16f, 0.22f);
        pelvis.GetComponent<MeshRenderer>().sharedMaterial = pantsMat;

        GameObject spineLower = new GameObject("SpineLowerPivot");
        spineLower.transform.SetParent(person.transform);
        spineLower.transform.localPosition = new Vector3(0f, 0.09f, 0f);
        spineLower.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

        GameObject abdomen = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        abdomen.name = "Abdomen";
        abdomen.transform.SetParent(spineLower.transform);
        abdomen.transform.localPosition = new Vector3(0f, 0.13f, 0f);
        abdomen.transform.localScale = new Vector3(0.29f, 0.15f, 0.20f);
        abdomen.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject chestPivot = new GameObject("ChestPivot");
        chestPivot.transform.SetParent(spineLower.transform);
        chestPivot.transform.localPosition = new Vector3(0f, 0.24f, 0f);
        chestPivot.transform.localRotation = Quaternion.identity;

        GameObject chestMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        chestMesh.name = "Chest";
        chestMesh.transform.SetParent(chestPivot.transform);
        chestMesh.transform.localPosition = new Vector3(0f, 0.13f, 0.01f);
        chestMesh.transform.localScale = new Vector3(0.35f, 0.17f, 0.22f);
        chestMesh.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        collar.name = "Collar";
        collar.transform.SetParent(chestPivot.transform);
        collar.transform.localPosition = new Vector3(0f, 0.27f, 0.01f);
        collar.transform.localScale = new Vector3(0.16f, 0.03f, 0.16f);
        collar.GetComponent<MeshRenderer>().sharedMaterial = collarMat;

        GameObject neckPivot = new GameObject("NeckPivot");
        neckPivot.transform.SetParent(chestPivot.transform);
        neckPivot.transform.localPosition = new Vector3(0f, 0.29f, 0.01f);

        GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        neck.name = "Neck";
        neck.transform.SetParent(neckPivot.transform);
        neck.transform.localPosition = new Vector3(0f, 0.035f, 0f);
        neck.transform.localScale = new Vector3(0.105f, 0.045f, 0.105f);
        neck.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

        GameObject headPivot = new GameObject("HeadPivot");
        headPivot.transform.SetParent(neckPivot.transform);
        headPivot.transform.localPosition = new Vector3(0f, 0.075f, 0f);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(headPivot.transform);
        head.transform.localPosition = new Vector3(0f, 0.105f, 0.01f);
        head.transform.localScale = new Vector3(0.205f, 0.235f, 0.22f);
        head.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

        GameObject hairBack = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hairBack.name = "HairBack";
        hairBack.transform.SetParent(headPivot.transform);
        hairBack.transform.localPosition = new Vector3(0f, 0.125f, -0.015f);
        hairBack.transform.localScale = new Vector3(0.22f, 0.225f, 0.235f);
        hairBack.GetComponent<MeshRenderer>().sharedMaterial = hairMat;

        GameObject hairFront = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hairFront.name = "HairFront";
        hairFront.transform.SetParent(headPivot.transform);
        hairFront.transform.localPosition = new Vector3(0f, 0.19f, 0.045f);
        hairFront.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        hairFront.transform.localScale = new Vector3(0.19f, 0.08f, 0.15f);
        hairFront.GetComponent<MeshRenderer>().sharedMaterial = hairMat;

        for (int e = -1; e <= 1; e += 2)
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = e < 0 ? "Eye_L" : "Eye_R";
            eye.transform.SetParent(headPivot.transform);
            eye.transform.localPosition = new Vector3(e * 0.042f, 0.115f, 0.108f);
            eye.transform.localScale = new Vector3(0.022f, 0.022f, 0.018f);
            eye.GetComponent<MeshRenderer>().sharedMaterial = eyeMat;
        }

        GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        nose.name = "Nose";
        nose.transform.SetParent(headPivot.transform);
        nose.transform.localPosition = new Vector3(0f, 0.095f, 0.118f);
        nose.transform.localScale = new Vector3(0.024f, 0.032f, 0.028f);
        nose.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

        float[] sideSigns = { -1f, 1f };

        for (int s = 0; s < sideSigns.Length; s++)
        {
            float side = sideSigns[s];
            float xOff = side * 0.105f;

            GameObject thigh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            thigh.name = side < 0 ? "Thigh_L" : "Thigh_R";
            thigh.transform.SetParent(person.transform);
            thigh.transform.localPosition = new Vector3(xOff, 0.02f, 0.21f);
            thigh.transform.localRotation = Quaternion.Euler(84f, side * 5f, 0f);
            thigh.transform.localScale = new Vector3(0.135f, 0.20f, 0.135f);
            thigh.GetComponent<MeshRenderer>().sharedMaterial = pantsMat;

            GameObject knee = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knee.name = side < 0 ? "Knee_L" : "Knee_R";
            knee.transform.SetParent(person.transform);
            knee.transform.localPosition = new Vector3(xOff * 1.05f, 0.005f, 0.40f);
            knee.transform.localScale = new Vector3(0.125f, 0.125f, 0.125f);
            knee.GetComponent<MeshRenderer>().sharedMaterial = pantsMat;

            GameObject calf = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            calf.name = side < 0 ? "Calf_L" : "Calf_R";
            calf.transform.SetParent(person.transform);
            calf.transform.localPosition = new Vector3(xOff * 1.08f, -0.18f, 0.43f);
            calf.transform.localRotation = Quaternion.Euler(8f, side * 5f, 0f);
            calf.transform.localScale = new Vector3(0.115f, 0.19f, 0.115f);
            calf.GetComponent<MeshRenderer>().sharedMaterial = pantsMat;

            GameObject boot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            boot.name = side < 0 ? "Boot_L" : "Boot_R";
            boot.transform.SetParent(person.transform);
            boot.transform.localPosition = new Vector3(xOff * 1.1f, -0.37f, 0.49f);
            boot.transform.localRotation = Quaternion.Euler(90f, side * 7f, 0f);
            boot.transform.localScale = new Vector3(0.115f, 0.125f, 0.095f);
            boot.GetComponent<MeshRenderer>().sharedMaterial = bootMat;
        }

        Transform leftShoulder = BuildArticulatedArm(
            chestPivot.transform, -1f, camperRole,
            jacketMat, skinMat, out Transform leftElbow, out _
        );

        Transform rightShoulder = BuildArticulatedArm(
            chestPivot.transform, 1f, camperRole,
            jacketMat, skinMat, out Transform rightElbow, out Transform rightHand
        );

        if (camperRole == 2 && rightHand != null)
        {
            GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stick.name = "RoastingStick";
            stick.transform.SetParent(rightHand);
            stick.transform.localPosition = new Vector3(0f, -0.45f, 0.28f);
            stick.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            stick.transform.localScale = new Vector3(0.024f, 0.62f, 0.024f);
            stick.GetComponent<MeshRenderer>().sharedMaterial = stickMat;

            GameObject marshmallow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marshmallow.name = "Marshmallow";
            marshmallow.transform.SetParent(rightHand);
            marshmallow.transform.localPosition = new Vector3(0f, -0.94f, 0.58f);
            marshmallow.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            marshmallow.transform.localScale = new Vector3(0.075f, 0.055f, 0.075f);
            marshmallow.GetComponent<MeshRenderer>().sharedMaterial = marshmallowMat;
        }

        CamperIdleAnimation anim = person.AddComponent<CamperIdleAnimation>();
        anim.spineLowerTransform = spineLower.transform;
        anim.chestTransform = chestPivot.transform;
        anim.neckTransform = neckPivot.transform;
        anim.headTransform = headPivot.transform;
        anim.leftShoulderTransform = leftShoulder;
        anim.rightShoulderTransform = rightShoulder;
        anim.leftElbowTransform = leftElbow;
        anim.rightElbowTransform = rightElbow;
        anim.camperRole = camperRole;
        anim.phaseOffset = phaseOffset;
    }

    private static Transform BuildArticulatedArm(
        Transform chestPivot, float side, int camperRole,
        Material jacketMat, Material skinMat,
        out Transform elbowPivot, out Transform handTransform)
    {
        bool isRight = side > 0f;
        string tag = isRight ? "R" : "L";

        GameObject shoulder = new GameObject($"ShoulderPivot_{tag}");
        shoulder.transform.SetParent(chestPivot);
        shoulder.transform.localPosition = new Vector3(side * 0.19f, 0.22f, 0.01f);

        if (camperRole == 0)
            shoulder.transform.localRotation = Quaternion.Euler(-42f, side * -12f, side * 12f);
        else if (camperRole == 1 && isRight)
            shoulder.transform.localRotation = Quaternion.Euler(-48f, -15f, 18f);
        else if (camperRole == 2 && isRight)
            shoulder.transform.localRotation = Quaternion.Euler(-38f, -8f, 10f);
        else
            shoulder.transform.localRotation = Quaternion.Euler(-22f, 0f, side * 12f);

        GameObject shoulderCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shoulderCap.name = $"ShoulderCap_{tag}";
        shoulderCap.transform.SetParent(shoulder.transform);
        shoulderCap.transform.localPosition = Vector3.zero;
        shoulderCap.transform.localScale = new Vector3(0.11f, 0.11f, 0.11f);
        shoulderCap.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject upperArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        upperArm.name = $"UpperArm_{tag}";
        upperArm.transform.SetParent(shoulder.transform);
        upperArm.transform.localPosition = new Vector3(0f, -0.12f, 0f);
        upperArm.transform.localScale = new Vector3(0.095f, 0.13f, 0.095f);
        upperArm.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject elbow = new GameObject($"ElbowPivot_{tag}");
        elbow.transform.SetParent(shoulder.transform);
        elbow.transform.localPosition = new Vector3(0f, -0.24f, 0f);
        elbow.transform.localRotation = Quaternion.Euler(-48f, side * -10f, 0f);

        GameObject elbowCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        elbowCap.name = $"ElbowCap_{tag}";
        elbowCap.transform.SetParent(elbow.transform);
        elbowCap.transform.localPosition = Vector3.zero;
        elbowCap.transform.localScale = new Vector3(0.095f, 0.095f, 0.095f);
        elbowCap.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject forearm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        forearm.name = $"Forearm_{tag}";
        forearm.transform.SetParent(elbow.transform);
        forearm.transform.localPosition = new Vector3(0f, -0.11f, 0f);
        forearm.transform.localScale = new Vector3(0.085f, 0.12f, 0.085f);
        forearm.GetComponent<MeshRenderer>().sharedMaterial = jacketMat;

        GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hand.name = $"Hand_{tag}";
        hand.transform.SetParent(elbow.transform);
        hand.transform.localPosition = new Vector3(0f, -0.23f, 0.01f);
        hand.transform.localScale = new Vector3(0.075f, 0.085f, 0.09f);
        hand.GetComponent<MeshRenderer>().sharedMaterial = skinMat;

        elbowPivot = elbow.transform;
        handTransform = hand.transform;
        return shoulder.transform;
    }

    private static void SnapTransformToTerrain(Terrain terrain, Transform target, float yOffset)
    {
        Vector3 p = target.position;
        p.y = SampleTerrainHeight(terrain, p.x, p.z) + yOffset;
        target.position = p;
    }

    private static void BuildShorelineRocksAndGrassTufts(Terrain terrain)
    {
        Vector3 lakeWorld = terrain.transform.position + GetLakeLocalCenter();
        Vector2 rad = GetLakeRadii();
        Vector3 campWorld = terrain.transform.position + GetCampLocalCenter();

        GameObject rockGroup = new GameObject("ShorelineRocks_Group");
        Undo.RegisterCreatedObjectUndo(rockGroup, "Create Shoreline Rocks and Grass");

        Material boulderMat = CreatePipelineLitMaterial(new Color(0.48f, 0.43f, 0.35f), 0.25f);
        Material grassBladeMat = CreatePipelineLitMaterial(new Color(0.18f, 0.38f, 0.12f), 0.15f);
        Material flowerYellowMat = CreatePipelineLitMaterial(new Color(1.0f, 0.78f, 0.12f), 0.2f);
        Material flowerPinkMat = CreatePipelineLitMaterial(new Color(0.95f, 0.28f, 0.48f), 0.2f);
        Material flowerWhiteMat = CreatePipelineLitMaterial(new Color(1.0f, 0.95f, 0.82f), 0.2f);
        Material flowerCenterMat = CreatePipelineLitMaterial(new Color(0.95f, 0.48f, 0.04f), 0.2f);

        Material[] flowerMaterials = { flowerYellowMat, flowerPinkMat, flowerWhiteMat };
        System.Random rng = new System.Random(305);

        int placed = 0;

        for (int i = 0; i < 64; i++)
        {
            float ang = (i / 64f) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.15f;
            float distScale = 1.03f + (float)rng.NextDouble() * 0.16f;

            float x = lakeWorld.x + Mathf.Cos(ang) * rad.x * distScale;
            float z = lakeWorld.z + Mathf.Sin(ang) * rad.y * distScale;

            if (Vector2.Distance(new Vector2(x, z), new Vector2(campWorld.x, campWorld.z)) < 6f)
                continue;

            float y = SampleTerrainHeight(terrain, x, z);

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = $"ShoreBoulder_{placed + 1}";
            rock.transform.SetParent(rockGroup.transform);
            rock.transform.position = new Vector3(x, y + 0.05f, z);
            rock.transform.rotation = Quaternion.Euler(
                (float)rng.NextDouble() * 25f,
                (float)rng.NextDouble() * 360f,
                (float)rng.NextDouble() * 25f
            );
            rock.transform.localScale = new Vector3(
                0.65f + (float)rng.NextDouble() * 1.15f,
                0.38f + (float)rng.NextDouble() * 0.48f,
                0.65f + (float)rng.NextDouble() * 1.15f
            );
            rock.GetComponent<MeshRenderer>().sharedMaterial = boulderMat;
            Object.DestroyImmediate(rock.GetComponent<Collider>());
            placed++;
        }

        for (int g = 0; g < 360; g++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rScale = 1.24f + (float)rng.NextDouble() * 1.25f;

            float gx = lakeWorld.x + Mathf.Cos(ang) * rad.x * rScale;
            float gz = lakeWorld.z + Mathf.Sin(ang) * rad.y * rScale;

            if (gx < terrain.transform.position.x + 6f || gx > terrain.transform.position.x + TERRAIN_WIDTH - 6f ||
                gz < terrain.transform.position.z + 6f || gz > terrain.transform.position.z + TERRAIN_DEPTH - 6f)
                continue;

            if (Vector2.Distance(new Vector2(gx, gz), new Vector2(campWorld.x, campWorld.z)) < 4.8f)
                continue;

            float gy = SampleTerrainHeight(terrain, gx, gz);

            GameObject tuft = new GameObject($"GrassFlowerTuft_{g + 1}");
            tuft.transform.SetParent(rockGroup.transform);
            tuft.transform.position = new Vector3(gx, gy, gz);

            int bladeCount = 5 + rng.Next(0, 4);

            for (int b = 0; b < bladeCount; b++)
            {
                GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = $"GrassBlade_{b + 1}";
                blade.transform.SetParent(tuft.transform);
                blade.transform.localPosition = new Vector3(
                    (float)(rng.NextDouble() - 0.5) * 0.3f,
                    0.20f,
                    (float)(rng.NextDouble() - 0.5) * 0.3f
                );
                blade.transform.localRotation = Quaternion.Euler(
                    (float)(rng.NextDouble() - 0.5) * 30f,
                    (float)rng.NextDouble() * 360f,
                    (float)(rng.NextDouble() - 0.5) * 30f
                );
                blade.transform.localScale = new Vector3(0.035f, 0.35f + (float)rng.NextDouble() * 0.35f, 0.035f);
                blade.GetComponent<MeshRenderer>().sharedMaterial = grassBladeMat;
                Object.DestroyImmediate(blade.GetComponent<Collider>());
            }

            if (g % 3 == 0)
            {
                int flowerCount = 1 + rng.Next(0, 3);

                for (int f = 0; f < flowerCount; f++)
                {
                    GameObject flower = new GameObject($"Flower_{f + 1}");
                    flower.transform.SetParent(tuft.transform);
                    flower.transform.localPosition = new Vector3(
                        (float)(rng.NextDouble() - 0.5) * 0.35f,
                        0.35f + (float)rng.NextDouble() * 0.18f,
                        (float)(rng.NextDouble() - 0.5) * 0.35f
                    );

                    GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stem.name = "Stem";
                    stem.transform.SetParent(flower.transform);
                    stem.transform.localPosition = new Vector3(0f, -0.10f, 0f);
                    stem.transform.localScale = new Vector3(0.018f, 0.12f, 0.018f);
                    stem.GetComponent<MeshRenderer>().sharedMaterial = grassBladeMat;
                    Object.DestroyImmediate(stem.GetComponent<Collider>());

                    Material petalMat = flowerMaterials[rng.Next(0, flowerMaterials.Length)];

                    for (int p = 0; p < 5; p++)
                    {
                        float a = p * 72f * Mathf.Deg2Rad;
                        GameObject petal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        petal.name = $"Petal_{p + 1}";
                        petal.transform.SetParent(flower.transform);
                        petal.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.075f, 0.015f, Mathf.Sin(a) * 0.075f);
                        petal.transform.localScale = new Vector3(0.085f, 0.045f, 0.065f);
                        petal.GetComponent<MeshRenderer>().sharedMaterial = petalMat;
                        Object.DestroyImmediate(petal.GetComponent<Collider>());
                    }

                    GameObject center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    center.name = "FlowerCenter";
                    center.transform.SetParent(flower.transform);
                    center.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                    center.transform.localScale = new Vector3(0.055f, 0.045f, 0.055f);
                    center.GetComponent<MeshRenderer>().sharedMaterial = flowerCenterMat;
                    Object.DestroyImmediate(center.GetComponent<Collider>());
                }
            }

            WindSwayObject sway = tuft.AddComponent<WindSwayObject>();
            sway.swayAngle = 4.5f;
            sway.swaySpeed = 2.2f;
        }
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + t * ab);
    }

    private static List<GameObject> CollectValidPipelineTreePrefabs()
    {
        List<GameObject> result = new List<GameObject>();
        string[] searchFolders = { "Assets/TerrainSampleAssets", "Assets/VegetationSpawner" };
        List<string> existingFolders = new List<string>();

        foreach (string f in searchFolders)
        {
            if (AssetDatabase.IsValidFolder(f)) existingFolders.Add(f);
        }
        if (existingFolders.Count == 0) return result;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", existingFolders.ToArray());

        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            string lowerName = Path.GetFileNameWithoutExtension(path).ToLower();

            if (lowerName.Contains("grass") || lowerName.Contains("fern") || lowerName.Contains("bush") ||
                lowerName.Contains("shrub") || lowerName.Contains("plant") || lowerName.Contains("flower") ||
                lowerName.Contains("rock") || lowerName.Contains("stone") || lowerName.Contains("weed"))
                continue;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || renderers.Length == 0) continue;

            bool allValid = true;
            Bounds combinedBounds = new Bounds(prefab.transform.position, Vector3.zero);
            bool hasBounds = false;

            foreach (MeshRenderer r in renderers)
            {
                if (!hasBounds)
                {
                    combinedBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(r.bounds);
                }

                Material[] mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0)
                {
                    allValid = false;
                    break;
                }

                foreach (Material m in mats)
                {
                    if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("Error"))
                    {
                        allValid = false;
                        break;
                    }
                }
                if (!allValid) break;
            }

            if (allValid && hasBounds && combinedBounds.size.y >= 4f && combinedBounds.size.y <= 35f)
            {
                result.Add(prefab);
            }
        }

        return result;
    }

    private static GameObject CreateConicalPineTree(string name, Material trunkMat, Material leafMat)
    {
        GameObject tree = new GameObject(name);

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform);
        trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        trunk.transform.localScale = new Vector3(0.28f, 1.8f, 0.28f);
        trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;

        float[] yLevels = { 2.4f, 3.5f, 4.5f, 5.4f, 6.2f };
        float[] radii = { 1.65f, 1.32f, 1.0f, 0.68f, 0.38f };
        float[] tierHeights = { 1.6f, 1.45f, 1.3f, 1.15f, 1.0f };

        for (int i = 0; i < yLevels.Length; i++)
        {
            GameObject tier = new GameObject($"ConeTier_{i + 1}");
            tier.transform.SetParent(tree.transform);
            tier.transform.localPosition = new Vector3(0f, yLevels[i], 0f);

            MeshFilter mf = tier.AddComponent<MeshFilter>();
            MeshRenderer mr = tier.AddComponent<MeshRenderer>();

            mf.sharedMesh = CreateConeMesh(radii[i], tierHeights[i], 14);
            mr.sharedMaterial = leafMat;
        }

        return tree;
    }

    private static Mesh CreateConeMesh(float radius, float height, int segments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        verts.Add(new Vector3(0f, height, 0f));

        for (int i = 0; i <= segments; i++)
        {
            float a = (i / (float)segments) * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }

        for (int i = 1; i <= segments; i++)
        {
            tris.Add(0);
            tris.Add(i + 1);
            tris.Add(i);
        }

        Mesh m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        return m;
    }

    private static void BuildRealGreenForest(Terrain terrain)
    {
        Vector3 lakeWorld = terrain.transform.position + GetLakeLocalCenter();
        Vector2 lakeRad = GetLakeRadii();
        Vector3 campWorld = terrain.transform.position + GetCampLocalCenter();

        GameObject forestRoot = new GameObject("ScenicForest_Group");
        Undo.RegisterCreatedObjectUndo(forestRoot, "Create Scenic Forest");

        List<GameObject> validTreePrefabs = CollectValidPipelineTreePrefabs();

        Material trunkMat = CreatePipelineLitMaterial(new Color(0.28f, 0.18f, 0.10f), 0.12f);
        Material pineMatA = CreatePipelineLitMaterial(new Color(0.12f, 0.32f, 0.13f), 0.2f);
        Material pineMatB = CreatePipelineLitMaterial(new Color(0.16f, 0.39f, 0.15f), 0.2f);

        List<Vector2> placedXZ = new List<Vector2>();
        System.Random rng = new System.Random(2026);
        Vector3 tPos = terrain.transform.position;

        int targetTrees = 115;
        int attempts = 0;

        while (placedXZ.Count < targetTrees && attempts < 2600)
        {
            attempts++;

            float x = tPos.x + 8f + (float)rng.NextDouble() * (TERRAIN_WIDTH - 16f);
            float z = tPos.z + 8f + (float)rng.NextDouble() * (TERRAIN_DEPTH - 16f);

            float nxLake = (x - lakeWorld.x) / (lakeRad.x * 1.35f);
            float nzLake = (z - lakeWorld.z) / (lakeRad.y * 1.35f);
            if (nxLake * nxLake + nzLake * nzLake < 1f) continue;

            if (Vector2.Distance(new Vector2(x, z), new Vector2(campWorld.x, campWorld.z)) < 14.5f) continue;

            if (IsInsideCameraSightlineCorridor(new Vector2(x, z), new Vector2(campWorld.x, campWorld.z), new Vector2(lakeWorld.x, lakeWorld.z)))
                continue;

            if (GetTerrainSlopeDegrees(terrain, x, z) > 30f) continue;

            bool tooClose = false;
            Vector2 cand = new Vector2(x, z);
            for (int i = 0; i < placedXZ.Count; i++)
            {
                if (Vector2.Distance(placedXZ[i], cand) < 6.5f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            float y = SampleTerrainHeight(terrain, x, z);
            GameObject treeGo;

            if (validTreePrefabs.Count > 0)
            {
                GameObject chosen = validTreePrefabs[placedXZ.Count % validTreePrefabs.Count];
                treeGo = (GameObject)PrefabUtility.InstantiatePrefab(chosen, forestRoot.transform);
                treeGo.transform.position = new Vector3(x, y, z);
            }
            else
            {
                treeGo = CreateConicalPineTree(
                    $"ConiferPine_{placedXZ.Count + 1}",
                    trunkMat,
                    (placedXZ.Count % 2 == 0) ? pineMatA : pineMatB
                );
                treeGo.transform.SetParent(forestRoot.transform);
                treeGo.transform.position = new Vector3(x, y, z);
            }

            treeGo.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            float scale = 0.85f + (float)rng.NextDouble() * 0.45f;
            treeGo.transform.localScale *= scale;

            WindSwayObject sway = treeGo.AddComponent<WindSwayObject>();
            sway.swayAngle = 1.1f;
            sway.swaySpeed = 1.05f + (float)rng.NextDouble() * 0.4f;

            placedXZ.Add(cand);
        }
    }

    private static bool IsInsideCameraSightlineCorridor(Vector2 pt, Vector2 campXZ, Vector2 lakeXZ)
    {
        Vector2 camStartZone = campXZ + new Vector2(-10f, -18f);
        if (Vector2.Distance(pt, camStartZone) < 16f) return true;
        if (DistancePointToSegment(pt, camStartZone, campXZ) < 10.5f) return true;
        if (DistancePointToSegment(pt, campXZ, lakeXZ) < 10f) return true;
        return false;
    }

    private static void SetupCinematicTrailerCamera(Terrain terrain)
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(camGo, "Create Main Camera");
        }

        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.54f, 0.78f, 0.98f);

        if (Object.FindAnyObjectByType<AudioListener>() == null)
            Undo.AddComponent<AudioListener>(cam.gameObject);

        Vector3 campWorld = terrain.transform.position + GetCampLocalCenter();
        campWorld.y = SampleTerrainHeight(terrain, campWorld.x, campWorld.z);
        Vector3 lakeWorld = terrain.transform.position + GetLakeLocalCenter();

        Vector3 startPos = campWorld + new Vector3(-6.2f, 3.3f, -8.4f);
        startPos.y = Mathf.Max(startPos.y, SampleTerrainHeight(terrain, startPos.x, startPos.z) + 2.4f);
        Vector3 initialLook = Vector3.Lerp(campWorld + Vector3.up * 0.9f, lakeWorld + Vector3.up * 0.6f, 0.25f);

        Undo.RecordObject(cam.transform, "Set Trailer Camera Start");
        cam.transform.position = startPos;
        cam.transform.LookAt(initialLook);
        cam.fieldOfView = 54f;

        CinematicTrailerCamera director = cam.GetComponent<CinematicTrailerCamera>();
        if (director == null)
            director = Undo.AddComponent<CinematicTrailerCamera>(cam.gameObject);

        Vector3 p0 = campWorld + new Vector3(-12.5f, 12.5f, -18.5f);
        p0.y = Mathf.Max(p0.y, SampleTerrainHeight(terrain, p0.x, p0.z) + 6f);

        Vector3 p1 = campWorld + new Vector3(-6.2f, 3.2f, -8.2f);
        p1.y = Mathf.Max(p1.y, SampleTerrainHeight(terrain, p1.x, p1.z) + 2.2f);

        Vector3 p2 = campWorld + new Vector3(6.4f, 2.4f, -5.8f);
        p2.y = Mathf.Max(p2.y, SampleTerrainHeight(terrain, p2.x, p2.z) + 2f);

        Vector3 p3 = Vector3.Lerp(campWorld, lakeWorld, 0.42f) + new Vector3(4.2f, 3.8f, 1.5f);
        p3.y = Mathf.Max(p3.y, lakeWorld.y + 3.4f);

        Vector3 look0 = Vector3.Lerp(campWorld, lakeWorld, 0.45f) + Vector3.up * 1.5f;
        Vector3 look1 = campWorld + new Vector3(-0.3f, 0.95f, 0.8f);
        Vector3 look2 = Vector3.Lerp(campWorld + Vector3.up * 0.95f, lakeWorld + Vector3.up * 0.8f, 0.30f);
        Vector3 look3 = lakeWorld + new Vector3(0f, 2.8f, 22f);

        director.shotPositions = new Vector3[] { p0, p1, p2, p3 };
        director.shotLookTargets = new Vector3[] { look0, look1, look2, look3 };
        director.totalDuration = 24f;
        director.loopTrailer = true;
    }

    private static void SetupForestBirdsAndCampAudio(Terrain terrain)
    {
        string baseFolder = "Assets/GeneratedCamp";
        string audioFolder = $"{baseFolder}/Audio";

        if (!AssetDatabase.IsValidFolder(baseFolder))
            AssetDatabase.CreateFolder("Assets", "GeneratedCamp");

        if (!AssetDatabase.IsValidFolder(audioFolder))
            AssetDatabase.CreateFolder(baseFolder, "Audio");

        string wavPath = $"{audioFolder}/ForestBirdsAndCamp.wav";
        GenerateBirdSongAndCampWavFile(wavPath);
        AssetDatabase.ImportAsset(wavPath, ImportAssetOptions.ForceUpdate);

        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wavPath);

        Vector3 campWorld = terrain.transform.position + GetCampLocalCenter();
        campWorld.y = SampleTerrainHeight(terrain, campWorld.x, campWorld.z);

        GameObject audioGo = new GameObject("ForestBirdsAudio");
        audioGo.transform.position = campWorld + new Vector3(0f, 3f, 6f);
        Undo.RegisterCreatedObjectUndo(audioGo, "Create Forest Birds Audio");

        AudioSource src = audioGo.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = true;
        src.volume = 0.85f;
        src.spatialBlend = 0.15f;
        src.minDistance = 20f;
        src.maxDistance = 180f;
    }

    private static void GenerateBirdSongAndCampWavFile(string assetRelativePath)
    {
        int sampleRate = 44100;
        int durationSeconds = 16;
        int totalSamples = sampleRate * durationSeconds;
        short[] pcm = new short[totalSamples];

        System.Random rng = new System.Random(2026);
        float windLowPass = 0f;
        float fireRumble = 0f;
        float crackleEnv = 0f;

        List<(float start, float duration, float baseFreq, float endFreq, float vibratoRate, float vibratoDepth, float amp)> birdNotes
            = new List<(float, float, float, float, float, float, float)>();

        float cursor = 0.35f;

        while (cursor < durationSeconds - 1.2f)
        {
            int pattern = rng.Next(0, 3);

            if (pattern == 0)
            {
                float f0 = 2600f + (float)rng.NextDouble() * 900f;
                birdNotes.Add((cursor, 0.14f, f0, f0 * 1.22f, 28f, 90f, 0.42f));
                birdNotes.Add((cursor + 0.19f, 0.13f, f0 * 1.15f, f0 * 0.92f, 24f, 70f, 0.38f));
                birdNotes.Add((cursor + 0.37f, 0.24f, f0 * 1.05f, f0 * 1.48f, 36f, 140f, 0.48f));
                cursor += 1.45f + (float)rng.NextDouble() * 1.2f;
            }
            else if (pattern == 1)
            {
                float f0 = 3100f + (float)rng.NextDouble() * 1100f;
                birdNotes.Add((cursor, 0.38f, f0, f0 * 0.84f, 44f, 220f, 0.45f));
                birdNotes.Add((cursor + 0.46f, 0.18f, f0 * 1.1f, f0 * 1.32f, 20f, 60f, 0.35f));
                cursor += 1.35f + (float)rng.NextDouble() * 1.3f;
            }
            else
            {
                float f0 = 3400f + (float)rng.NextDouble() * 800f;
                birdNotes.Add((cursor, 0.11f, f0, f0 * 1.28f, 18f, 50f, 0.44f));
                birdNotes.Add((cursor + 0.22f, 0.12f, f0 * 1.06f, f0 * 1.35f, 18f, 50f, 0.44f));
                cursor += 1.15f + (float)rng.NextDouble() * 1.1f;
            }
        }

        float[] birdTrack = new float[totalSamples];

        foreach (var note in birdNotes)
        {
            int sStart = Mathf.Clamp((int)(note.start * sampleRate), 0, totalSamples - 1);
            int sLen = Mathf.Max(1, (int)(note.duration * sampleRate));
            int sEnd = Mathf.Min(totalSamples, sStart + sLen);
            float phase = 0f;

            for (int i = sStart; i < sEnd; i++)
            {
                float localT = (float)(i - sStart) / sLen;
                float env = Mathf.Pow(Mathf.Sin(localT * Mathf.PI), 0.65f);
                float freq = Mathf.Lerp(note.baseFreq, note.endFreq, localT)
                           + Mathf.Sin(localT * note.duration * Mathf.PI * 2f * note.vibratoRate) * note.vibratoDepth;

                phase += (Mathf.PI * 2f * freq) / sampleRate;
                float tone = Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 2f) * 0.22f;
                birdTrack[i] += tone * env * note.amp;
            }
        }

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);

            windLowPass = windLowPass * 0.992f + white * 0.008f;
            float windSwell = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f / 8f);
            float windSample = windLowPass * 1.5f * windSwell;

            fireRumble = fireRumble * 0.94f + white * 0.06f;
            float fireSample = fireRumble * 0.65f;

            if (rng.NextDouble() < 0.0009)
                crackleEnv = 0.45f + (float)rng.NextDouble() * 0.25f;

            float crackleSample = white * crackleEnv * 0.45f;
            crackleEnv *= 0.96f;

            float loopFade = 1f;
            int fadeSamples = sampleRate / 2;

            if (i < fadeSamples)
                loopFade = (float)i / fadeSamples;
            else if (i > totalSamples - fadeSamples)
                loopFade = (float)(totalSamples - i) / fadeSamples;

            float mixed = Mathf.Clamp((birdTrack[i] + windSample + fireSample + crackleSample) * loopFade, -0.95f, 0.95f);
            pcm[i] = (short)(mixed * 32767f);
        }

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetRelativePath);

        using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            int byteRate = sampleRate * 2;
            int dataSize = totalSamples * 2;

            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);

            for (int i = 0; i < totalSamples; i++)
                bw.Write(pcm[i]);
        }
    }

    private static void ConfigureClearBlueSkyAndLighting()
    {
        string skyPath = "Assets/GeneratedCamp/ClearBlueSky.mat";

        if (AssetDatabase.LoadAssetAtPath<Material>(skyPath) != null)
            AssetDatabase.DeleteAsset(skyPath);

        Shader skyShader = Shader.Find("Skybox/Procedural");

        if (skyShader != null)
        {
            Material skyMat = new Material(skyShader);
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.48f, 0.68f, 0.88f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.42f, 0.50f, 0.38f));
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.85f);
            if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.03f);
            if (skyMat.HasProperty("_SunSizeConvergence")) skyMat.SetFloat("_SunSizeConvergence", 6f);
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.35f);

            AssetDatabase.CreateAsset(skyMat, skyPath);
            RenderSettings.skybox = skyMat;
            DynamicGI.UpdateEnvironment();
        }

        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        bool isHdrp = rp != null && rp.GetType().Name.Contains("HD");

        Light sun = Object.FindAnyObjectByType<Light>();

        if (sun != null && sun.type == LightType.Directional)
        {
            Undo.RecordObject(sun, "Configure Clear Blue Sky Daylight");
            sun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            sun.intensity = isHdrp ? 10f : 1.5f;
            sun.color = new Color(1f, 0.97f, 0.90f);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.78f, 0.98f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.62f, 0.66f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.30f, 0.20f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.75f, 0.87f, 0.96f);
        RenderSettings.fogDensity = 0.00045f;

        Volume vol = Object.FindAnyObjectByType<Volume>();

        if (vol == null)
        {
            GameObject vGo = new GameObject("Global Volume");
            vol = vGo.AddComponent<Volume>();
            vol.isGlobal = true;
            Undo.RegisterCreatedObjectUndo(vGo, "Create Global Volume");
        }
    }

    private static Mesh CreateFeatheredLakeMesh(float rx, float rz, int radialSegments, int ringSegments)
    {
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> tris = new List<int>();

        verts.Add(Vector3.zero);
        uvs.Add(new Vector2(0.5f, 0.5f));
        colors.Add(new Color(1f, 1f, 1f, 1f));

        for (int r = 1; r <= ringSegments; r++)
        {
            float t = (float)r / ringSegments;
            float edgeAlpha = 1f - Mathf.SmoothStep(0.78f, 1f, t);

            for (int s = 0; s <= radialSegments; s++)
            {
                float ang = ((float)s / radialSegments) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(ang) * rx * t, 0f, Mathf.Sin(ang) * rz * t));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(ang) * 0.5f * t, 0.5f + Mathf.Sin(ang) * 0.5f * t));
                colors.Add(new Color(1f, 1f, 1f, edgeAlpha));
            }
        }

        int stride = radialSegments + 1;

        for (int s = 0; s < radialSegments; s++)
        {
            tris.Add(0);
            tris.Add(1 + s + 1);
            tris.Add(1 + s);
        }

        for (int r = 1; r < ringSegments; r++)
        {
            int ringStart = 1 + (r - 1) * stride;
            int nextStart = 1 + r * stride;

            for (int s = 0; s < radialSegments; s++)
            {
                int a = ringStart + s;
                int b = ringStart + s + 1;
                int c = nextStart + s;
                int d = nextStart + s + 1;

                tris.Add(a);
                tris.Add(b);
                tris.Add(c);

                tris.Add(b);
                tris.Add(d);
                tris.Add(c);
            }
        }

        Mesh m = new Mesh();
        m.name = "FeatheredValleyLakeMesh";
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetColors(colors);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Material CloneActivePipelineLitMaterial()
    {
        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        if (rp != null && rp.defaultMaterial != null)
            return new Material(rp.defaultMaterial);

        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("HDRP/Lit");
        if (s == null) s = Shader.Find("Standard");
        return new Material(s);
    }

    private static Material CreatePipelineLitMaterial(Color col, float smoothness)
    {
        Material m = CloneActivePipelineLitMaterial();
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    private static Material CreatePipelineEmissiveMaterial(Color col, float intensity)
    {
        Material m = CreatePipelineLitMaterial(col, 0.4f);
        Color hdr = col * intensity;
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", hdr);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", hdr);
        return m;
    }

    private static Material CreatePersistentParticleMaterial(string pngFileName, Color tint)
    {
        string texFolder = "Assets/GeneratedCamp/Textures";

        if (!AssetDatabase.IsValidFolder("Assets/GeneratedCamp"))
            AssetDatabase.CreateFolder("Assets", "GeneratedCamp");

        if (!AssetDatabase.IsValidFolder(texFolder))
            AssetDatabase.CreateFolder("Assets/GeneratedCamp", "Textures");

        string pngPath = $"{texFolder}/{pngFileName}";
        int sz = 64;
        Texture2D grad = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float half = (sz - 1) * 0.5f;

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float alpha = Mathf.Pow(1f - dist, 2.2f);
                grad.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        grad.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), pngPath), grad.EncodeToPNG());
        Object.DestroyImmediate(grad);
        AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

        Texture2D importedGrad = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        Material m = null;

        if (rp != null && rp.defaultParticleMaterial != null)
        {
            m = new Material(rp.defaultParticleMaterial);
        }
        else
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            m = new Material(s);
        }

        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", importedGrad);
        if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", importedGrad);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", importedGrad);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);

        return m;
    }

    private static void CreateBoxPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Vector3 eulerRot, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent);
        part.transform.localPosition = localPos;
        part.transform.localScale = scale;
        part.transform.localRotation = Quaternion.Euler(eulerRot);
        part.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static float SampleTerrainHeight(Terrain terrain, float worldX, float worldZ)
    {
        Vector3 p = terrain.transform.position;
        Vector3 s = terrain.terrainData.size;
        float nx = Mathf.Clamp01((worldX - p.x) / s.x);
        float nz = Mathf.Clamp01((worldZ - p.z) / s.z);
        return p.y + terrain.terrainData.GetInterpolatedHeight(nx, nz);
    }

    private static float GetTerrainSlopeDegrees(Terrain terrain, float worldX, float worldZ)
    {
        Vector3 p = terrain.transform.position;
        Vector3 s = terrain.terrainData.size;
        float nx = Mathf.Clamp01((worldX - p.x) / s.x);
        float nz = Mathf.Clamp01((worldZ - p.z) / s.z);
        return terrain.terrainData.GetSteepness(nx, nz);
    }
}