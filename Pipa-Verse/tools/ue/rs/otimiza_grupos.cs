// 20/10/2026: em Play, quanto cada grupo da cena custa no quadro: desliga um grupo por vez (10 quadros), lê batches/triângulos
// (UnityStats) e religa. Grupos = filhos de ReeloCityBairros e as outras raízes grandes da cena. Escreve tools/otimiza/grupos.txt.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/otimiza/grupos.txt";
  static List<GameObject> grupos; static int idx, espera; static long baseTri, baseBat; static List<string> saida;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    grupos = new List<GameObject>();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    foreach (var r in cena.GetRootGameObjects()) {
      if (!r.activeSelf) continue;
      if (r.name == "ReeloCityBairros") { foreach (Transform c in r.transform) if (c.gameObject.activeSelf) grupos.Add(c.gameObject); }
      else if (r.GetComponentsInChildren<Renderer>(false).Length > 20) grupos.Add(r); }
    idx = -1; espera = 12; saida = new List<string>(); EditorApplication.update += Passo;
    return $"medindo {grupos.Count} grupos";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    if (--espera > 0) return;
    if (idx == -1) { baseTri = UnityStats.triangles; baseBat = UnityStats.batches; saida.Add($"BASE triângulos {baseTri / 1000}k batches {baseBat}"); }
    else { long t = UnityStats.triangles, b = UnityStats.batches; grupos[idx].SetActive(true);
      saida.Add($"{(baseTri - t) / 1000,7}k tri {baseBat - b,6} batches  {grupos[idx].name}"); }
    idx++;
    if (idx >= grupos.Count) { EditorApplication.update -= Passo;
      System.IO.File.WriteAllLines(ARQ, saida.Take(1).Concat(saida.Skip(1).OrderByDescending(s => long.Parse(s.Trim().Split('k')[0])))); return; }
    grupos[idx].SetActive(false); espera = 12;
  }
}
