// [11/10/2026] Só leitura: para cada carro de ModelosCenario, a faixa mais perto, o lado do meio-fio (direita da faixa) e a distância.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var tr = PipaVerse.TrafegoCidade.Instancia; var sb = new StringBuilder();
    foreach (Transform c in GameObject.Find("ModelosCenario").transform) {
      if (!c.name.StartsWith("carro_")) continue;
      var rs = c.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      var q = b.center; float best = 1e9f; Vector3 pl = q, dir = Vector3.forward; int fid = -1;
      foreach (var f in tr.faixas.Concat(tr.conexoes)) for (int i = 1; i < f.p.Length; i++) {
        var a = f.p[i - 1]; var bb = f.p[i]; var ab = bb - a; ab.y = 0; float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
        var pp = a + ab * t; var d = q - pp; d.y = 0; if (d.magnitude < best) { best = d.magnitude; pl = pp; dir = ab.normalized; fid = f.id; } }
      var dirR = new Vector3(dir.z, 0, -dir.x);   // direita de quem anda na faixa
      string perfil = ""; float meioFio = -1;
      for (float x = 0; x <= 10f; x += 0.25f) { var o = pl + dirR * x + Vector3.up * 3; if (Physics.Raycast(o, Vector3.down, out var h, 6, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && h.collider.attachedRigidbody == null && !h.collider.transform.IsChildOf(c) && h.point.y > pl.y + 0.08f) { meioFio = x; perfil = h.collider.name; break; } }
      float meiaL = Mathf.Min(b.extents.x, b.extents.z);
      sb.AppendLine($"{c.name}: faixa {fid} a {best:0.00} m do eixo, meio-fio à direita a {meioFio:0.00} m ({perfil}), meia largura {meiaL:0.00}");
    }
    return sb.ToString();
  }
}
