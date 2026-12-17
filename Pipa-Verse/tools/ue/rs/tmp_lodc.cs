using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var cam = Camera.main.transform.position; var sb = new System.Text.StringBuilder();
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).OrderBy(x => (x.transform.position - cam).sqrMagnitude).Take(40)) {
    var pes = p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>() ?? p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    var f = pes ? pes.GetType().GetField("quadroTravaC", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) : null;
    int q = f != null ? (int)f.GetValue(pes) : -1;
    sb.AppendLine($"{p.name.Substring(10)} {(p.transform.position - cam).magnitude:F0} m clipe={p.ClipeReal} pes={(pes ? pes.enabled + "/" + pes.isActiveAndEnabled : "-")} travaC há {Time.frameCount - q} quadros anim={(p.Animator ? p.Animator.cullingMode + "/" + p.Animator.enabled : "-")}");
  }
  return sb.ToString(); } }
