// [08/10/2026] Eduardo #2 (calçada com cunhas escuras): varredura de 20 cm. Fenda = o raio de cima acerta face NÃO deitada (parede/
// guia) ou piso > 3 cm abaixo, enquanto os pisos a ±0,4 m dos dois lados (x ou z) estão mais altos. Agrupa e lista com o objeto.
using UnityEngine; using UnityEditor; using Unity.Collections; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms();
  float X0 = -230, X1 = 1040, Z0 = -150, Z1 = 580, S = 0.2f; int NX = (int)((X1 - X0) / S), NZ = (int)((Z1 - Z0) / S);
  var qp = new QueryParameters(PipaVerse.Tri.MascaraCenario, false, QueryTriggerInteraction.Ignore, false);
  var marcas = new List<(float x, float z, string nome)>();
  int faixa = 40; var alt = new float[NX * (faixa + 4)]; var ny = new float[NX * (faixa + 4)]; var nm = new int[NX * (faixa + 4)];
  var nomes = new List<string>(); var idx = new Dictionary<Collider, int>();
  var cmds = new NativeArray<RaycastCommand>(NX * (faixa + 4), Allocator.TempJob); var res = new NativeArray<RaycastHit>(NX * (faixa + 4), Allocator.TempJob);
  try {
    for (int j0 = 0; j0 < NZ; j0 += faixa) {
      int nj = Mathf.Min(faixa + 4, NZ - j0 + 2); int n = nj * NX;
      for (int k = 0; k < n; k++) { int i = k % NX, j = j0 - 2 + k / NX; cmds[k] = new RaycastCommand(new Vector3(X0 + (i + 0.5f) * S, 1.6f, Z0 + (j + 0.5f) * S), Vector3.down, qp, 40f); }
      for (int k = n; k < cmds.Length; k++) cmds[k] = new RaycastCommand(Vector3.zero, Vector3.down, qp, 0.0001f);
      RaycastCommand.ScheduleBatch(cmds, res, 512, 1).Complete();
      for (int k = 0; k < n; k++) { var h = res[k]; if (h.collider == null) { alt[k] = float.NaN; continue; } alt[k] = h.point.y; ny[k] = h.normal.y;
        if (!idx.TryGetValue(h.collider, out var c)) { c = nomes.Count; idx[h.collider] = c; nomes.Add((h.collider.transform.parent ? h.collider.transform.parent.name + "/" : "") + h.collider.name); } nm[k] = c; }
      for (int jj = 2; jj < nj - 2; jj++) for (int i = 2; i < NX - 2; i++) {
        int k = jj * NX + i; float a = alt[k]; if (float.IsNaN(a) || a > 1.3f) continue;
        bool parede = ny[k] < 0.7f;
        bool hx = Alto(k - 2, a) && Alto(k + 2, a), hz = Alto(k - 2 * NX, a) && Alto(k + 2 * NX, a);
        if ((parede || true) && (hx || hz) && (parede || Fundo(k, a, hx))) { int j = j0 - 2 + jj; marcas.Add((X0 + (i + 0.5f) * S, Z0 + (j + 0.5f) * S, nomes[nm[k]])); }
      }
      bool Alto(int q, float a) => q >= 0 && q < alt.Length && !float.IsNaN(alt[q]) && ny[q] > 0.9f && alt[q] - a > 0.03f && alt[q] - a < 0.6f;
      bool Fundo(int q, float a, bool emX) => true;
    }
  } finally { cmds.Dispose(); res.Dispose(); }
  // agrupa em manchas de 1 m
  var grupos = marcas.GroupBy(m => (Mathf.FloorToInt(m.x / 3f), Mathf.FloorToInt(m.z / 3f))).Select(g => (n: g.Count(), x: g.Average(m => m.x), z: g.Average(m => m.z), nome: g.GroupBy(m => m.nome).OrderByDescending(q => q.Count()).First().Key)).OrderByDescending(g => g.n).ToList();
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/fendas_finas.json", new Newtonsoft.Json.Linq.JArray(grupos.Select(g => new Newtonsoft.Json.Linq.JArray(g.n, g.x, g.z, g.nome))).ToString());
  var porObj = grupos.GroupBy(g => g.nome).Select(g => g.Key + "=" + g.Count()).Take(15);
  return $"pontos {marcas.Count}, manchas 3 m {grupos.Count} | por objeto: {string.Join(", ", porObj)} | maiores: " + string.Join(" | ", grupos.Take(15).Select(g => $"{g.n} ({g.x:F1},{g.z:F1}) {g.nome}"));
} }
