using UnityEngine; using System.Text; using System.Collections.Generic;
// P07 (24/11), em Play: para cada ponto em que uma pipa prendeu (gancho do ObstaculosPipa, lido de Resources/obstaculos_pipa.bytes),
// a distância até o FIO VISÍVEL mais perto (malha ativa e desenhada de fiação/ramal/cabo na cena carregada). > 0,5 m = a pipa ficou
// presa num ponto onde não se vê fio (arquivo de obstáculos velho, anterior à rede do P05). Arg "-56.4,14.4,-28.7;-56.3,13.6,-15.3;-56.2,14.5,-21.7" = "x,y,z;x,y,z;...".
public static class Script {
  static bool EhFio(Transform t) {
    for (var p = t; p != null; p = p.parent) { var n = p.name; if (n.Contains("Fiacao") || n.Contains("Fios") || n.Contains("Ramal") || n.Contains("Cabos") || n.StartsWith("Fio")) return true; }
    return false;
  }
  /// Distância do ponto p ao triângulo abc (Ericson, Real-Time Collision Detection, 5.1.5).
  static float DistTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
    if (d1 <= 0f && d2 <= 0f) return (p - a).magnitude;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
    if (d3 >= 0f && d4 <= d3) return (p - b).magnitude;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return (p - (a + ab * (d1 / (d1 - d3)))).magnitude;
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
    if (d6 >= 0f && d5 <= d6) return (p - c).magnitude;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return (p - (a + ac * (d2 / (d2 - d6)))).magnitude;
    float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return (p - (b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))))).magnitude;
    float den = 1f / (va + vb + vc); return (p - (a + ab * (vb * den) + ac * (vc * den))).magnitude;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var fios = new List<MeshRenderer>(); foreach (var r in rs) if (r.enabled && EhFio(r.transform)) fios.Add(r);
    sb.AppendLine($"malhas de fio visíveis carregadas: {fios.Count}");
    int longe = 0, total = 0;
    foreach (var s in "-56.4,14.4,-28.7;-56.3,13.6,-15.3;-56.2,14.5,-21.7".Split(';')) {
      var c = s.Split(','); if (c.Length < 3) continue; total++;
      var g = new Vector3(float.Parse(c[0], ci), float.Parse(c[1], ci), float.Parse(c[2], ci));
      float best = float.MaxValue; string nome = "-";
      // LOD0 primeiro (o que se vê de perto); o "_medio"/"_longe" é o proxy de longe, com a barriga do fio simplificada
      bool temLod0 = false; foreach (var r in fios) if (!r.name.EndsWith("_medio") && !r.name.EndsWith("_longe") && r.bounds.SqrDistance(g) < 4f) { temLod0 = true; break; }
      foreach (var r in fios) {
        if (temLod0 && (r.name.EndsWith("_medio") || r.name.EndsWith("_longe"))) continue;
        var b = r.bounds; b.Expand(1f); if (b.SqrDistance(g) > best * best) continue;
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { float d0 = Mathf.Sqrt(r.bounds.SqrDistance(g)); if (d0 < best) { best = d0; nome = r.name + "(caixa)"; } continue; }
        // 24/11 (coordenador/P05): até a SUPERFÍCIE do cabo (ponto × triângulo), não até o vértice: os anéis do tubo ficam a 1–2 m
        var m = mf.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices; var tri = mf.sharedMesh.triangles;
        var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
        for (int i = 0; i + 2 < tri.Length; i += 3) { float d = DistTri(g, w[tri[i]], w[tri[i + 1]], w[tri[i + 2]]); if (d < best) { best = d; nome = r.name; } }
      }
      if (best > 0.05f) longe++;
      sb.AppendLine($"  gancho {g:F1}: fio visível mais perto a {best * 100f:F1} cm ({nome}, {(temLod0 ? "LOD0" : "só o proxy de longe carregado")}){(best > 0.05f ? "  <- > 5 cm" : "")}");
    }
    sb.AppendLine($"{longe} de {total} ganchos a mais de 5 cm do fio visível");
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/fio_visivel.txt", $"--- {System.DateTime.Now:dd/MM HH:mm}\n" + sb);
    return sb.ToString();
  }
}
