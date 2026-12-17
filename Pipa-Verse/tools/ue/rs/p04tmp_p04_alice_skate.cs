// 26/11/2026 (P04 SOLA DO APOIO): onde está o posto de um empinador e onde está o skate do jogador pousado. "Empinador_Alice" = nome do objeto do
// empinador (ex.: Empinador_Alice). Só lê: posição do empinador, posição e caixa do skate (Skate_do_jogador ou Skate_BMX_Azul_inicio),
// distância no plano e quantos postos o jogo deslocou por objeto pousado (Missao.PostosDeslocados, se existir).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Globalization;
public static class Script { const string ARG = "Empinador_Alice";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var ci = CultureInfo.InvariantCulture; var e = GameObject.Find(ARG); if (e == null) return "não achei " + ARG;
    string s = string.Format(ci, "{0} em ({1:F2}, {2:F2}, {3:F2})", ARG, e.transform.position.x, e.transform.position.y, e.transform.position.z);
    foreach (var nome in new[] { "Skate_do_jogador", "Skate_BMX_Azul_inicio" }) {
      var k = GameObject.Find(nome); if (k == null) { s += " | " + nome + ": não existe"; continue; }
      var cols = k.GetComponentsInChildren<Collider>(); var b = cols.Length > 0 ? cols[0].bounds : new Bounds(k.transform.position, Vector3.zero); foreach (var c in cols) b.Encapsulate(c.bounds);
      var d = e.transform.position - b.center; d.y = 0f;
      s += string.Format(ci, " | {0} em ({1:F2}, {2:F2}, {3:F2}), caixa {4:F2}×{5:F2}×{6:F2} m (topo y {7:F3}), {8} colisores, distância no plano {9:F2} m", nome, b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z, b.max.y, cols.Length, d.magnitude);
    }
    var tm = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.Demo.Missao") ?? a.GetType("PipaVerse.Missao")).FirstOrDefault(t => t != null);
    var f = tm != null ? tm.GetField("PostosDeslocados", BindingFlags.Public | BindingFlags.Static) : null;
    s += " | postos deslocados: " + (f != null ? f.GetValue(null).ToString() : "sem a chave (jogo antigo)");
    return s;
  }
}
