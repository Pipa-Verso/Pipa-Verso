using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  AssetDatabase.Refresh(); var sb = new StringBuilder();
  foreach (var n in new[] { "085", "200" }) foreach (var p in new[] { "Assets/PipaVerse/Temp_T32cmp/velho_" + n + ".anim", "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/travessia_" + n + ".anim" }) {
    var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(p); sb.Append(n + (p.Contains("velho") ? " velho: " : " novo: "));
    foreach (var b in AnimationUtility.GetCurveBindings(c).Where(b => b.propertyName.StartsWith("RootT") || b.propertyName.StartsWith("MotionT"))) {
      var cv = AnimationUtility.GetEditorCurve(c, b); var vs = cv.keys.Select(k => k.value).ToArray();
      sb.Append($"{b.propertyName} {vs.Min():F2}..{vs.Max():F2} ");
    }
    sb.Append($"humanScale? len {c.length:F2} | ");
  }
  return sb.ToString();
} }
