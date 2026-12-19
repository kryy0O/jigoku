using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Best times, shared online through a free Firebase Realtime Database (REST, no SDK needed).
// Boards: "level1", "level2", "level3", "full". Fastest time first.
// Every score is also saved on this PC, so the leaderboard still works with no internet / no database set.
public class Leaderboard : MonoBehaviour
{
    public static Leaderboard Instance { get; private set; }

    [Tooltip("Firebase Realtime Database URL, e.g. https://jigoku-12345-default-rtdb.asia-southeast1.firebasedatabase.app  (leave empty = this PC only)")]
    public string databaseUrl = "";
    public string rootPath = "jigoku";
    public int showTop = 10;

    public static readonly string[] Boards = { "level1", "level2", "level3", "full" };
    public static readonly string[] BoardTitles = { "Level 1", "Level 2", "Level 3", "Full run" };

    [Serializable]
    public class Entry
    {
        public string name;
        public float time;
        public string date;
    }
    [Serializable] class EntryList { public List<Entry> items = new List<Entry>(); }

    public bool Online => !string.IsNullOrWhiteSpace(databaseUrl);
    public string LastError { get; private set; }

    // latest list per board (online if it worked, otherwise this PC)
    readonly Dictionary<string, List<Entry>> cache = new Dictionary<string, List<Entry>>();
    readonly Dictionary<string, bool> cacheOnline = new Dictionary<string, bool>();
    public event Action<string> BoardUpdated;

    public static string PlayerName
    {
        get { string n = PlayerPrefs.GetString("JIGOKU_Name", ""); return string.IsNullOrWhiteSpace(n) ? "Player" : n; }
        set { PlayerPrefs.SetString("JIGOKU_Name", Clean(value)); PlayerPrefs.Save(); }
    }
    public static string SavedNameOrEmpty => PlayerPrefs.GetString("JIGOKU_Name", "");

    public static string Clean(string n)
    {
        if (n == null) return "";
        var sb = new StringBuilder();
        foreach (char c in n.Trim())
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '.') sb.Append(c);
        string s = sb.ToString();
        return s.Length > 12 ? s.Substring(0, 12) : s;
    }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        foreach (var b in Boards) Refresh(b);
    }

    public List<Entry> Get(string board, out bool online)
    {
        online = cacheOnline.TryGetValue(board, out bool o) && o;
        if (cache.TryGetValue(board, out var list)) return list;
        online = false;
        return LoadLocal(board);
    }

    public float Best(string board)
    {
        var list = Get(board, out _);
        float best = 0f;
        foreach (var e in list) if (e.time > 0 && (best == 0 || e.time < best)) best = e.time;
        var local = LoadLocal(board);
        foreach (var e in local) if (e.time > 0 && (best == 0 || e.time < best)) best = e.time;
        return best;
    }

    // Rank (1 = best) the time would get on the current list
    public int RankOf(string board, float time)
    {
        var list = Get(board, out _);
        int rank = 1;
        foreach (var e in list) if (e.time < time - 0.0001f) rank++;
        return rank;
    }

    public void Submit(string board, float time)
    {
        if (time <= 0f) return;
        var e = new Entry { name = PlayerName, time = (float)Math.Round(time, 2), date = DateTime.Now.ToString("yyyy-MM-dd") };
        SaveLocal(board, e);
        if (cache.TryGetValue(board, out var list)) { list.Add(e); Sort(list); Trim(list); }
        BoardUpdated?.Invoke(board);
        if (Online) StartCoroutine(Post(board, e));
    }

    public void Refresh(string board)
    {
        if (Online) StartCoroutine(Fetch(board));
        else { cache[board] = LoadLocal(board); cacheOnline[board] = false; BoardUpdated?.Invoke(board); }
    }

    string BoardUrl(string board) => databaseUrl.Trim().TrimEnd('/') + "/" + rootPath + "/scores/" + board + ".json";

    IEnumerator Post(string board, Entry e)
    {
        string json = "{\"name\":\"" + Escape(e.name) + "\",\"time\":" + e.time.ToString(CultureInfo.InvariantCulture) +
                      ",\"date\":\"" + e.date + "\"}";
        using (var req = new UnityWebRequest(BoardUrl(board), "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) LastError = req.error + " " + req.downloadHandler.text;
        }
        yield return Fetch(board);
    }

    IEnumerator Fetch(string board)
    {
        string url = BoardUrl(board) + "?orderBy=%22time%22&limitToFirst=" + Mathf.Max(1, showTop);
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                var list = ParseEntries(req.downloadHandler.text);
                Sort(list); Trim(list);
                cache[board] = list; cacheOnline[board] = true; LastError = null;
            }
            else
            {
                LastError = req.error + " " + req.downloadHandler.text;
                cache[board] = LoadLocal(board); cacheOnline[board] = false;
            }
        }
        BoardUpdated?.Invoke(board);
    }

    void Sort(List<Entry> l) => l.Sort((a, b) => a.time.CompareTo(b.time));
    void Trim(List<Entry> l) { if (l.Count > showTop) l.RemoveRange(showTop, l.Count - showTop); }

    // ---------- this PC ----------
    List<Entry> LoadLocal(string board)
    {
        string json = PlayerPrefs.GetString("JIGOKU_LB_" + board, "");
        if (string.IsNullOrEmpty(json)) return new List<Entry>();
        try { var l = JsonUtility.FromJson<EntryList>(json).items; Sort(l); return l; }
        catch { return new List<Entry>(); }
    }

    void SaveLocal(string board, Entry e)
    {
        var l = LoadLocal(board);
        l.Add(e); Sort(l);
        if (l.Count > 50) l.RemoveRange(50, l.Count - 50);
        PlayerPrefs.SetString("JIGOKU_LB_" + board, JsonUtility.ToJson(new EntryList { items = l }));
        PlayerPrefs.Save();
    }

    static string Escape(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s) { if (c == '"' || c == '\\') sb.Append('\\'); sb.Append(c); }
        return sb.ToString();
    }

    // Firebase returns {"-Nabc":{"name":"Ryan","time":83.2,"date":"..."}, ...}
    static List<Entry> ParseEntries(string json)
    {
        var list = new List<Entry>();
        object root;
        try { root = MiniJson.Parse(json); } catch { return list; }
        if (root is Dictionary<string, object> dict)
        {
            foreach (var kv in dict)
                if (kv.Value is Dictionary<string, object> o)
                {
                    var e = new Entry
                    {
                        name = o.TryGetValue("name", out var n) ? Clean(n as string) : "?",
                        time = o.TryGetValue("time", out var t) ? Convert.ToSingle(t, CultureInfo.InvariantCulture) : 0f,
                        date = o.TryGetValue("date", out var d) ? d as string : ""
                    };
                    if (e.time > 0) list.Add(e);
                }
        }
        return list;
    }
}

