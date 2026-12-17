// T8 (18/11/2026, LOD das pipas-modelo): medição no Play. @ARG@:
//   rec                 -> (re)liga os gravadores (quadro, triângulos, batches), 240 quadros
//   ir X Z              -> leva o jogador ao ponto (Jogo.ConferirPor)
//   forcar N            -> LODGroup.ForceLOD(N) em todas as pipas de NPC montadas (-1 = normal; 0 = como se não houvesse LOD)
//   sem 0|1             -> 1 = esconde todos os renderizadores das pipas-modelo de NPC (mede o peso delas na tela por diferença)
//   medir NOME          -> por pipa montada: distância, nível de LOD calculado como o Unity, triângulos desse nível e do LOD0
using UnityEngine; using Unity.Profiling; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Linq;
public static class Script {
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly string[] NOMES = { "quadro", "tris", "batches", "render" };
  static ProfilerRecorder Novo(int i) {
    switch (i) {
      case 0: return ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 240);
      case 1: return ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 240);
      case 2: return ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 240);
      default: return ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop", 240);
    }
  }
  static double Media(ProfilerRecorder r) { int n = r.Count; if (n == 0) return -1; double s = 0; for (int i = 0; i < n; i++) s += r.GetSample(i).Value; return s / n; }
  static long Tris(Renderer rd) {
    Mesh m = rd is SkinnedMeshRenderer sk ? sk.sharedMesh : (rd.GetComponent<MeshFilter>() != null ? rd.GetComponent<MeshFilter>().sharedMesh : null);
    if (m == null) return 0; long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t;
  }
  static List<LODGroup> Grupos() {
    var l = new List<LODGroup>();
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (mis == null) return l;
    var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", BF).GetValue(mis);
    foreach (var e in lista) {
      var k = (PipaVerse.Pipa)e.GetType().GetField("kite", BF).GetValue(e);
      var raiz = k != null && k.Linha != null ? k.Linha.transform.parent : null; if (raiz == null || k.Descarregada) continue;
      foreach (var g in raiz.GetComponentsInChildren<LODGroup>(false)) l.Add(g);
    }
    return l;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var a = arg.Split(' ');
    if (a[0] == "rec") {
      for (int i = 0; i < NOMES.Length; i++) { var k = "t8_" + NOMES[i]; if (System.AppDomain.CurrentDomain.GetData(k) is ProfilerRecorder v) v.Dispose(); System.AppDomain.CurrentDomain.SetData(k, Novo(i)); }
      return "gravadores ligados";
    }
    if (a[0] == "ir") {
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
      var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF);
      var r = mi.Invoke(j, new object[] { new Vector3(float.Parse(a[1], CultureInfo.InvariantCulture), float.NaN, float.Parse(a[2], CultureInfo.InvariantCulture)) });
      return "jogador em " + r;
    }
    if (a[0] == "limiar") { float l0 = float.Parse(a[1], CultureInfo.InvariantCulture); var gs = Grupos(); foreach (var g in gs) { var l = g.GetLODs(); if (l.Length > 0) { l[0].screenRelativeTransitionHeight = l0; g.SetLODs(l); } } return $"LOD0 até {l0} da tela em {gs.Count} pipas"; }
    if (a[0] == "bias") { QualitySettings.lodBias = float.Parse(a[1], CultureInfo.InvariantCulture); return "lodBias=" + QualitySettings.lodBias; }
    if (a[0] == "forcar") { int n = int.Parse(a[1]); var gs = Grupos(); foreach (var g in gs) g.ForceLOD(n); return $"ForceLOD({n}) em {gs.Count} pipas"; }
    if (a[0] == "sem") { bool s = a[1] == "1"; var lst = System.AppDomain.CurrentDomain.GetData("t8_sem") as List<Renderer>; if (lst == null) { lst = new List<Renderer>(); System.AppDomain.CurrentDomain.SetData("t8_sem", lst); }
      if (s) { foreach (var g in Grupos()) foreach (var rd in g.GetComponentsInChildren<Renderer>(true)) if (rd.enabled) { rd.enabled = false; lst.Add(rd); } }
      else { foreach (var rd in lst) if (rd != null) rd.enabled = true; lst.Clear(); }
      return $"sem={s} renderizadores guardados {lst.Count}"; }
    if (a[0] != "medir") return "arg? " + arg;
    var cam = Camera.main; var cp = cam.transform.position; float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad); float bias = QualitySettings.lodBias;
    int n0 = 0, n1 = 0, n2 = 0, nc = 0, pipas = 0, rendsVis = 0; long trisLod = 0, trisLod0 = 0, trisVis = 0, trisVisLod0 = 0;
    var linhas = new List<string>();
    foreach (var g in Grupos()) {
      pipas++;
      var lods = g.GetLODs(); var t = g.transform; var s = t.lossyScale; float esc = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
      var refw = t.TransformPoint(g.localReferencePoint); float d = Vector3.Distance(cp, refw);
      float rel = g.size * esc / (2f * d * tanHalf) * bias;
      int nivel = lods.Length; for (int i = 0; i < lods.Length; i++) if (rel >= lods[i].screenRelativeTransitionHeight) { nivel = i; break; }
      if (nivel == 0) n0++; else if (nivel == 1) n1++; else if (nivel == 2) n2++; else nc++;
      long tl = 0, t0 = 0;
      for (int i = 0; i < lods.Length; i++) foreach (var rd in lods[i].renderers) { if (rd == null) continue; long tr = Tris(rd); if (i == 0) t0 += tr; if (i == nivel) tl += tr; if (rd.isVisible) { rendsVis++; trisVis += tr; if (i == 0) trisVisLod0 += tr; } }
      trisLod += tl; trisLod0 += t0;
      linhas.Add(string.Format(CultureInfo.InvariantCulture, "{0:0}m/{1:0.000}/L{2}/{3}", d, rel, nivel, tl));
    }
    string rv(int i) { var k = "t8_" + NOMES[i]; return System.AppDomain.CurrentDomain.GetData(k) is ProfilerRecorder v ? Media(v).ToString("0", CultureInfo.InvariantCulture) : "-"; }
    double q = System.AppDomain.CurrentDomain.GetData("t8_quadro") is ProfilerRecorder rq ? Media(rq) / 1e6 : -1;
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = jg != null ? (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BF).GetValue(jg) : null;
    string res = string.Format(CultureInfo.InvariantCulture,
      "{0} {1:HH:mm:ss} jogador=({2:0},{3:0}) lodBias={4} fov={5:0} | pipas montadas {6}: LOD0 {7}, LOD1 {8}, LOD2 {9}, culled {10} | tris das pipas no nível calculado {11}, se tudo LOD0 {12} | renderizadores visíveis {13} ({14} tris; dos quais LOD0 {15}) | quadro {16:0.00} ms, triângulos da tela {17}, batches {18} | UnityStats tris {19} | {20}",
      a.Length > 1 ? a[1] : "-", System.DateTime.Now, jog != null ? jog.Posicao.x : 0, jog != null ? jog.Posicao.z : 0, bias, cam.fieldOfView, pipas, n0, n1, n2, nc, trisLod, trisLod0, rendsVis, trisVis, trisVisLod0, q, rv(1), rv(2), UnityEditor.UnityStats.triangles, string.Join(" ", linhas));
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t8_pipas_lod/medidas.txt", res + "\n");
    return res;
  }
}
