using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Windows 출시 빌드. 메뉴 Space → Build Windows, 또는 배치 모드:
///   Unity.exe -batchmode -projectPath . -executeMethod BuildWindows.Run
/// 플레이어 설정(이름·버전·화면·아이콘)을 맞춘 뒤 ../Builds/Space/Space.exe 로 빌드한다.
/// </summary>
public static class BuildWindows
{
    public const string Version = "1.0.0";
    const string IconPath = "Assets/Sprites/UI/AppIcon.png";

    static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Space"));

    [MenuItem("Space/Build Windows")]
    public static void BuildFromMenu()
    {
        if (Build()) EditorUtility.RevealInFinder(Path.Combine(OutputDir, "Space.exe"));
    }

    /// <summary>배치 모드 진입점 (성공 0, 실패 1로 종료)</summary>
    public static void Run()
    {
        bool ok;
        try
        {
            ok = Build();
        }
        catch (Exception e)
        {
            Debug.LogError("[BUILD] failed: " + e);
            ok = false;
        }
        EditorApplication.Exit(ok ? 0 : 1);
    }

    [MenuItem("Space/Apply Release Settings")]
    public static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "CGR";
        PlayerSettings.productName = "Space";
        PlayerSettings.bundleVersion = Version;

        // 화면: 테두리 없는 전체 화면, 16:9 기본, Alt+Enter로 창 모드 전환 가능
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.visibleInBackground = true;
        PlayerSettings.forceSingleInstance = true;
        PlayerSettings.usePlayerLog = true;

