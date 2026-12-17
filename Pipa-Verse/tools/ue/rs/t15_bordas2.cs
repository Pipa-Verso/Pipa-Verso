// T15 20/10: acha a linha EXATA das bordas com desnível >= 1 m sem proteção nas regiões das muretas removidas (leitura)
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static List<Collider> chao = new List<Collider>();
  public static float G(float x, float z, float yref) { float best = -999; foreach (var c in chao) if (c.Raycast(new Ray(new Vector3(x, yref + 2.5f, z), Vector3.down), out var h, 40) && h.point.y > best) best = h.point.y; return best; }
  public static (string nome, Rect r, float y)[] REG = { ("RuaAltaNorte", Rect.MinMaxRect(-126, 352, -97, 367), 12.4f), ("RuaMedia", Rect.MinMaxRect(-93, 309, -54, 331), 6.2f), ("Leste", Rect.MinMaxRect(84, 352, 108, 386), 12.4f) };
  public static string Run() {
    var zona = new Bounds(new Vector3(-10, 8, 330), new Vector3(300, 40, 200));
    foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
      if (!col.enabled || !col.gameObject.activeInHierarchy || !col.bounds.Intersects(zona)) continue; var n = col.name;
      if (n.Contains("Asfalto") || n.Contains("Calcada") || n.StartsWith("Chao") || n.StartsWith("Patamar") || n.StartsWith("Laje_Principal") || n.StartsWith("Praca_Piso") || n.StartsWith("Patio")) chao.Add(col);
    }
    var sb = new StringBuilder();
    foreach (var reg in REG) {
      var pts = Bordas(reg.r, reg.y, null);
      sb.Append($"{reg.nome}: {pts.Count} pontos de borda sem proteção\n");
      foreach (var l in Cadeias(pts)) sb.Append($"   linha {l.Count} pts, {Comp(l):F1} m: {l[0]:F1} -> {l[l.Count - 1]:F1}, queda média {l.Average(p => p.w):F1} m\n");
    }
    return sb.ToString();
  }
  public static float Comp(List<Vector4> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += Vector3.Distance(l[i], l[i - 1]); return s; }
  // x,y,z = ponto da borda (no piso), w = queda
  public static List<Vector4> Bordas(Rect r, float yref, HashSet<Collider> ignorar) {
    var res = new List<Vector4>(); var dirs = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
    for (float x = r.xMin; x <= r.xMax; x += 0.5f) for (float z = r.yMin; z <= r.yMax; z += 0.5f) {
      float g = G(x, z, yref); if (Mathf.Abs(g - yref) > 1.0f) continue;
      foreach (var d in dirs) {
        float g2 = G(x + d.x * 0.5f, z + d.y * 0.5f, g); if (g2 > g - 1.0f) continue;
        float a = 0, b = 0.5f; for (int k = 0; k < 8; k++) { float m = (a + b) / 2; if (G(x + d.x * m, z + d.y * m, g) > g - 0.3f) a = m; else b = m; }
        var e = new Vector3(x + d.x * a, g, z + d.y * a);
        if (res.Any(q => (new Vector3(q.x, q.y, q.z) - e).sqrMagnitude < 0.3f * 0.3f)) continue;
        // protegido? algo sólido (não chão) até 0,9 m da borda, entre +0,3 e +1,1 m
        bool prot = Physics.OverlapCapsule(e + Vector3.up * 0.3f, e + Vector3.up * 1.1f, 0.9f, ~0, QueryTriggerInteraction.Ignore)
          .Any(o => !chao.Contains(o) && (ignorar == null || !ignorar.Contains(o)));
        if (!prot) res.Add(new Vector4(e.x, e.y, e.z, g - G(e.x + d.x * 1.0f, e.z + d.y * 1.0f, g)));
      }
    }
    return res;
  }
  public static List<List<Vector4>> Cadeias(List<Vector4> pts) {
    var livres = new List<Vector4>(pts); var out_ = new List<List<Vector4>>();
    while (livres.Count > 0) {
      var l = new List<Vector4> { livres[0] }; livres.RemoveAt(0);
      for (int lado = 0; lado < 2; lado++) {
        while (true) {
          var ponta = lado == 0 ? l[l.Count - 1] : l[0]; int bi = -1; float bd = 0.9f;
          for (int i = 0; i < livres.Count; i++) { float d = Vector3.Distance(livres[i], ponta); if (d < bd) { bd = d; bi = i; } }
          if (bi < 0) break; if (lado == 0) l.Add(livres[bi]); else l.Insert(0, livres[bi]); livres.RemoveAt(bi);
        }
      }
      if (l.Count >= 4) out_.Add(l);
    }
    return out_;
  }
}
