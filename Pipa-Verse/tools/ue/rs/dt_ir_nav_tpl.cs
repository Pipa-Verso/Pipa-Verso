// Leva o jogador a DIST m do alvo pelo caminho a pé (NavMesh) desde a casa da Dona Cida (nunca para dentro de desnível).
using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var o = typeof(Jogo).GetField("ALVO", F)?.GetValue(j); Vector3 b;
  if (o is Component c && c) b = c.transform.position; else if (o is GameObject g && g) b = g.transform.position; else if (o is Vector3 v) b = v; else return "sem ALVO";
  var a = (Vector3)typeof(Jogo).GetField("casaCida", F).GetValue(j); var p = new NavMeshPath();
  NavMesh.SamplePosition(a, out var ha, 3f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas);
  NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p); if (p.corners.Length == 0) return $"sem caminho até {b:F1} ({p.status})";
  Vector3 pt = p.corners[0];
  for (int i = p.corners.Length - 1; i > 0; i--) { var c0 = p.corners[i - 1]; var c1 = p.corners[i]; if ((c0 - b).magnitude >= DIST) { var d = (c0 - c1).normalized; float falta = DIST - (c1 - b).magnitude; pt = c1 + d * Mathf.Max(0, falta); break; } }
  var jog = Object.FindFirstObjectByType<Jogador>(); jog.Teleportar(pt + Vector3.up * 0.05f); var olho = b - pt; olho.y = 0; if (olho.sqrMagnitude > 0.01f) jog.transform.rotation = Quaternion.LookRotation(olho);
  float L = 0; for (int i = 1; i < p.corners.Length; i++) L += (p.corners[i] - p.corners[i - 1]).magnitude;
  return $"alvo {b:F1}; caminho {p.status} {L:F0} m; jogador em {pt:F1}"; } }
