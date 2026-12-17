using UnityEngine; using System.Collections; using System.Linq; using System.Text;
// Em Play (12/10): o que segura o jogador na porta da T3 — degrau, vidro ou outro colisor.
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = j.GetComponent<CharacterController>();
    var el = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).First(e => e.torre == "T3");
    var d = el.terreo.chamar - el.entrada; d.y = 0; d.Normalize();
    var sb = new StringBuilder();
    sb.AppendLine($"CharacterController: altura {cc.height:F2} raio {cc.radius:F2} stepOffset {cc.stepOffset:F2} slope {cc.slopeLimit:F0} centro {cc.center}");
    sb.AppendLine($"entrada {el.entrada}, jogador {j.Posicao}, avanço {Vector3.Dot(j.Posicao - el.entrada, d):F2}");
    for (float h = 0.02f; h < 1.9f; h += 0.1f) {
        var o = new Vector3(j.Posicao.x, j.Posicao.y + h, j.Posicao.z) - d * 0.2f;
        if (Physics.Raycast(o, d, out var hit, 2.5f, ~0, QueryTriggerInteraction.Ignore)) sb.AppendLine($"  h {h:F2}: {hit.collider.name} ({hit.collider.GetType().Name}, camada {LayerMask.LayerToName(hit.collider.gameObject.layer)}) a {hit.distance - 0.2f:F2} m, normal {hit.normal}");
        else sb.AppendLine($"  h {h:F2}: livre");
    }
    foreach (var p in new[] { -0.5f, 0f, 0.5f, 1f, 2f }) {
        var q = el.entrada + d * p + Vector3.up * 2f;
        sb.AppendLine($"  chão a {p:F1} m da porta: " + (Physics.Raycast(q, Vector3.down, out var h2, 4f, ~0, QueryTriggerInteraction.Ignore) ? $"{h2.collider.name} y {h2.point.y:F2}" : "nada"));
    }
    sb.AppendLine("vidros: " + string.Join(", ", el.vidro.Select(v => $"{v.folha.name} giro {Quaternion.Angle(v.rot0, v.folha.rotation):F0}°")));
    return sb.ToString();
} }
