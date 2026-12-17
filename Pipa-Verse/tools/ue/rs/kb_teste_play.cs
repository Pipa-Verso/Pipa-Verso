// [07/10/2026] Teste em Play dos golpes: clica (pelo código) 4 socos e depois 3 chutes, registra golpe/quadro e tira
// fotos da CÂMERA DO JOGO (ScreenCapture) no impacto. Só lê/aciona; nenhuma câmera extra. Log: tools/ue/fotos_luta/log.txt
using UnityEngine; using UnityEditor;
public static class Script {
    static double t0; static int passo; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
    static System.Text.StringBuilder log = new System.Text.StringBuilder();
    static readonly double[] cliques = { 0.0, 0.4, 0.85, 1.45, 4.5, 5.2, 6.3 };   // s: 4 socos (fila) e 3 chutes
    static readonly bool[] ehSoco = { true, true, true, true, false, false, false };
    public static string Run() {
        if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
        t0 = EditorApplication.timeSinceStartup; passo = 0; log.Clear(); ultimo = ""; fotos.Clear(); Application.runInBackground = true;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
        return "teste iniciado";
    }
    static string ultimo; static System.Collections.Generic.HashSet<string> fotos = new System.Collections.Generic.HashSet<string>();
    static void Log(string m, string st, LogType tp) { if (tp != LogType.Log || m.Contains("PoseCalculada")) log.AppendLine("[" + tp + "] " + m); }
    static void Tick() {
        if (!EditorApplication.isPlaying) { Fim(); return; }
        double t = EditorApplication.timeSinceStartup - t0;
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
        var g = j.GetComponent<PipaVerse.Golpes>();
        while (passo < cliques.Length && t >= cliques[passo]) {
            bool ok = ehSoco[passo] ? g.Bater() : g.Chutar();
            log.AppendLine(string.Format("{0:0.00}s clique {1} {2} -> {3}", t, passo + 1, ehSoco[passo] ? "esq" : "dir", ok)); passo++;
        }
        string estado = j.PoseCenaAtiva ? (j.PoseClipe + " q" + Mathf.FloorToInt(j.PoseQuadro)) : "livre";
        if (estado != ultimo) {
            log.AppendLine(string.Format("{0:0.00}s {1} peso={2:0.00}", t, estado, j.PesoCena));

            ultimo = estado;
        }
        int imp = j.PoseClipe != null && j.PoseClipe.Contains("circular") ? 10 : j.PoseClipe != null && (j.PoseClipe.Contains("teep") || j.PoseClipe.Contains("joelhada")) ? 9 : 6;
        if (j.PoseCenaAtiva && j.PoseClipe != null && !j.PoseClipe.Contains("guarda") && j.PoseQuadro >= imp && !fotos.Contains(j.PoseClipe)) {
            fotos.Add(j.PoseClipe); ScreenCapture.CaptureScreenshot(pasta + j.PoseClipe + "_q" + (int)j.PoseQuadro + ".png");
            log.AppendLine(string.Format("{0:0.00}s FOTO {1} q{2:0.0}", t, j.PoseClipe, j.PoseQuadro));
        }
        if (t > 10.5) Fim();
    }
    static void Fim() {
        EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        System.IO.File.WriteAllText(pasta + "log.txt", log.ToString());
    }
}