// Tiny JSON reader (objects, arrays, strings, numbers, true/false/null).
public static class MiniJson
{
    public static object Parse(string s) { int i = 0; var v = Value(s, ref i); return v; }

    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Value(string s, ref int i)
    {
        Ws(s, ref i);
        if (i >= s.Length) return null;
        char c = s[i];
        if (c == '{') return Obj(s, ref i);
        if (c == '[') return Arr(s, ref i);
        if (c == '"') return Str(s, ref i);
        if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
        if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
        if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
        int st = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }

    static Dictionary<string, object> Obj(string s, ref int i)
    {
        var d = new Dictionary<string, object>();
        i++; Ws(s, ref i);
        if (i < s.Length && s[i] == '}') { i++; return d; }
        while (i < s.Length)
        {
            Ws(s, ref i);
            string k = Str(s, ref i);
            Ws(s, ref i); i++;                 // ':'
            d[k] = Value(s, ref i);
            Ws(s, ref i);
            if (i < s.Length && s[i] == ',') { i++; continue; }
            i++; break;                        // '}'
        }
        return d;
    }

    static List<object> Arr(string s, ref int i)
    {
        var l = new List<object>();
        i++; Ws(s, ref i);
        if (i < s.Length && s[i] == ']') { i++; return l; }
        while (i < s.Length)
        {
            l.Add(Value(s, ref i));
            Ws(s, ref i);
            if (i < s.Length && s[i] == ',') { i++; continue; }
            i++; break;
        }
        return l;
    }

    static string Str(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++;                                   // opening quote
        while (i < s.Length && s[i] != '"')
        {
            if (s[i] == '\\' && i + 1 < s.Length)
            {
                i++;
                char e = s[i];
                if (e == 'n') sb.Append('\n');
                else if (e == 't') sb.Append('\t');
                else if (e == 'u' && i + 4 < s.Length) { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                else sb.Append(e);
            }
            else sb.Append(s[i]);
            i++;
        }
        i++;                                   // closing quote
        return sb.ToString();
    }
}
