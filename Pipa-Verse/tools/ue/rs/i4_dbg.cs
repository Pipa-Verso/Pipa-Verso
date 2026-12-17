using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var c = m.props.FirstOrDefault(p => p != null && p.prop == "banquinho"); if (c == null || c.raizVisual == null) continue;
    var smrs = c.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>(); var an = c.raizVisual.GetComponentInChildren<Animator>();
    sb.AppendLine($"{m.name}: smr {smrs.Length} visiveis {smrs.Count(s => s.isVisible)} enabled {smrs.Count(s => s.enabled)} | anim {(an != null ? an.name + " human " + an.isHuman : "null")} | cam {Camera.main.transform.position:F1} dist {Vector3.Distance(Camera.main.transform.position, m.transform.position):F1} amostra {(c.amostra != null ? c.amostra.feitas.ToString() : "null")}");
  } return sb.ToString(); } }
