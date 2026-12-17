using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).First(x => x.Name == "DynamicsStructure");
  var f = t.GetField("DynamicsUpdateMethod"); var sb = new StringBuilder("modos: " + string.Join(",", System.Enum.GetNames(f.FieldType)) + " | ");
  var m = t.GetMethod("PerformPhysicsStep", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance); sb.Append("PerformPhysicsStep(" + string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)) + ") público=" + m.IsPublic + " | ");
  var u = t.GetMethod("UpdateUnityTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance); sb.Append("UpdateUnityTransforms(" + string.Join(",", u.GetParameters().Select(p => p.ParameterType.Name)) + ") | ");
  var up = t.GetMethod("UpdateParticlesFromTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance); sb.Append("UpdateParticlesFromTransforms(" + string.Join(",", up.GetParameters().Select(p => p.ParameterType.Name)) + ") | ");
  foreach (var d in Object.FindObjectsByType(t, FindObjectsSortMode.None).Take(6)) {
    var c = (Component)d; sb.Append($"[{c.transform.root.name}/{c.name}: modo {f.GetValue(d)} grav {t.GetField("Gravity").GetValue(d)} iter {t.GetField("Iterations").GetValue(d)} escala {c.transform.lossyScale.x:F2}] ");
  }
  return sb.ToString(); } }
