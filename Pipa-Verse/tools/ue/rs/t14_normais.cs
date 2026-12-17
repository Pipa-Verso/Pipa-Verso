using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// T14: acha colisores com normais invertidas (chão virado para baixo; casca virada para dentro). Só lê.
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int n = 0, nf = 0; var vistos = new Dictionary<Mesh,string>();
  foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!mc.enabled || mc.convex || !mc.sharedMesh || mc.gameObject.layer == 12) continue; var m = mc.sharedMesh; if (!m.isReadable) continue; n++;
    var tr = mc.transform; var v = m.vertices; var t = m.triangles; var mat = tr.localToWorldMatrix;
    var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = mat.MultiplyPoint3x4(v[i]);
    var cen = mc.bounds.center; double aUp = 0, aDn = 0, aLat = 0, fora = 0, tot = 0;
    for (int i = 0; i < t.Length; i += 3) { var a = w[t[i]]; var b = w[t[i+1]]; var c = w[t[i+2]]; var cr = Vector3.Cross(b - a, c - a); float ar = cr.magnitude * 0.5f; if (ar < 1e-8f) continue; var nn = cr / (2 * ar);
      if (nn.y > 0.7f) aUp += ar; else if (nn.y < -0.7f) aDn += ar; else aLat += ar;
      var fc = (a + b + c) / 3f - cen; if (fc.sqrMagnitude > 1e-6f) { fora += ar * Vector3.Dot(nn, fc.normalized); tot += ar; } }
    float sc = tot > 0 ? (float)(fora / tot) : 0;
    bool chaoInv = aDn > 4 * aUp && aDn > 2 * aLat && aDn > 1.0;
    bool cascaInv = sc < -0.25f && tot > 2.0;
    if (chaoInv || cascaInv) { nf++; sb.AppendLine($"{(chaoInv?"CHAO_INV":"CASCA_INV")}\t{Caminho(tr)}\tup={aUp:F1} dn={aDn:F1} lat={aLat:F1} fora={sc:F2} v={v.Length} b={mc.bounds.center:F1}/{mc.bounds.size:F1} mesh={m.name}"); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/normais_invertidas.txt", sb.ToString());
  return $"colisores={n} invertidos={nf}";
}
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
