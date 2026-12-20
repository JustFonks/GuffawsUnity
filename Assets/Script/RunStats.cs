using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

// Estatísticas da run atual. É static: qualquer script pode escrever aqui (RunStats.AddKill(...)).
// O RunManager faz Reset() no início de cada run.
public static class RunStats
{
    public static Dictionary<string, int> kills = new Dictionary<string, int>();   // tipo de inimigo -> quantos
    public static int totalKills;
    public static int damageDealt;
    public static int damageTaken;
    public static int roomsCleared;
    public static float time;            // segundos de jogo (sem contar pausas)
    public static bool bossDefeated;

    public static void Reset()
    {
        kills.Clear();
        totalKills = 0;
        damageDealt = 0;
        damageTaken = 0;
        roomsCleared = 0;
        time = 0f;
        bossDefeated = false;
    }

    public static void AddKill(string type, bool boss)
    {
        string key = CleanName(type);
        if (key == "") key = "Inimigo";

        int n;
        kills.TryGetValue(key, out n);
        kills[key] = n + 1;

        totalKills++;
        if (boss) bossDefeated = true;
    }

    // "Enemy (1)" e "Enemy(Clone)" passam a "Enemy"
    public static string CleanName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        return Regex.Replace(raw, @"\s*\(.*?\)", "").Trim();
    }

    public static int Score(int loops, bool won)
    {
        return totalKills * 100 + roomsCleared * 150 + loops * 1000
             + (won ? 2000 : 0);
    }

    public static string FormatTime(float t)
    {
        int s = Mathf.FloorToInt(t);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    public static string FormatNumber(int n)
    {
        return n.ToString("N0", CultureInfo.InvariantCulture);
    }

    // Recordes (guardados no PC do jogador)
    public static int BestScore { get { return PlayerPrefs.GetInt("best_score", 0); } }
    public static int BestLoop { get { return PlayerPrefs.GetInt("best_loop", 0); } }

    // Guarda os recordes. Devolve true se a pontuação bateu um recorde anterior.
    public static bool SaveRecords(int score, int loops)
    {
        int best = BestScore;
        bool isNew = best > 0 && score > best;

        if (score > best) PlayerPrefs.SetInt("best_score", score);
        if (loops > BestLoop) PlayerPrefs.SetInt("best_loop", loops);
        PlayerPrefs.Save();
        return isNew;
    }
}
