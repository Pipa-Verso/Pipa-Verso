// [07/10/2026] Item 5 (buraco atrás da parede): raio de cima a cada 1 m na cidade inteira. Buraco = nada embaixo (vazio) ou a
// superfície mais alta de chão (< 1,5 m, normal p/ cima) está > 0,4 m abaixo da mediana dos 8 vizinhos a 2 m (poço/fenda funda).
// Agrupa em manchas; saída: tools/malha/unity/buracos.json.
using UnityEngine; using UnityEditor; using Unity.Collections; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms();
  float X0 = -230, X1 = 1040, Z0 = -150, Z1 = 580, S = 1f; int NX = (int)((X1 - X0) / S), NZ = (int)((Z1 - Z0) / S);
  var alt = new float[NX * NZ]; var nome = new string[NX * NZ];
  const int MH = 6; int lote = NX * 32;
  var cmds = new NativeArray<RaycastCommand>(lote, Allocator.TempJob); var res = new NativeArray<RaycastHit>(lote * MH, Allocator.TempJob);
  var qp = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, false);
  try { for (int j0 = 0; j0 < NZ; j0 += 32) { int nj = Mathf.Min(32, NZ - j0), n = nj * NX;
      for (int k = 0; k < n; k++) { int i = k % NX, j = j0 + k / NX; cmds[k] = new RaycastCommand(new Vector3(X0 + (i + 0.37f) * S, 80f, Z0 + (j + 0.37f) * S), Vector3.down, qp, 200f); }
      for (int k = n; k < lote; k++) cmds[k] = new RaycastCommand(Vector3.zero, Vector3.down, qp, 0.0001f);
      RaycastCommand.ScheduleBatch(cmds, res, 256, MH).Complete();
      for (int k = 0; k < n; k++) { int i = k % NX, j = j0 + k / NX; float best = float.NaN; string nm = null;
        for (int q = 0; q < MH; q++) { var h = res[k * MH + q]; if (h.collider == null) break; if (h.normal.y < 0.7f || h.point.y > 1.5f || h.collider.attachedRigidbody) continue; if (float.IsNaN(best) || h.point.y > best) { best = h.point.y; nm = h.collider.name; } }
        alt[j * NX + i] = best; nome[j * NX + i] = nm; } } }
  finally { cmds.Dispose(); res.Dispose(); }
  var bur = new bool[NX * NZ]; var tipo = new string[NX * NZ];
  for (int j = 2; j < NZ - 2; j++) for (int i = 2; i < NX - 2; i++) { int c = j * NX + i; float a = alt[c];
    var viz = new List<float>(); foreach (var (di, dj) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2), (-2, -2), (2, 2), (-2, 2), (2, -2) }) { float v = alt[(j + dj) * NX + i + di]; if (!float.IsNaN(v)) viz.Add(v); }
    if (viz.Count < 6) continue; viz.Sort(); float med = viz[viz.Count / 2];
    if (float.IsNaN(a)) { if (med > -0.5f) { bur[c] = true; tipo[c] = "vazio"; } }
    else if (med - a > 0.4f && viz.Count(v => v - a > 0.4f) >= 6) { bur[c] = true; tipo[c] = "poço " + nome[c]; } }
  var vis = new bool[NX * NZ]; var M = new List<(int n, float x, float z, string t)>();
  for (int c0 = 0; c0 < NX * NZ; c0++) { if (!bur[c0] || vis[c0]) continue; var st = new Stack<int>(); st.Push(c0); vis[c0] = true; int n = 0; float sx = 0, sz = 0;
    while (st.Count > 0) { int c = st.Pop(); n++; sx += c % NX; sz += c / NX; foreach (var d in new[] { 1, -1, NX, -NX }) { int m = c + d; if (m >= 0 && m < NX * NZ && bur[m] && !vis[m]) { vis[m] = true; st.Push(m); } } }
    M.Add((n, X0 + sx / n * S, Z0 + sz / n * S, tipo[c0])); }
  M = M.OrderByDescending(m => m.n).ToList();
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/buracos.json", new Newtonsoft.Json.Linq.JArray(M.Select(m => new Newtonsoft.Json.Linq.JArray(m.n, m.x, m.z, m.t))).ToString());
  return $"buracos: {M.Count} manchas, {M.Sum(m => m.n)} m². Maiores: " + string.Join(" | ", M.Take(30).Select(m => $"{m.n}m² ({m.x:F0},{m.z:F0}) {m.t}"));
} }
