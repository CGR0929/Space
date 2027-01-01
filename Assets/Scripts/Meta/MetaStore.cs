using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 크레딧·강화·메달을 저장하는 곳. 보통은 PlayerPrefs이고,
/// 에디터의 자동 테스트(환경 변수 SPACE_TEST_STORE=1)에서는 그 판에서만 쓰는 메모리에 둔다
/// (동시에 도는 테스트끼리, 그리고 테스트와 진짜 저장 기록이 섞이지 않게).
/// </summary>
public static class MetaStore
{
    private static readonly Dictionary<string, int> ints = new Dictionary<string, int>();
    private static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
    private static int memory = -1;

    private static bool Memory
    {
        get
        {
            if (memory < 0) memory = Application.isEditor && Environment.GetEnvironmentVariable("SPACE_TEST_STORE") == "1" ? 1 : 0;
            return memory == 1;
        }
    }

    public static int GetInt(string key, int fallback = 0) =>
        Memory ? (ints.TryGetValue(key, out int value) ? value : fallback) : PlayerPrefs.GetInt(key, fallback);

    public static void SetInt(string key, int value)
    {
        if (Memory) ints[key] = value;
        else PlayerPrefs.SetInt(key, value);
    }

    public static string GetString(string key, string fallback = "") =>
        Memory ? (texts.TryGetValue(key, out string value) ? value : fallback) : PlayerPrefs.GetString(key, fallback);

    public static void SetString(string key, string value)
    {
        if (Memory) texts[key] = value;
        else PlayerPrefs.SetString(key, value);
    }

    public static void Save()
    {
        if (!Memory) PlayerPrefs.Save();
    }
}
