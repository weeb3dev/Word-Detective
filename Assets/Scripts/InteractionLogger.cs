using System;
using System.IO;
using UnityEngine;

public class InteractionLogger : MonoBehaviour
{
    private StreamWriter _writer;
    private string _logPath;

    private void Awake()
    {
        _logPath = Path.Combine(Application.persistentDataPath, "interaction_log.csv");

        try
        {
            _writer = new StreamWriter(_logPath, append: false) { AutoFlush = true };
            _writer.WriteLine("timestamp,event,piece,glyph_id,player,zone,word,is_touched,story_id,scene,grade");
            Debug.Log($"[InteractionLogger] Logging to {_logPath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[InteractionLogger] Failed to open log file: {e.Message}");
        }
    }

    public void LogEvent(string eventType, string piece, int glyphId, int player,
        int zone, string word, bool isTouched, string storyId, int scene, int grade)
    {
        if (_writer == null) return;

        string ts = DateTime.Now.ToString("o");
        string row = $"{ts},{Escape(eventType)},{Escape(piece)},{glyphId},{player},{zone},{Escape(word)},{isTouched},{Escape(storyId)},{scene},{grade}";

        _writer.WriteLine(row);
        Debug.Log($"[InteractionLogger] {row}");
    }

    public void LogHintReveal(int zone, string word, int glyphId, string storyId, int scene, int grade)
    {
        LogEvent("hint_reveal", "wand", glyphId, 0, zone, word, false, storyId, scene, grade);
    }

    public void LogZoneEnter(int player, int zone, string word, bool isTouched, int glyphId,
        string storyId, int scene, int grade)
    {
        string piece = player == 1 ? "spoon" : "knife";
        LogEvent("zone_enter", piece, glyphId, player, zone, word, isTouched, storyId, scene, grade);
    }

    public void LogCommit(int player, int zone, string word, int glyphId,
        string storyId, int scene, int grade)
    {
        string piece = player == 1 ? "spoon" : "knife";
        LogEvent("commit", piece, glyphId, player, zone, word, false, storyId, scene, grade);
    }

    public void LogAgreement(int zone, string word, string storyId, int scene, int grade)
    {
        LogEvent("agreement", "", 0, 0, zone, word, false, storyId, scene, grade);
    }

    public void LogDisagreement(string storyId, int scene, int grade)
    {
        LogEvent("disagreement", "", 0, 0, -1, "", false, storyId, scene, grade);
    }

    public void LogResult(string word, string resultType, string storyId, int scene, int grade)
    {
        LogEvent("result_" + resultType, "", 0, 0, -1, word, false, storyId, scene, grade);
    }

    public string GetLogPath() => _logPath;

    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    private void OnDestroy()
    {
        if (_writer != null)
        {
            _writer.Flush();
            _writer.Close();
            _writer = null;
            Debug.Log("[InteractionLogger] Log file closed.");
        }
    }
}
