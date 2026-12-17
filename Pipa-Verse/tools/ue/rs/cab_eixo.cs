using UnityEngine; using System.Linq; using System.Reflection; using System.Text; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
  var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; var sb = new StringBuilder(); int tot = 0, vir = 0, n = 0;
  foreach (Behaviour e in Object.FindObjectsByType(tipo, FindObjectsSortMode.None)) {
    foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e)) { var tr = ((Component)p).transform; var hr = (Quaternion)p.GetType().GetField("LocalHomeRotation", F).GetValue(p);
      var d = Quaternion.Inverse(hr) * tr.localRotation; d.ToAngleAxis(out float a, out Vector3 ax); tot++; if (a > 90) vir++;
      if (n < 6 && a > 90) { n++; sb.Append($"{tr.name}: {a:F0}° eixo {ax.ToString("F2")}; "); } } }
  return $"partículas {tot}, viradas >90°: {vir}. " + sb; } }
