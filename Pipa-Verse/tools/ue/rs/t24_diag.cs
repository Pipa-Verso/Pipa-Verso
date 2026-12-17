using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
// T24 (21/10/2026): diagnóstico SÓ LEITURA da porta das Reelo Skate (cópia do t23_diag) — colisores no corredor da porta, varredura da cápsula do
// jogador (raio 0,32) da rua até dentro da loja, PortaAutomatica e grupos de vértices da SM_Calcada (paraciclo x calibrador).
public static class Script {
  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Play";
    Physics.SyncTransforms();
    var sb = new StringBuilder();
    var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    foreach (Transform pf in raiz.transform) {
      if (!pf.name.StartsWith("PF_loja_skate_")) continue;
      sb.AppendLine($"== {pf.name} pos {pf.position:F2} giro {pf.eulerAngles.y:F0}");
      var col = pf.Find("Colisores");
      if (col) foreach (var bc in col.GetComponentsInChildren<BoxCollider>(true))
        sb.AppendLine($"   col {bc.name} ativo={bc.enabled && bc.gameObject.activeInHierarchy} trig={bc.isTrigger} c={bc.center:F2} t={bc.size:F2}");
      var pa = pf.GetComponent<PipaVerse.PortaAutomatica>();
      sb.AppendLine(pa ? $"   PortaAutomatica esq={(pa.folhaEsq ? pa.folhaEsq.name : "NULL")} dir={(pa.folhaDir ? pa.folhaDir.name : "NULL")} alcance={pa.alcance} centro={pa.centroLocal:F2}" : "   SEM PortaAutomatica");
      // corredor da porta (local x −0,8..0,8, y 0,25..1,9, z −2..+3,2): todo colisor sólido que encosta
      var cw = pf.TransformPoint(new Vector3(0, 1.075f, 0.6f));
      foreach (var c in Physics.OverlapBox(cw, new Vector3(0.8f, 0.825f, 2.6f), pf.rotation, ~0, QueryTriggerInteraction.Ignore))
        sb.AppendLine($"   NO CORREDOR: {Cam(c.transform)} ({c.GetType().Name}) bounds {c.bounds.center:F2} {c.bounds.size:F2}");
      // varredura da cápsula do jogador: da rua (z +4) até dentro (z −1,5), no x da porta
      foreach (float x in new[] { 0f, -0.4f, 0.4f }) {
        var a = pf.TransformPoint(new Vector3(x, 0.32f + 0.25f, 4f)); var b = pf.TransformPoint(new Vector3(x, 1.8f - 0.32f, 4f));
        var dir = -pf.forward; float dist = 5.5f;
        var hits = Physics.CapsuleCastAll(a, b, 0.32f, dir, dist, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
        if (hits.Length == 0) sb.AppendLine($"   cápsula x={x}: livre da rua até z −1,5");
        foreach (var h in hits.Take(4)) sb.AppendLine($"   cápsula x={x}: bate em {Cam(h.collider.transform)} a {h.distance:F2} m (z local do centro {4f - h.distance:F2})");
      }
      // chão: raio para baixo na rua, na soleira e dentro
      foreach (float z in new[] { 3.2f, 2.0f, 0.6f, 0.07f, -0.5f, -1.5f }) {
        var o = pf.TransformPoint(new Vector3(0, 2.5f, z));
        if (Physics.Raycast(o, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) sb.AppendLine($"   chão z={z}: y={h.point.y:F3} ({Cam(h.collider.transform)})"); else sb.AppendLine($"   chão z={z}: NADA");
      }
      var calc = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.StartsWith("SM_Calcada"));
      if (calc && calc.sharedMesh) {
        var M = pf.worldToLocalMatrix * calc.transform.localToWorldMatrix; var v = calc.sharedMesh.vertices;
        Bounds? e = null, d = null;
        foreach (var p0 in v) { var p = M.MultiplyPoint3x4(p0); if (p.y < 0.03f) continue; if (p.x < 0) { if (e == null) e = new Bounds(p, Vector3.zero); else { var q = e.Value; q.Encapsulate(p); e = q; } } else { if (d == null) d = new Bounds(p, Vector3.zero); else { var q = d.Value; q.Encapsulate(p); d = q; } } }
        sb.AppendLine($"   SM_Calcada {calc.name}: {v.Length} vért; x<0 min {e?.min:F2} max {e?.max:F2}; x>0 min {d?.min:F2} max {d?.max:F2}");
      }
    }
    return sb.ToString();
  }
}
