// 23/11/2026 (P04, pedido do coordenador): DESEMPENHO do conserto da pose T, no Play (só teste). modo novo =
//   "modo novo"       LodPersonagens ligado (o conserto: grafo manual, Animator ligado);
//   "modo semlod"     LodPersonagens desligado: todo Animator a cada quadro (o pior caso);
//   "modo congelado"  emula o de ANTES: Animator dos personagens a mais de 35 m da câmera desligado (congela, custo mínimo);
//   "medir <tag> <seg>"  grava ms/quadro do Main Thread, do PlayerLoop e dos marcadores de animação, e FPS, por <seg> s;
//   "ler".   Log em tools/pedidos_2026-11-23/p04_npcs/medidas/perf_<tag>.txt
using UnityEngine; using UnityEditor; using Unity.Profiling; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "modo novo";
  static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static List<(string nome, ProfilerRecorder r)> recs = new List<(string, ProfilerRecorder)>();
  static List<float> dts = new List<float>(); static Dictionary<string, List<double>> vals = new Dictionary<string, List<double>>();
  static double t0, dur; static string tag, id; static List<Animator> congelados = new List<Animator>();
  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(pasta + "perf_ultimo.txt") ? System.IO.File.ReadAllText(pasta + "perf_ultimo.txt") : "nada";
    if (!EditorApplication.isPlaying) return "fora do Play";
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>();
    if (a[0] == "modo") {
      foreach (var x in congelados) if (x != null) x.enabled = true; congelados.Clear();
      if (a[1] == "novo") { lod.enabled = true; return "modo novo (LOD ligado)"; }
      if (a[1] == "semlod") { lod.enabled = false; foreach (var an in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) an.enabled = true; foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) p.ModoManual(false); return "modo sem LOD (todo quadro)"; }
      if (a[1] == "congelado") {
        lod.enabled = false; var cam = Camera.main.transform.position; int n = 0;
        foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
          if (p.Animator == null || p.GetComponentInParent<PipaVerse.Jogador>() != null) continue;
          p.ModoManual(false);
          if ((p.transform.position - cam).sqrMagnitude > 35f * 35f) { p.Animator.enabled = false; congelados.Add(p.Animator); n++; }
        }
        return "modo congelado (como antes): " + n + " Animators desligados";
      }
    }
    if (a[0] == "medir") {
      tag = a[1]; dur = double.Parse(a[2]); dts.Clear(); vals.Clear();
      foreach (var r in recs) r.r.Dispose(); recs.Clear();
      void Add(string nome, ProfilerCategory cat) { var r = ProfilerRecorder.StartNew(cat, nome, 1); recs.Add((nome, r)); vals[nome] = new List<double>(); }
      Add("Main Thread", ProfilerCategory.Internal); Add("PlayerLoop", ProfilerCategory.Internal);
      Add("PV.Lod.AnimarPorDistancia", ProfilerCategory.Scripts); Add("Director.ProcessFrame", ProfilerCategory.Animation);
      Add("PreLateUpdate.DirectorUpdateAnimationBegin", ProfilerCategory.Internal); Add("PreLateUpdate.DirectorUpdateAnimationEnd", ProfilerCategory.Internal);
      t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_perf", id);
      EditorApplication.update -= Tick; EditorApplication.update += Tick;
      int anims = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Count(x => x.isActiveAndEnabled);
      return $"medindo {tag} {dur} s | Animators ligados agora: {anims}";
    }
    return "arg?";
  }
  static int ultimoQuadro;
  static void Tick() {
    if (SessionState.GetString("p04_perf", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == ultimoQuadro) return; ultimoQuadro = Time.frameCount;
    dts.Add(Time.unscaledDeltaTime);
    foreach (var (nome, r) in recs) if (r.Valid && r.Count > 0) vals[nome].Add(r.LastValue / 1e6);   // ns -> ms
    if (EditorApplication.timeSinceStartup - t0 < dur) return;
    EditorApplication.update -= Tick;
    var sb = new System.Text.StringBuilder();
    float media = dts.Count > 0 ? dts.Average() : 0f; var ord = dts.OrderBy(x => x).ToList(); float p95 = ord.Count > 0 ? ord[(int)(ord.Count * 0.95f)] : 0f;
    sb.AppendLine($"== perf {tag}: {dts.Count} quadros, FPS médio {(media > 0 ? 1f / media : 0):0.0} | quadro médio {media * 1000:0.0} ms, p95 {p95 * 1000:0.0} ms");
    foreach (var kv in vals) sb.AppendLine($"   {kv.Key}: {(kv.Value.Count > 0 ? kv.Value.Average() : double.NaN):0.000} ms (amostras {kv.Value.Count})");
    sb.AppendLine($"   Animators ligados: {Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Count(x => x.isActiveAndEnabled)}");
    foreach (var r in recs) r.r.Dispose(); recs.Clear();
    System.IO.Directory.CreateDirectory(pasta); System.IO.File.WriteAllText(pasta + "perf_" + tag + ".txt", sb.ToString()); System.IO.File.WriteAllText(pasta + "perf_ultimo.txt", sb.ToString());
  }
}
