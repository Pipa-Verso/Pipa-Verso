// 19/11/2026 (T21): lista moradores (apelido, nome do objeto, posição, chão sob eles × raiz) perto do jogador. Só lê.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position;
  var sb = new System.Text.StringBuilder(); sb.Append($"jog {p:F1} | ");
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).OrderBy(m => (m.transform.position - p).sqrMagnitude).Take(40)) {
    var v = m.GetComponent<PipaVerse.VidaNpc>(); string ap = v != null && v.ficha != null ? v.ficha.apelido + "/" + v.ficha.apanhar : "-";
    string ch = "-"; float cy = float.NaN;
    foreach (var h in Physics.RaycastAll(m.transform.position + Vector3.up * 1.5f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
      if (h.collider.GetComponentInParent<PipaVerse.Morador>() != null || h.collider.gameObject.layer == 13 || h.collider.GetComponentInParent<PipaVerse.Jogador>() != null) continue;
      ch = h.collider.name + "@L" + h.collider.gameObject.layer; cy = h.point.y; break; }
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    sb.Append($"{ap} [{m.name}] d{(m.transform.position - p).magnitude:0} p{m.transform.position:F1} y{m.transform.position.y:0.00} chao{cy:0.00} {ch} alt{(av != null ? av.alturaAlvo : 0):0.00} pronto{(av != null && av.Pronto)} || ");
  }
  return sb.ToString();
} }
