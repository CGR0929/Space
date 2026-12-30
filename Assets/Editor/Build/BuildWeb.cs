using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 모바일 웹 빌드 (아이폰·안드로이드·PC 브라우저). 메뉴 Space → Build Web, 또는 배치 모드:
///   Unity.exe -batchmode -projectPath . -buildTarget WebGL -executeMethod BuildWeb.Run
/// ../Builds/SpaceWeb 에 만들며, 이 폴더를 통째로 Vercel에 올리면 된다. (BUILD_WEB_DIR 로 위치 변경)
/// 온라인 순위표 서버(Server/api)도 같이 넣어서, 게임과 순위표가 한 번에 올라간다.
/// </summary>
public static class BuildWeb
{
    static string OutputDir
    {
        get
        {
            string dir = Environment.GetEnvironmentVariable("BUILD_WEB_DIR");
            return Path.GetFullPath(string.IsNullOrEmpty(dir) ? Path.Combine(Application.dataPath, "../../Builds/SpaceWeb") : dir);
        }
    }

    [MenuItem("Space/Build Web (Mobile)")]
    public static void BuildFromMenu()
    {
        if (Build()) EditorUtility.RevealInFinder(Path.Combine(OutputDir, "index.html"));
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

    static void ApplyWebSettings()
    {
        BuildWindows.ApplyPlayerSettings();

        PlayerSettings.WebGL.template = "PROJECT:Space";
        // 압축은 하되, 서버가 압축 헤더를 보내지 않는 곳(GitHub Pages 등)에서도 열리게 함
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.nameFilesAsHashes = true;   // 새 버전을 올렸을 때 예전 파일이 캐시에서 섞이지 않게
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);

        // 코드 최적화 방식을 바꿔 시험할 때만 (RuntimeSpeedLTO로 재 보니 프레임 시간은 그대로이고 파일만 0.9MB 커져서 기본값을 씀)
        string codeOptimization = Environment.GetEnvironmentVariable("WEB_CODE_OPT");
        if (!string.IsNullOrEmpty(codeOptimization)) EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", codeOptimization);

        // 폰 GPU가 바로 읽는 압축 형식
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
        AssetDatabase.SaveAssets();
    }

    static void CopyServer()
    {
        string from = Path.GetFullPath(Path.Combine(Application.dataPath, "../Server/api")), to = Path.Combine(OutputDir, "api");
        Directory.CreateDirectory(to);
        // 열쇠는 저장소가 아니라 이 PC에만 있고, 올릴 파일에만 채워 넣음 (서버 코드는 내려받을 수 없음)
        string keyFile = Path.Combine(from, "../ranking.key");
        if (!File.Exists(keyFile)) throw new Exception("순위표 열쇠가 없습니다. python Tools/ranking_key.py 를 먼저 실행하세요");
        string key = File.ReadAllText(keyFile).Trim();
        foreach (string file in Directory.GetFiles(from, "*.py"))
        {
            string code = File.ReadAllText(file);
            if (!code.Contains("KEY = ''")) throw new Exception("열쇠를 넣을 자리가 없습니다: " + file);
            File.WriteAllText(Path.Combine(to, Path.GetFileName(file)), code.Replace("KEY = ''", $"KEY = '{key}'"));
        }
    }

    static bool Build()
    {
        ApplyWebSettings();

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new Exception("빌드할 씬이 없습니다 (Build Settings 확인)");

        if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
        Directory.CreateDirectory(OutputDir);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputDir,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
            // 성능을 잴 때만: PERF_PROBE=1 이면 혼자 돌며 시간을 재는 코드를 넣음 (Scripts/Dev/PerfProbe.cs)
            extraScriptingDefines = Environment.GetEnvironmentVariable("PERF_PROBE") == "1" ? new[] { "PERF_PROBE" } : null,
        });
        CopyServer();
        BuildSummary s = report.summary;
        long size = Directory.GetFiles(OutputDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        Debug.Log($"[BUILD] web result={s.result} download={size / (1024f * 1024f):F1}MB time={s.totalTime.TotalSeconds:F0}s " +
                  $"errors={s.totalErrors} warnings={s.totalWarnings} path={OutputDir}");
        return s.result == BuildResult.Succeeded;
    }
}
