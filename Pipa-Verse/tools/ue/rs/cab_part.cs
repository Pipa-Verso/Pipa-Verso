using UnityEngine; using System.Linq; using System.Reflection; using System.Text; using System.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
  var sb = new StringBuilder(); var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  var e0 = av.Raiz.GetComponentsInChildren(tipo, true)[0];
  sb.Append("CAMPOS estrutura: " + string.Join(",", tipo.GetFields(F).Select(f => f.Name + ":" + f.FieldType.Name + "=" + Fmt(f.GetValue(e0)))) + " || ");
  var parts = (IList)tipo.GetField("Particles", F).GetValue(e0); var p0 = parts[0]; var pt = p0.GetType();
  sb.Append("CAMPOS partícula: " + string.Join(",", pt.GetFields(F).Select(f => f.Name + ":" + f.FieldType.Name + "=" + Fmt(f.GetValue(p0)))) + " || ");
  sb.Append("escala raiz " + av.Raiz.lossyScale.ToString("F3") + " jogador " + av.Raiz.root.lossyScale.ToString("F3"));
  return sb.ToString().Replace("\"", "'"); }
  static string Fmt(object o) { if (o == null) return "null"; if (o is IList l) return "[" + l.Count + "]"; var s = o.ToString(); return s.Length > 40 ? s.Substring(0, 40) : s; } }
