// O12L (16/11): no Play — portas da Vila 0039/0040/0143/0158: posição, chegada, NavMesh perto da chegada e distância.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var lc = PipaVerse.LugaresCidade.Instancia; var sb = new StringBuilder();
    foreach (var l in lc.lugares.Where(l => l.nome.Contains("_0039_") || l.nome.Contains("_0040_") || l.nome.Contains("_0143_") || l.nome.Contains("_0158_"))) {
      bool ok = NavMesh.SamplePosition(l.chegada, out var h, 2f, NavMesh.AllAreas);
      sb.Append($"{l.nome}: porta {l.pos:F2} chegada {l.chegada:F2} -> NavMesh {(ok ? h.position.ToString("F2") + " a " + (h.position - l.chegada).magnitude.ToString("F2") + " m" : "NENHUM a 2 m")}\n");
    }
    var t = typeof(PipaVerse.AgendaNpc); var f = t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Where(x => x.FieldType == typeof(float) && x.IsLiteral == false).Select(x => x.Name);
    sb.Append("campos float da agenda: " + string.Join(",", f));
    return sb.ToString();
  }
}
