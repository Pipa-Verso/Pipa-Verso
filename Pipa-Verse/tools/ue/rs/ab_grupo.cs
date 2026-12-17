// 20/10/2026: teste A/B em Play — mede batches/triângulos/tempo de quadro com um grupo LIGADO e DESLIGADO (30 quadros cada), com a
// câmera parada. ARG = nomes de objetos (raiz ou filho de ReeloCityBairros), separados por "|". Grava tools/otimiza/ab_grupo.txt.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  static List<GameObject> alvos; static int fase, q; static long bat, tri; static float ms; static List<string> saida; static int idx;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    alvos = new List<GameObject>(); var bairros = GameObject.Find("ReeloCityBairros");
    foreach (var n in ARG.Split('|')) { var g = GameObject.Find(n); if (g == null && bairros != null) { var t = bairros.transform.Find(n); if (t) g = t.gameObject; } if (g != null) alvos.Add(g); }
    saida = new List<string>(); idx = 0; fase = 0; q = 0; bat = tri = 0; ms = 0;
    EditorApplication.update -= Passo; EditorApplication.update += Passo; return "A/B de " + string.Join(",", alvos.Select(a => a.name));
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    if (idx >= alvos.Count) { EditorApplication.update -= Passo; System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/otimiza/ab_grupo.txt", saida); return; }
    q++; if (q > 10) { bat += UnityStats.batches; tri += UnityStats.triangles; ms += Time.unscaledDeltaTime * 1000f; }
    if (q < 40) return;
    int n = q - 10; string est = fase == 0 ? "ligado" : "desligado";
    saida.Add($"{alvos[idx].name} {est}: batches {bat / n}, tri {tri / n / 1000}k, quadro {ms / n:F1} ms");
    bat = tri = 0; ms = 0; q = 0;
    if (fase == 0) { alvos[idx].SetActive(false); fase = 1; } else { alvos[idx].SetActive(true); fase = 0; idx++; }
  }
}
