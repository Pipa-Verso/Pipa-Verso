// t25 (12/11): só leitura — "foto de raio" das 4 fachadas de prédios da cena (Play ou editor): raios horizontais de fora para dentro
// a cada 0,25 m. Cinza = parede de frente; LARANJA = vê-se a face de dentro (costas, material dos 2 lados); VERMELHO = face de
// costas com culling (some: vê-se o interior/o outro lado); AZUL = atravessa o prédio. ARG = nomes separados por ','; PNG + contagem
// em agentes_12-11/t25_predios/fotos/raio/<prefixo>_<nome>_<lado>.png. Vidro (fila de render >= 3000) não conta como parede.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@", PRE = "@PRE@";
  public static string Run() {
    var sb = new StringBuilder(); var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var nome in ARG.Split(',')) {
      var t = todos.FirstOrDefault(x => x.name == nome); if (t == null) { sb.Append(nome + ":nao achei; "); continue; }
      var V = new List<Vector3>(); var cull = new List<int>();
      foreach (var r in t.GetComponentsInChildren<MeshRenderer>(false)) {
        if (!r.enabled || r.name.EndsWith("_LOD1")) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        var m = mf.sharedMesh; Vector3[] vs; try { vs = m.vertices; } catch { continue; } if (vs.Length == 0) continue;
        var M = r.localToWorldMatrix; bool esp = M.determinant < 0;
        for (int s = 0; s < m.subMeshCount && s < r.sharedMaterials.Length; s++) {
          var mat = r.sharedMaterials[s]; if (!mat || mat.renderQueue >= 3000) continue;
          int c = 2; if (mat.HasProperty("_Cull")) c = (int)mat.GetFloat("_Cull");
          var ix = m.GetTriangles(s);
          for (int i = 0; i < ix.Length; i += 3) { V.Add(M.MultiplyPoint3x4(vs[ix[i]])); if (esp) { V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); } else { V.Add(M.MultiplyPoint3x4(vs[ix[i + 1]])); V.Add(M.MultiplyPoint3x4(vs[ix[i + 2]])); } cull.Add(c); }
        }
      }
      int nt = cull.Count; if (nt == 0) { sb.Append(nome + ":sem malha; "); continue; }
      var b = new Bounds(V[0], Vector3.zero); foreach (var v in V) b.Encapsulate(v);
      sb.Append($"{nome} tri={nt} caixa={b.min:F0}..{b.max:F0}: ");
      // lados: 0 de -X olhando +X, 1 de +X, 2 de -Z, 3 de +Z
      string[] ln = { "deMenosX", "deMaisX", "deMenosZ", "deMaisZ" };
      for (int lado = 0; lado < 4; lado++) {
        int eixo = lado < 2 ? 0 : 2, outro = lado < 2 ? 2 : 0; float sin = (lado % 2 == 0) ? 1 : -1;
        var D = Vector3.zero; D[eixo] = sin; float passo = 0.25f;
        int W = Mathf.CeilToInt(b.size[outro] / passo), H = Mathf.CeilToInt(b.size.y / passo);
        // balde por célula de 1 m (y, w)
        int BW = Mathf.CeilToInt(b.size[outro]) + 1, BH = Mathf.CeilToInt(b.size.y) + 1; var bal = new List<int>[BW * BH];
        for (int k = 0; k < nt; k++) { Vector3 a = V[3 * k], bb = V[3 * k + 1], cc = V[3 * k + 2];
          int y0 = Mathf.Clamp((int)(Mathf.Min(a.y, bb.y, cc.y) - b.min.y), 0, BH - 1), y1 = Mathf.Clamp((int)(Mathf.Max(a.y, bb.y, cc.y) - b.min.y), 0, BH - 1);
          int w0 = Mathf.Clamp((int)(Mathf.Min(a[outro], bb[outro], cc[outro]) - b.min[outro]), 0, BW - 1), w1 = Mathf.Clamp((int)(Mathf.Max(a[outro], bb[outro], cc[outro]) - b.min[outro]), 0, BW - 1);
          for (int y = y0; y <= y1; y++) for (int w = w0; w <= w1; w++) { var l = bal[y * BW + w] ??= new List<int>(); l.Add(k); } }
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); int ok = 0, dentro = 0, vaza = 0, furo = 0;
        for (int iy = 0; iy < H; iy++) for (int iw = 0; iw < W; iw++) {
          float y = b.min.y + (iy + 0.5f) * passo, w = b.min[outro] + (iw + 0.5f) * passo;
          var o = Vector3.zero; o.y = y; o[outro] = w; o[eixo] = sin > 0 ? b.min[eixo] - 1 : b.max[eixo] + 1;
          var l = bal[Mathf.Clamp((int)(y - b.min.y), 0, BH - 1) * BW + Mathf.Clamp((int)(w - b.min[outro]), 0, BW - 1)];
          float best = 1e9f; int bk = -1;
          if (l != null) foreach (var k in l) { Vector3 v0 = V[3 * k], e1 = V[3 * k + 1] - v0, e2 = V[3 * k + 2] - v0; var h = Vector3.Cross(D, e2); float det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-9f) continue; float f = 1 / det; var s = o - v0; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) continue;
            var q = Vector3.Cross(s, e1); float vv = f * Vector3.Dot(D, q); if (vv < 0 || u + vv > 1) continue; float tt = f * Vector3.Dot(e2, q); if (tt > 1e-4f && tt < best) { best = tt; bk = k; } }
          Color c; int px = sin > 0 ? iw : W - 1 - iw; if (lado >= 2) px = sin > 0 ? W - 1 - iw : iw;
          if (bk < 0) { c = new Color(0.16f, 0.35f, 0.9f); furo++; }
          else { var n = Vector3.Cross(V[3 * bk + 1] - V[3 * bk], V[3 * bk + 2] - V[3 * bk]).normalized; float d = Vector3.Dot(n, D);
            // Unity: frente = enrolamento horário visto pela câmera -> normal geométrica (Cross) aponta PARA a câmera = d < 0? (Unity usa mão esquerda)
            bool frente = d < 0.2f; // raspando (|d|<0,2: quina/laje fina) conta como parede
            if (frente) { float g = 0.35f + 0.55f * Mathf.Abs(d); c = new Color(g, g, g); ok++; }
            else if (cull[bk] == 0) { c = new Color(1f, 0.6f, 0f); dentro++; } else { c = new Color(0.9f, 0.1f, 0.1f); vaza++; } }
          tex.SetPixel(px, iy, c); }
        System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/raio/{PRE}_{nome}_{ln[lado]}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        sb.Append($"{ln[lado]} ok={ok} dentro={dentro} vaza={vaza} furo={furo}; ");
      }
      sb.Append(" | ");
    }
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t25_predios/fotos/raio/{PRE}.txt", sb.ToString());
    return sb.ToString();
  }
}
