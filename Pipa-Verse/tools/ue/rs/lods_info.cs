using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var tipos = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } });
  var e = tipos.FirstOrDefault(t => t.Name == "AvatarLods" && t.IsEnum); if (e != null) sb.Append("AvatarLods: " + string.Join(",", System.Enum.GetNames(e).Zip(System.Enum.GetValues(e).Cast<object>(), (n, v) => n + "=" + System.Convert.ToInt32(v))) + " | ");
  foreach (var t in tipos.Where(t => t.FullName != null && t.FullName.Contains("LoadAvatarOptions"))) {
    object inst = null; try { inst = System.Activator.CreateInstance(t); } catch { }
    var p = t.GetProperty("TargetLods") ?? (MemberInfo)t.GetField("TargetLods") as MemberInfo;
    object v = inst == null ? null : (p is PropertyInfo pi ? pi.GetValue(inst) : p is FieldInfo fi ? fi.GetValue(inst) : null);
    sb.Append($"{t.Name}: TargetLods padrão = {(v is System.Array arr ? string.Join(",", arr.Cast<object>()) : v?.ToString() ?? "null")}; ");
  }
  return sb.ToString(); } }
