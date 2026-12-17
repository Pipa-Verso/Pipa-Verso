using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { var s = "";
  NavMesh.SamplePosition(new Vector3(-24, 6, -24), out var o, 3, NavMesh.AllAreas);
  var path = new NavMeshPath();
  for (int z = -12; z <= 16; z += 4) { s += $"\nz{z}: ";
    for (int x = -56; x <= -6; x += 5) {
      // procura o chão mais baixo (rua/viela) nessa coluna: amostra de baixo para cima
      string cel = " .  ";
      for (float y = 16; y >= -2; y -= 1) {
        if (NavMesh.SamplePosition(new Vector3(x, y, z), out var h, 0.9f, NavMesh.AllAreas) && Mathf.Abs(h.position.x - x) < 1.3f && Mathf.Abs(h.position.z - z) < 1.3f) {
          NavMesh.CalculatePath(o.position, h.position, NavMesh.AllAreas, path);
          if (path.status == NavMeshPathStatus.PathComplete) { cel = $"{h.position.y,4:F1}"; break; } } }
      s += cel + " "; } }
  return "colunas x=-56..-6 passo 5 (y do caminho alcançável; x = ilha sem caminho; . = nada)" + s.Replace("\"", "'"); } }
