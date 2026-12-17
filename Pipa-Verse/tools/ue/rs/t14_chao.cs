// 18/11/2026 (T14): o que há embaixo do jogador na garagem da casa (raio para baixo, todas as camadas) e onde está o quadril
using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); Physics.queriesHitBackfaces = true;
  var j = PipaVerse.Jogador.Atual; var p = j.transform.position;
  foreach (var o in new[] { new Vector3(-796.3f, 301.5f, -740.5f), new Vector3(-801.6f, 301.5f, -742.3f) })
  { var hs = Physics.RaycastAll(o, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore); System.Array.Sort(hs, (a, b) => a.distance.CompareTo(b.distance));
    sb.Append($"de {o:F1}: "); for (int i = 0; i < Mathf.Min(4, hs.Length); i++) sb.Append($"{hs[i].collider.name}[{hs[i].collider.gameObject.scene.name},cam {hs[i].collider.gameObject.layer}] y={hs[i].point.y:F2}; "); sb.Append(" | "); }
  var corpo = j.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>(true);
  foreach (var rb in j.GetComponentsInChildren<Rigidbody>(true)) { sb.Append($"rb {rb.name} {rb.position:F2} v{rb.linearVelocity.y:F2} kin={rb.isKinematic}; "); break; }
  Physics.queriesHitBackfaces = false;
  var cols = Physics.OverlapBox(new Vector3(-799.5f, 301f, -741.8f), new Vector3(5f, 2.5f, 3f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
  sb.Append($" | {cols.Length} colisores na caixa da casa: "); for (int i = 0; i < Mathf.Min(25, cols.Length); i++) sb.Append($"{cols[i].name}({cols[i].GetType().Name},{cols[i].gameObject.scene.name},trig={cols[i].isTrigger},en={cols[i].enabled}); ");
  return sb.ToString(); } }
