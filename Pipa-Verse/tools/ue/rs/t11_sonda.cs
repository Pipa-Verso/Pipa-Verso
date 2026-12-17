// T11 (20/10/2026) SÓ LEITURA: ruas curvas da Laje Nova (LN_Rua_Media, LN_Rampa_S) — a cada 2 m do eixo (malha_viaria.json),
// mede a largura de asfalto (raios p/ baixo) e a distância livre para cada lado (raios horizontais a 0,5/1,5/2,5 m do chão)
// e qual objeto bloqueia. Também lista renderers (malhas sem colisor) cuja malha entra a < 5 m do eixo na faixa de altura da rua.
// Saída: tools/agentes_20-10/T11/sonda.tsv e sonda_objs.tsv
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  public static string Run() {
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var sb = new System.Text.StringBuilder("rua\ts\tx\tz\ty\tasf_esq\tasf_dir\tlivre_esq\tobj_esq\tlivre_dir\tobj_dir\n");
    var eixos = new Dictionary<string, List<Vector2>>();
    foreach (var e in (JArray)J["_eixos"]) { var n = (string)e["nome"]; if (n != "LN_Rua_Media" && n != "LN_Rampa_S") continue;
      eixos[n] = ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList(); }
    foreach (var kv in eixos) {
      var a = kv.Value; float acum = 0, prox = 0;
      for (int i = 1; i < a.Count; i++) { var p0 = a[i - 1]; var p1 = a[i]; float L = Vector2.Distance(p0, p1); if (L < 1e-3f) continue; var tg = (p1 - p0) / L; var nr = new Vector2(-tg.y, tg.x);
        while (prox <= acum + L) { var P = p0 + tg * (prox - acum);
          float y = float.NaN; string chao = "";
          if (Physics.Raycast(new Vector3(P.x, 60, P.y), Vector3.down, out var h0, 120, ~0, QueryTriggerInteraction.Ignore)) { y = h0.point.y; chao = h0.collider.name; }
          // asfalto: raios p/ baixo de 0,25 em 0,25 m até sair do asfalto
          float[] asf = new float[2]; float[] livre = new float[2]; string[] obj = new string[2];
          for (int ld = 0; ld < 2; ld++) { var dir = ld == 0 ? nr : -nr;
            float d = 0; for (; d < 12; d += 0.25f) { var q = P + dir * d; if (!Physics.Raycast(new Vector3(q.x, y + 4, q.y), Vector3.down, out var hh, 8, ~0, QueryTriggerInteraction.Ignore)) break;
              var c = Cam(hh.collider.transform).ToLowerInvariant(); if (!c.Contains("asfalto")) break; }
            asf[ld] = d;
            float melhor = 15; string mo = "-";
            foreach (var hgt in new[] { 0.5f, 1.5f, 2.5f }) {
              var o = new Vector3(P.x, (float.IsNaN(y) ? 0 : y) + hgt, P.y); var dd = new Vector3(dir.x, 0, dir.y);
              foreach (var hh in Physics.RaycastAll(o, dd, 15, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
                if (Vector3.Angle(hh.normal, Vector3.up) < 50) continue; // rampa/chão subindo não conta
                if (hh.distance < melhor) { melhor = hh.distance; mo = Cam(hh.collider.transform); } break; } }
            livre[ld] = melhor; obj[ld] = mo; }
          sb.Append($"{kv.Key}\t{prox:F0}\t{P.x:F1}\t{P.y:F1}\t{y:F2}\t{asf[0]:F2}\t{asf[1]:F2}\t{livre[0]:F2}\t{obj[0]}\t{livre[1]:F2}\t{obj[1]}\n");
          prox += 2f; }
        acum += L; }
    }
    System.IO.File.WriteAllText(D + "sonda.tsv", sb.ToString());
    // renderers que entram no corredor de 5 m (3,5 pista + 1,5 calçada) em qualquer eixo, na faixa de altura da rua
    var segs = new List<(Vector2 a, Vector2 b, string n)>(); foreach (var kv in eixos) for (int i = 1; i < kv.Value.Count; i++) segs.Add((kv.Value[i - 1], kv.Value[i], kv.Key));
    float Dist(Vector2 q, out string n) { float bd = 1e9f; n = ""; foreach (var s in segs) { var ab = s.b - s.a; float t = Mathf.Clamp01(Vector2.Dot(q - s.a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); float d = (s.a + ab * t - q).magnitude; if (d < bd) { bd = d; n = s.n; } } return bd; }
    var so = new System.Text.StringBuilder("caminho\tmin_dist\trua\tymin\tymax\tbx0\tbz0\tbx1\tbz1\tcolisor\n");
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var b = mr.bounds; if (b.max.x < -160 || b.min.x > 130 || b.max.z < 240 || b.min.z > 420) continue;
      var c = Cam(mr.transform); if (c.Contains("MalhaViaria") || c.StartsWith("Jogador")) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      // pré-filtro pela caixa
      float dc = Dist(new Vector2(b.center.x, b.center.z), out _); if (dc > 5 + new Vector2(b.extents.x, b.extents.z).magnitude) continue;
      Vector3[] V; try { V = m.vertices; } catch { continue; } if (V.Length == 0) continue;
      float md = 1e9f; string rn = ""; int passo = Mathf.Max(1, V.Length / 4000); float ymn = 1e9f, ymx = -1e9f;
      for (int i = 0; i < V.Length; i += passo) { var w = mr.transform.TransformPoint(V[i]); var d = Dist(new Vector2(w.x, w.z), out var n); if (d < 5f) { ymn = Mathf.Min(ymn, w.y); ymx = Mathf.Max(ymx, w.y); } if (d < md) { md = d; rn = n; } }
      if (md >= 5f) continue;
      so.Append($"{c}\t{md:F2}\t{rn}\t{ymn:F1}\t{ymx:F1}\t{b.min.x:F1}\t{b.min.z:F1}\t{b.max.x:F1}\t{b.max.z:F1}\t{(mr.GetComponent<Collider>() ? 1 : 0)}\n");
    }
    System.IO.File.WriteAllText(D + "sonda_objs.tsv", so.ToString());
    return "ok " + string.Join(",", eixos.Select(k => k.Key + ":" + k.Value.Count));
  }
}
