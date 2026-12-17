using UnityEditor;
// P07/P04_PELE_BRACO (25/11): reimporta os 2 clipes de empinar e a pose calculada de empinar depois do aplicar8b/8c (ou do --desfazer)
// e devolve o valor do músculo no 1º quadro.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não reimporto";
  var sb = new System.Text.StringBuilder();
  foreach (var n in new[] { "pipa_parado", "puxar_linha" }) {
    var p = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/" + n + ".anim";
    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    var c = AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>(p); float v = float.NaN;
    if (c != null) foreach (var b in AnimationUtility.GetCurveBindings(c)) if (b.propertyName == "Left Arm Down-Up") v = AnimationUtility.GetEditorCurve(c, b).Evaluate(0f);
    sb.Append($"{n}: Left Arm Down-Up(0)={v:F3}; ");
  }
  var pj = "Assets/PipaVerse/Resources/pose_empinar_lados.json"; AssetDatabase.ImportAsset(pj, ImportAssetOptions.ForceUpdate);
  var ta = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(pj); sb.Append($"pose_empinar_lados.json: {(ta != null ? ta.text.Length : -1)} caracteres");
  return sb.ToString();
} }
