using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>플레이 한 번의 기록</summary>
[Serializable]
public class PlayRecord
{
    public string name;         // 학번 이름
    public string level;        // 레벨 파일 이름 (곡 구분용)
    public string levelTitle;   // 레벨 제목 (보기용)
    public bool cleared;        // 클리어했는지
    public float progress;      // 어디까지 갔는지 (0~1, 클리어면 1)
    public int hits;            // 맞은 횟수 (사용한 목숨 칸 수)
    public int maxLives;        // 그때의 최대 목숨
    public int moves;           // 플레이어가 움직인 횟수 (키로 칸을 옮긴 횟수, 텔레포트 포함. 화면에는 보여 주지 않는다)
    public int allHits;         // 장애물에 맞은 횟수 (무적 중에 닿은 것도 포함. 화면에는 보여 주지 않는다)
    public string date;         // 플레이한 때 (yyyy-MM-dd HH:mm:ss)
}

/// <summary>
/// 플레이 기록을 파일 하나(JSON)에 모아 저장하고 읽는다.
///
/// 저장 위치: 에디터에서는 프로젝트 폴더의 Records/records.json, 빌드한 게임에서는 실행 파일 옆의 Records/records.json.
/// (학생 이름이 들어 있어서 git에는 올리지 않는다)
/// 모든 판을 다 남기고, 기록 보기 화면에는 이름마다 가장 좋은 판만 보여 준다.
/// </summary>
public static class PlayRecords
{
    [Serializable]
    class RecordFile
    {
        public List<PlayRecord> records = new List<PlayRecord>();
    }

    /// <summary>기록 파일 위치</summary>
    public static string FilePath => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Records", "records.json");

    /// <summary>저장된 기록을 모두 읽는다. 파일이 없거나 읽지 못하면 빈 목록.</summary>
    public static List<PlayRecord> LoadAll()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<PlayRecord>();
            var file = JsonUtility.FromJson<RecordFile>(File.ReadAllText(FilePath));
            return file?.records ?? new List<PlayRecord>();
        }
        catch (Exception e)
        {
            Debug.LogError($"PlayRecords: 기록 파일을 읽지 못했습니다. ({e.Message})\n{FilePath}");
            return new List<PlayRecord>();
        }
    }

    /// <summary>기록 한 판을 더해서 저장한다.</summary>
    public static void Add(PlayRecord record)
    {
        var records = LoadAll();
        records.Add(record);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(new RecordFile { records = records }, true));
        }
        catch (Exception e)
        {
            Debug.LogError($"PlayRecords: 기록을 저장하지 못했습니다. ({e.Message})\n{FilePath}");
        }
    }

    /// <summary>
    /// 한 곡의 순위표: 이름마다 가장 좋은 판 하나씩, 좋은 순서로.
    /// 클리어가 먼저, 클리어끼리는 맞은 횟수가 적은 순, 못 깬 판끼리는 더 멀리 간 순, 같으면 먼저 한 순.
    /// </summary>
    public static List<PlayRecord> Ranking(string level)
    {
        var best = new Dictionary<string, PlayRecord>();
        foreach (var record in LoadAll())
        {
            if (record == null || record.level != level || string.IsNullOrWhiteSpace(record.name)) continue;
            string key = record.name.Trim().ToLowerInvariant();
            if (!best.TryGetValue(key, out var current) || Compare(record, current) < 0) best[key] = record;
        }

        var list = new List<PlayRecord>(best.Values);
        list.Sort(Compare);
        return list;
    }

    /// <summary>a가 b보다 좋으면 음수</summary>
    static int Compare(PlayRecord a, PlayRecord b)
    {
        if (a.cleared != b.cleared) return a.cleared ? -1 : 1;
        if (a.cleared && a.hits != b.hits) return a.hits.CompareTo(b.hits);
        if (!a.cleared && !Mathf.Approximately(a.progress, b.progress)) return b.progress.CompareTo(a.progress);
        return string.CompareOrdinal(a.date, b.date);
    }
}
