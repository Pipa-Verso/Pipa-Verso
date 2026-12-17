using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script { public static string Run() {
  var gato = GameObject.Find("Gato_DonaCida").transform; var a = new Vector3(-45.8f, 0.16f, 56f); var p = new NavMeshPath();
  NavMesh.SamplePosition(a, out var ha, 2f, NavMesh.AllAreas); NavMesh.CalculatePath(ha.position, gato.position, NavMesh.AllAreas, p);
  // ponto do caminho a 3 m do gato
  Vector3 pt = p.corners[0]; for (int i = p.corners.Length - 1; i > 0; i--) { var c0 = p.corners[i - 1]; var c1 = p.corners[i]; if ((c0 - gato.position).magnitude >= 3f) { var d = (c0 - c1).normalized; pt = c1 + d * Mathf.Max(0, 3f - (c1 - gato.position).magnitude); break; } }
  var jog = Object.FindFirstObjectByType<Jogador>(); jog.Teleportar(pt); var o = gato.position - pt; o.y = 0; jog.transform.rotation = Quaternion.LookRotation(o);
  return $"jogador em {pt:F1}, a {Vector3.Distance(pt, gato.position):F1} m do gato"; } }
