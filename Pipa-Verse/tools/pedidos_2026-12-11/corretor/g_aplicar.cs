// Pedido 11/12 item 9 — GUIA NOVA da esquina da img07 (12/12, plano aprovado). Passo 3 de 3: aplica guia_nova/edicoes.txt (do g_gerar.py)
// nas malhas da cena. R|objeto|sub|idx|x,y,z = triângulo a tirar (confere o 1º vértice em mundo, ±1 mm); N|objeto|sub|3×(pos, normal, uv, tangente) em
// MUNDO = triângulo novo. Tangente zero = copia a de um topo da mesma submelha. Conta os triângulos FORA da janela x 255–300, z 455–500 antes e
// depois (tem de dar igual). ARG = ANALISAR (só confere) | APLICAR (grava os .asset).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  static bool Fora(Vector3 a, Vector3 b, Vector3 c) { float x0 = Mathf.Min(a.x, b.x, c.x), x1 = Mathf.Max(a.x, b.x, c.x), z0 = Mathf.Min(a.z, b.z, c.z), z1 = Mathf.Max(a.z, b.z, c.z); return x1 < 255 || x0 > 300 || z1 < 455 || z0 > 500; }
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; var ci = CultureInfo.InvariantCulture; var lin = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor/guia_nova/edicoes.txt");
    string r = ap ? "APLICAR:" : "ANALISAR:";
    foreach (var obj in lin.Select(l => l.Split('|')[1]).Distinct()) {
      var go = GameObject.Find(obj); if (!go) return "não achei " + obj; var m = go.GetComponent<MeshFilter>().sharedMesh; var W = go.transform.localToWorldMatrix; var I = go.transform.worldToLocalMatrix;
      var v = m.vertices.ToList(); var nr = m.normals.ToList(); var uv = m.uv.ToList(); var tg = m.tangents.ToList(); var subs = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s).ToList()).ToList();
      var w = v.Select(p => W.MultiplyPoint3x4(p)).ToList();
      int foraAntes = 0; for (int s = 0; s < subs.Count; s++) for (int i = 0; i < subs[s].Count; i += 3) if (Fora(w[subs[s][i]], w[subs[s][i+1]], w[subs[s][i+2]])) foraAntes++;
      var tirar = new HashSet<(int, int)>(); int erro = 0; string err1 = "";
      foreach (var l in lin) { var c = l.Split('|'); if (c[0] != "R" || c[1] != obj) continue; int s = int.Parse(c[2]), idx = int.Parse(c[3]); var e = c[4].Split(',').Select(q => float.Parse(q, ci)).ToArray();
        if (s >= subs.Count || idx * 3 + 2 >= subs[s].Count || (w[subs[s][idx * 3]] - new Vector3(e[0], e[1], e[2])).magnitude > 1e-3f) { erro++; if (err1 == "") err1 = l; continue; } tirar.Add((s, idx)); }
      if (erro > 0) return $"{obj}: {erro} triângulos a tirar não conferem (ex.: {err1}) — malha não é a da base";
      var refTan = new Dictionary<int, Vector4>(); for (int s = 0; s < subs.Count; s++) for (int i = 0; i < subs[s].Count && tg.Count > 0; i += 3) { var n = Vector3.Cross(w[subs[s][i+1]] - w[subs[s][i]], w[subs[s][i+2]] - w[subs[s][i]]); if (n.sqrMagnitude > 1e-12f && n.normalized.y > 0.9f && !Fora(w[subs[s][i]], w[subs[s][i+1]], w[subs[s][i+2]])) { refTan[s] = tg[subs[s][i]]; break; } }
      float wRef = tg.Count > 0 ? tg[0].w : 1f;
      var novosSub = Enumerable.Range(0, subs.Count).Select(_ => new List<int>()).ToList(); int nNovos = 0;
      foreach (var l in lin) { var c = l.Split('|'); if (c[0] != "N" || c[1] != obj) continue; int s = int.Parse(c[2]);
        for (int k = 0; k < 3; k++) { var f = c[3 + k].Split(',').Select(q => float.Parse(q, ci)).ToArray(); var pw = new Vector3(f[0], f[1], f[2]); var nw = new Vector3(f[3], f[4], f[5]);
          v.Add(I.MultiplyPoint3x4(pw)); w.Add(pw); if (nr.Count > 0) nr.Add(I.MultiplyVector(nw).normalized); if (uv.Count > 0) uv.Add(new Vector2(f[6], f[7]));
          if (tg.Count > 0) { var tw = new Vector3(f[8], f[9], f[10]); if (tw.sqrMagnitude > 1e-12f) { var tl = I.MultiplyVector(tw).normalized; tg.Add(new Vector4(tl.x, tl.y, tl.z, wRef)); } else tg.Add(refTan.TryGetValue(s, out var rt) ? rt : new Vector4(1, 0, 0, 1)); }
          novosSub[s].Add(v.Count - 1); } nNovos++; }
      for (int s = 0; s < subs.Count; s++) { var ns = new List<int>(); for (int i = 0; i < subs[s].Count; i += 3) if (!tirar.Contains((s, i / 3))) { ns.Add(subs[s][i]); ns.Add(subs[s][i+1]); ns.Add(subs[s][i+2]); } ns.AddRange(novosSub[s]); subs[s] = ns; }
      int foraDepois = 0; for (int s = 0; s < subs.Count; s++) for (int i = 0; i < subs[s].Count; i += 3) if (Fora(w[subs[s][i]], w[subs[s][i+1]], w[subs[s][i+2]])) foraDepois++;
      r += $" | {go.name}: −{tirar.Count} +{nNovos} tri, fora da janela {foraAntes}→{foraDepois}";
      if (ap) { if (v.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); if (nr.Count > 0) m.SetNormals(nr); if (uv.Count > 0) m.SetUVs(0, uv); if (tg.Count > 0) m.SetTangents(tg);
        for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s); m.RecalculateBounds(); EditorUtility.SetDirty(m); r += " gravado"; } }
    if (ap) AssetDatabase.SaveAssets(); return r; } }
