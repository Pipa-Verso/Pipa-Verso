using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); sb.AppendLine("jogador " + j.transform.position);
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(x => x.name.Contains("piquenique"))) {
    var pes = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    var an = pes ? typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("anim", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pes) as Animator : null;
    var av = (Component)null;
    sb.AppendLine($"{m.name} | pos {m.transform.position} | dist {(m.transform.position - j.transform.position).magnitude:F0} | pes {(pes ? "sim" : "não")} anim {(an ? an.name : "-")} | comps {string.Join(",", m.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name))}");
  }
  return sb.ToString(); } }