        // 시작 로고 화면 생략
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);

        Texture2D icon = MakeIcon();
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        Debug.Log("[BUILD] player settings applied");
    }

    static bool Build()
    {
        ApplyPlayerSettings();

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new Exception("빌드할 씬이 없습니다 (Build Settings 확인)");

        if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
        Directory.CreateDirectory(OutputDir);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputDir, "Space.exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        Debug.Log($"[BUILD] result={s.result} size={s.totalSize / (1024f * 1024f):F1}MB time={s.totalTime.TotalSeconds:F0}s " +
                  $"errors={s.totalErrors} warnings={s.totalWarnings} path={options.locationPathName}");

        // 배포에 넣지 않는 디버그 폴더 정리
        foreach (string dir in Directory.GetDirectories(OutputDir))
        {
            string name = Path.GetFileName(dir);
            if (name.Contains("DoNotShip") || name.Contains("DontShip")) Directory.Delete(dir, true);
        }

        return s.result == BuildResult.Succeeded;
    }

    // ───────────────────── 아이콘 ─────────────────────

    /// <summary>플레이어 기체 그림으로 256x256 아이콘 생성 (우주 배경 + 위를 향한 기체 + 엔진 빛)</summary>
    static Texture2D MakeIcon()
    {
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        SpriteRenderer sr = player != null ? player.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (sr == null || sr.sprite == null)
        {
            Debug.LogWarning("[BUILD] icon: player sprite not found");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        Sprite sprite = sr.sprite;
        Color[] ship = ReadSprite(sprite, out int sw, out int sh);

        const int size = 256;
        var px = new Color[size * size];
        var rng = new System.Random(7);

        // 배경: 둥근 사각형 안에 남색→보라 방사형 그라데이션
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.42f));
            Color bg = Color.Lerp(new Color(0.16f, 0.22f, 0.52f), new Color(0.03f, 0.03f, 0.1f), Mathf.Clamp01(d * 1.6f));
            float mask = RoundedRectMask(u, v, 0.18f);
            bg.a = mask;
            px[y * size + x] = bg;
        }

        // 별
        for (int i = 0; i < 60; i++)
        {
            int x = rng.Next(12, size - 12), y = rng.Next(12, size - 12);
            float b = 0.35f + (float)rng.NextDouble() * 0.65f;
            Blend(px, size, x, y, new Color(1f, 1f, 1f, b));
            if (b > 0.9f)
            {
                Blend(px, size, x + 1, y, new Color(1f, 1f, 1f, b * 0.5f));
                Blend(px, size, x - 1, y, new Color(1f, 1f, 1f, b * 0.5f));
                Blend(px, size, x, y + 1, new Color(1f, 1f, 1f, b * 0.5f));
                Blend(px, size, x, y - 1, new Color(1f, 1f, 1f, b * 0.5f));
            }
        }

        // 기체 (오른쪽을 보는 그림을 90도 돌려 위를 보게), 높이의 약 72%
        float scale = size * 0.72f / sw;
        int dw = Mathf.RoundToInt(sh * scale), dh = Mathf.RoundToInt(sw * scale);
        int ox = (size - dw) / 2, oy = (size - dh) / 2 + 10;

        // 엔진 빛 (기체 꼬리 아래)
        Glow(px, size, new Vector2(size * 0.5f, oy + 6), 46f, new Color(0.35f, 0.8f, 1f, 0.9f));
        Glow(px, size, new Vector2(size * 0.5f, size * 0.45f), 120f, new Color(0.3f, 0.5f, 1f, 0.25f));

        for (int y = 0; y < dh; y++)
        for (int x = 0; x < dw; x++)
        {
            // 목적지 (x, y) ← 원본: 위로 돌렸으므로 원본 가로 = 목적지 세로
            int sx = Mathf.Clamp((int)(y / scale), 0, sw - 1);
            int sy = Mathf.Clamp(sh - 1 - (int)(x / scale), 0, sh - 1);
            Color c = ship[sy * sw + sx];
            if (c.a > 0.01f) Blend(px, size, ox + x, oy + y, c);
        }

        // 둥근 사각형 밖은 투명
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float mask = RoundedRectMask((x + 0.5f) / size, (y + 0.5f) / size, 0.18f);
            px[y * size + x].a = Mathf.Min(px[y * size + x].a, mask);
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
        File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(IconPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        Debug.Log("[BUILD] icon created");
        return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
    }

    /// <summary>읽기 불가 텍스처도 렌더 텍스처를 거쳐 스프라이트 영역 픽셀을 읽음</summary>
    static Color[] ReadSprite(Sprite sprite, out int width, out int height)
    {
        Texture2D source = sprite.texture;
        Rect r = sprite.textureRect;
        var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;

        width = Mathf.RoundToInt(r.width);
        height = Mathf.RoundToInt(r.height);
        var readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
        readable.ReadPixels(new Rect(r.x, r.y, width, height), 0, 0);
        readable.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        Color[] pixels = readable.GetPixels();
        Object.DestroyImmediate(readable);
        return pixels;
    }

    static float RoundedRectMask(float u, float v, float radius)
    {
        float dx = Mathf.Max(Mathf.Abs(u - 0.5f) - (0.5f - radius), 0f);
        float dy = Mathf.Max(Mathf.Abs(v - 0.5f) - (0.5f - radius), 0f);
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Clamp01((radius - d) * 256f);
    }

    static void Glow(Color[] px, int size, Vector2 center, float radius, Color color)
    {
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), center) / radius;
            if (d >= 1f) continue;
            Color c = color;
            c.a *= Mathf.Pow(1f - d, 2f);
            Blend(px, size, x, y, c, additive: true);
        }
    }

    static void Blend(Color[] px, int size, int x, int y, Color c, bool additive = false)
    {
        if (x < 0 || y < 0 || x >= size || y >= size) return;
        int i = y * size + x;
        Color d = px[i];
        if (additive)
        {
            px[i] = new Color(d.r + c.r * c.a, d.g + c.g * c.a, d.b + c.b * c.a, d.a);
            return;
        }
        float a = c.a + d.a * (1f - c.a);
        Color rgb = a > 0f ? (c * c.a + d * d.a * (1f - c.a)) / a : Color.clear;
        rgb.a = a;
        px[i] = rgb;
    }
}
