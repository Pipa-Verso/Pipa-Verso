// T15: o que ocupa a borda da Rua_Alta_Norte no vão x -119..-111 (leitura)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  for (float x = -119.5f; x <= -111f; x += 0.5f) {
    // borda: do norte (calçada 12.43) pro sul, onde o chão cai
    float zb = 0; for (float z = 362f; z >= 352f; z -= 0.05f) { var hs = Physics.RaycastAll(new Vector3(x, 20, z), Vector3.down, 30).Where(h => h.collider.name.Contains("Calcada") || h.collider.name.Contains("Asfalto") || h.collider.name.StartsWith("Patamar")).OrderBy(h => h.distance).ToArray();
      if (hs.Length == 0 || hs[0].point.y < 11.5f) { zb = z + 0.05f; break; } }
    var ols = Physics.OverlapBox(new Vector3(x, 12.43f + 0.65f, zb - 0.25f), new Vector3(0.25f, 0.6f, 0.3f)).Where(c => !c.name.Contains("Calcada") && !c.name.Contains("Asfalto") && !c.name.StartsWith("Patamar")).Select(c => c.name + "/" + (c.transform.parent ? c.transform.parent.name : "")).Distinct();
    sb.Append($"x {x}: borda z {zb:F2} ocupado: {string.Join(", ", ols)}\n"); }
  return sb.ToString(); } }
