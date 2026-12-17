// 29/10/2026 (cenário T14): só leitura — cápsula do jogador (r 0,32 h 1,84) da calçada (entrada) até o botão e o centro da cabine, nas 12 torres
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder(); const float R = 0.32f, H = 1.84f;
    foreach (var e in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).OrderBy(x=>x.torre)) {
      var ign = e.GetComponentsInChildren<Collider>(true).Where(c => c.name.ToLower().Contains("porta") || c.name.ToLower().Contains("folha") || c.name.ToLower().Contains("vidro") || c.isTrigger).ToArray();
      var pts = new[]{ e.entrada, e.terreo.chamar - Vector3.ProjectOnPlane(e.terreo.frente,Vector3.up).normalized*-0.6f, e.terreo.centro };
      string linha = e.torre + ":"; bool ok = true;
      for (int i = 0; i < pts.Length - 1; i++) {
        var a = pts[i]; var b = pts[i+1];
        if (Physics.Raycast(a + Vector3.up*1.5f, Vector3.down, out var ha, 3f, ~0, QueryTriggerInteraction.Ignore)) a.y = ha.point.y;
        if (Physics.Raycast(b + Vector3.up*1.5f, Vector3.down, out var hb, 3f, ~0, QueryTriggerInteraction.Ignore)) b.y = hb.point.y;
        var p1 = a + Vector3.up*(R+0.21f); var p2 = a + Vector3.up*(H-R); var d = b - a; d.y = 0; float L = d.magnitude;
        var hits = Physics.CapsuleCastAll(p1, p2, R*0.98f, d.normalized, L, ~0, QueryTriggerInteraction.Ignore).Where(h => !ign.Contains(h.collider) && h.distance > 0).OrderBy(h=>h.distance).ToArray();
        if (hits.Length > 0) { ok = false; linha += $" seg{i} BATE em {hits[0].collider.name} a {hits[0].distance:F2}/{L:F2} m;"; }
        else linha += $" seg{i} livre {L:F2} m;";
      }
      { var c = e.terreo.centro; var q1=c+Vector3.up*0.55f; var q2=c+Vector3.up*1.5f; var fd=Vector3.ProjectOnPlane(e.terreo.frente,Vector3.up).normalized;
          bool fundo = Physics.CapsuleCast(q1,q2,R*0.98f,-fd,out var hf,6f,~0,QueryTriggerInteraction.Ignore); linha += fundo? $" [controle: fundo da cabine bate em {hf.collider.name} a {hf.distance:F2}]" : " [controle: fundo NAO bate]"; linha += " ign=" + ign.Length; }
      sb.AppendLine((ok ? "OK " : "XX ") + linha);
    }
    return sb.ToString();
  }
}
