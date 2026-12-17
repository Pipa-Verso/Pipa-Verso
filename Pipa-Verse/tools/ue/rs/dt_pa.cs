using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var o = typeof(Jogo).GetField("chaveCida", F)?.GetValue(j); Vector3 b;
  if (o is Component c && c) b = c.transform.position; else if (o is GameObject g && g) b = g.transform.position; else if (o is Vector3 v) b = v; else return "sem chaveCida";
  // ponto de NavMesh a ~3 m, ligado ao do alvo (caminho completo e curto) e no mesmo nível
  NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas); var p = new NavMeshPath();
  for (int k = 0; k < 16; k++) { var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; if (!NavMesh.SamplePosition(b + d * 3f, out var h, 1f, NavMesh.AllAreas)) continue;
    if (Mathf.Abs(h.position.y - hb.position.y) > 0.4f) continue;
    if (!NavMesh.CalculatePath(h.position, hb.position, NavMesh.AllAreas, p) || p.status != NavMeshPathStatus.PathComplete) continue;
    var jog = Object.FindFirstObjectByType<Jogador>(); jog.Teleportar(h.position + Vector3.up * 0.05f); var ol = b - h.position; ol.y = 0; jog.transform.rotation = Quaternion.LookRotation(ol);
    return $"alvo {b:F1}; jogador em {h.position:F1}"; }
  return $"sem ponto livre perto de {b:F1}"; } }
