// Leva o jogador para perto de um alvo do teste (gatoCida), vira para ele e mede o chão embaixo do alvo.
using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = (Component)typeof(Jogo).GetField("gatoCida", F).GetValue(j); if (!c) return "sem gatoCida";
  var jog = Object.FindFirstObjectByType<Jogador>(); var a = c.transform.position;
  var d = c.transform.forward; d.y = 0; d = d.sqrMagnitude < 0.01f ? Vector3.forward : d.normalized;
  var pe = a + d * 6f; jog.Teleportar(pe); jog.transform.rotation = Quaternion.LookRotation(-d);
  string chao = Physics.Raycast(a + Vector3.up * 1.0f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) ? $"{h.point.y:F2} ({h.collider.name})" : "nada";
  string chao2 = Physics.Raycast(a + Vector3.up * 0.3f, Vector3.down, out var h2, 6f, ~0, QueryTriggerInteraction.Ignore) ? $"{h2.point.y:F2} ({h2.collider.name})" : "nada";
  return $"gatoCida em {a:F2}; chão sob ele (de 1 m) {chao}; (de 0,3 m) {chao2}; jogador em {pe:F1}"; } }
