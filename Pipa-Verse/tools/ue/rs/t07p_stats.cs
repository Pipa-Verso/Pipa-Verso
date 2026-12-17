// 29/10 T07 desempenho: SÓ LEITURA — por modelo de casa (Quadras + Quadras_T07): nº de casas, tris LOD0/LOD1, alturas de transição do LODGroup, renderers por casa, peças mais pesadas.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new StringBuilder(); var mod = new Dictionary<string, (int n, int t0, int t1, int r0, string lods, string pesadas)>();
  foreach (var g in new[] { "ReeloCityBairros/CasasNovas/Quadras", "ReeloCityBairros/CasasNovas/Quadras_T07", "ReeloCityBairros/CasasNovas/Praca", "ReeloCityBairros/CasasNovas/LajeNova_Favela" }) foreach (Transform u in GameObject.Find(g).transform) {
    var nome = System.Text.RegularExpressions.Regex.Replace(u.name, @"^CasaNova_[A-Za-z0-9]+_\d+_|^CasaFavela_LN_\d+_|_c\d$", ""); if (g.EndsWith("Favela")) nome = "Favela_" + u.name.Split('_')[3];
    var lg = u.GetComponentInChildren<LODGroup>(); if (!lg) continue; var L = lg.GetLODs();
    int T(Renderer[] rs) => rs.Where(r => r).Sum(r => { var mf = r.GetComponent<MeshFilter>(); return mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0; });
    if (!mod.ContainsKey(nome)) { var pes = string.Join(",", L[0].renderers.Where(r => r).Select(r => (r.name, t: r.GetComponent<MeshFilter>()?.sharedMesh ? r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : 0)).OrderByDescending(x => x.t).Take(5).Select(x => x.name + ":" + x.t));
      mod[nome] = (0, T(L[0].renderers), L.Length > 1 ? T(L[1].renderers) : 0, L[0].renderers.Length, string.Join("/", L.Select(l => l.screenRelativeTransitionHeight.ToString("F3"))) + " fade=" + lg.fadeMode, pes); }
    var m = mod[nome]; m.n++; mod[nome] = m; }
  long tot0 = 0; foreach (var kv in mod.OrderByDescending(k => (long)k.Value.n * k.Value.t0)) { tot0 += (long)kv.Value.n * kv.Value.t0; sb.AppendLine($"{kv.Key}\tcasas={kv.Value.n}\ttris_LOD0={kv.Value.t0}\ttris_LOD1={kv.Value.t1}\trend_LOD0={kv.Value.r0}\tLODs={kv.Value.lods}\tpesadas={kv.Value.pesadas}"); }
  sb.Insert(0, $"total_tris_LOD0={tot0}\n"); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/stats_casas.txt", sb.ToString()); return "ok " + tot0; } }
