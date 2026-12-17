using UnityEngine; using System.Linq; using System.Reflection; using System.Text; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
  var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; var sb = new StringBuilder();
  foreach (Component e in av.Raiz.GetComponentsInChildren(tipo, true)) {
    sb.Append($"[{e.name}] ");
    foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e)) { var pt = p.GetType();
      var c = p as Component; var tr = c != null ? c.transform : null;
      var cur = (Vector3)pt.GetField("CurrentPosition", F).GetValue(p); var home = (Vector3)pt.GetField("ModelSpaceHomePosition", F).GetValue(p);
      var hr = (Quaternion)pt.GetField("LocalHomeRotation", F).GetValue(p);
      sb.Append($"{(tr ? tr.name : "?")} d{(cur - home).magnitude * 100:F1}cm ang{(tr ? Quaternion.Angle(tr.localRotation, hr) : -1):F0} pa{pt.GetField("PositionAnchor", F).GetValue(p)} ra{pt.GetField("RotationAnchor", F).GetValue(p)}; "); }
    sb.Append(" links: "); foreach (var l in (IList)tipo.GetField("Links", F).GetValue(e)) sb.Append(string.Join("/", l.GetType().GetFields(F).Select(f => f.Name + "=" + (f.GetValue(l) is Component cc ? cc.name : f.GetValue(l)))) + " ; ");
    sb.Append(" || "); }
  return sb.ToString().Replace("\"", "'"); } }
