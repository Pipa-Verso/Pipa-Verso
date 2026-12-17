// T15: perfil de superfícies ao longo do eixo das escadas (leitura)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  void Perfil(string nome, float x, float z0, float z1, float y0) { sb.Append(nome + ":\n");
    for (float z = z0; z <= z1; z += 0.5f) { var hs = Physics.RaycastAll(new Vector3(x, y0 + 8, z), Vector3.down, 20).OrderBy(h => h.distance).Take(3);
      sb.Append($"  z {z:F1}: " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2"))) + "\n"); } }
  Perfil("Escada_Laje x-55.3", -55.3f, 360f, 374f, 12f); Perfil("Escada_Laje borda x-57.4", -57.4f, 362f, 372f, 12f);
  Perfil("Escadaria_Leste x35", 35f, 292f, 312f, 0f); Perfil("Escadaria_Leste x32", 32f, 292f, 312f, 0f); Perfil("Escadaria_Leste x38.5", 38.5f, 292f, 312f, 0f);
  return sb.ToString(); } }
