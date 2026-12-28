using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 배치 모드 테스트용 화면 캡처: 카메라 + 오버레이 UI를 렌더 텍스처에 그려 PNG로 저장한다.
/// 크기는 1920x1080, 폰 테스트(Playfield.ScreenSizeOverride를 정해 둔 때)는 그 크기.
/// (배치 모드에는 게임 뷰가 없어 ScreenCapture를 쓸 수 없음)
/// TEST_CAPTURE_DIR 환경 변수가 있을 때만 동작한다.
/// </summary>
public static class TestCapture
{
    public static void Save(string name)
    {
        string dir = Environment.GetEnvironmentVariable("TEST_CAPTURE_DIR");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);

        Vector2Int previous = Playfield.ScreenSizeOverride;
        int width = previous != Vector2Int.zero ? previous.x : 1920, height = previous != Vector2Int.zero ? previous.y : 1080;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        Playfield.ScreenSizeOverride = new Vector2Int(width, height);
        Playfield.RefreshLayout();

        // 1) 게임 카메라들 (depth 순)
        var cams = new List<Camera>(Camera.allCameras);
        cams.Sort((a, b) => a.depth.CompareTo(b.depth));
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.black);
        foreach (Camera cam in cams)
        {
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
        }

        // 2) 오버레이 캔버스를 임시로 카메라 캔버스로 바꿔 그림
        var uiCamGo = new GameObject("TestCaptureUICamera");
        Camera uiCam = uiCamGo.AddComponent<Camera>();
        uiCam.transform.position = new Vector3(100000f, 100000f, -10f);
        uiCam.clearFlags = CameraClearFlags.Nothing;
        uiCam.orthographic = true;
        uiCam.nearClipPlane = 0.01f;
        uiCam.farClipPlane = 100f;
        uiCam.targetTexture = rt;
        uiCam.enabled = false;

        var restore = new List<(Canvas canvas, CanvasScaler scaler, bool scalerEnabled, float scale)>();
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            restore.Add((canvas, scaler, scaler != null && scaler.enabled, canvas.scaleFactor));

            float scale = 1f;
            if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                Vector2 r = scaler.referenceResolution;
                float logW = Mathf.Log(width / r.x, 2f), logH = Mathf.Log(height / r.y, 2f);
                scale = scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand
                    ? Mathf.Min(width / r.x, height / r.y)
                    : Mathf.Pow(2f, Mathf.Lerp(logW, logH, scaler.matchWidthOrHeight));
                scaler.enabled = false;
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCam;
            canvas.planeDistance = 1f;
            canvas.scaleFactor = scale;
        }
        Canvas.ForceUpdateCanvases();
        // 스토리 그림은 캔버스 크기를 보고 놓이므로 캡처 크기로 다시 놓음
        foreach (StorySlideshow story in UnityEngine.Object.FindObjectsByType<StorySlideshow>()) story.SendMessage("Place");
        Canvas.ForceUpdateCanvases();
        uiCam.Render();

        // 렌더 직후 바로 읽어 둠
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = prevActive;

        foreach (var r in restore)
        {
            r.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            r.canvas.worldCamera = null;
            r.canvas.scaleFactor = r.scale;
            if (r.scaler != null) r.scaler.enabled = r.scalerEnabled;
        }
        UnityEngine.Object.DestroyImmediate(uiCamGo);

        // 3) PNG 저장 (알파는 불투명으로)
        Color32[] pixels = tex.GetPixels32();
        for (int i = 0; i < pixels.Length; i++) pixels[i].a = 255;
        tex.SetPixels32(pixels);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());

        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);

        Playfield.ScreenSizeOverride = previous;
        Playfield.RefreshLayout();
        Debug.Log("[TEST] captured " + name);
    }
}
