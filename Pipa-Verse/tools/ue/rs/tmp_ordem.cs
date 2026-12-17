using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Empinador_Caio"); if (!p) return "sem Caio";
  var cs = p.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c && c.enabled).Select(c => { var t = c.GetType(); var a = (DefaultExecutionOrder)System.Attribute.GetCustomAttribute(t, typeof(DefaultExecutionOrder)); int o = a != null ? a.order : 0;
    bool late = t.GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) != null;
    bool ani = t.GetMethod("OnAnimatorIK", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) != null;
    return (o, s: $"{o} {t.Name}{(late ? " Late" : "")}{(ani ? " IK" : "")}"); }).OrderBy(x => x.o).Select(x => x.s);
  return string.Join(" | ", cs);
} }
