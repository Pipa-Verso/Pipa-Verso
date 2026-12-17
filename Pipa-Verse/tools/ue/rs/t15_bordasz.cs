// T15: z exato onde muda a superfície (meio-fio e face da laje) nas linhas x da Escada_Laje; e frente da Escadaria_Leste (leitura)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  string Top(float x, float z, float y0) { var hs = Physics.RaycastAll(new Vector3(x, y0 + 8, z), Vector3.down, 20).Where(h => !h.collider.name.StartsWith("Escad")).OrderBy(h => h.distance).ToArray(); return hs.Length > 0 ? hs[0].collider.name : ""; }
  float Troca(float x, float z0, float z1, float y0, string alvo) { // primeiro z em [z0,z1] onde o topo passa a ser 'alvo'
    float a = z0, b = z1; for (int k = 0; k < 20; k++) { float m = (a + b) / 2; if (Top(x, m, y0).StartsWith(alvo)) b = m; else a = m; } return b; }
  foreach (var x in new[] { -56.8f, -55.3f, -53.8f }) sb.Append($"x {x}: meio-fio(Calcada) z {Troca(x, 366f, 368.5f, 12f, "Calcada"):F3}  laje z {Troca(x, 370f, 374f, 12f, "Laje_Principal"):F3}\n");
  foreach (var x in new[] { 32.0f, 32.5f, 35f, 37.5f, 38.0f, 38.5f, 39.5f }) { sb.Append($"x {x}: "); for (float z = 293f; z <= 306f; z += 1f) sb.Append($"{z}:{Top(x, z, 0f)} "); sb.Append("\n"); }
  return sb.ToString(); } }
