// 20/10/2026: em Play, junta por 60 s todo erro, exceção e aviso do jogo (Application.logMessageReceived), conta os repetidos e
// grava tools/otimiza/erros_play.txt (mensagem + 1ª linha do rastro). Mensagem repetida = custo de quadro no .exe.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/otimiza/erros_play.txt";
  static readonly Dictionary<string, (int n, LogType t, string rastro)> vistos = new Dictionary<string, (int, LogType, string)>(); static double fim;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    vistos.Clear(); fim = EditorApplication.timeSinceStartup + 60;
    Application.logMessageReceived += Ouvir; EditorApplication.update += Fim; return "ouvindo 60 s";
  }
  static void Ouvir(string msg, string rastro, LogType t) {
    if (t == LogType.Log) return;
    var k = msg.Length > 200 ? msg.Substring(0, 200) : msg;
    vistos.TryGetValue(k, out var v); vistos[k] = (v.n + 1, t, v.rastro ?? (rastro ?? "").Split('\n').FirstOrDefault(l => l.Contains("PipaVerse") || l.Contains("Genies")) ?? ""); }
  static void Fim() {
    if (Application.isPlaying && EditorApplication.timeSinceStartup < fim) return;
    EditorApplication.update -= Fim; Application.logMessageReceived -= Ouvir;
    System.IO.File.WriteAllLines(ARQ, vistos.OrderByDescending(x => x.Value.n).Select(x => $"{x.Value.n,6}× {x.Value.t}  {x.Key}  ← {x.Value.rastro}"));
  }
}
