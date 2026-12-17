using UnityEngine; using UnityEditor; using System.Linq;
// 29/10 T31: os 45 prédios "Reais" saíram todos com o mesmo tom (o glTF guardou o tom quase branco). Dá a CADA prédio o seu tom de
// fachada brasileira (15 famílias × 3 claridades = 45 tons diferentes) no material de reboco comprimido (Reboco_*_compr). Cópia antes em
// tools/agentes_21-10/APROVACAO_29-10/T31_predios_feios/antes/reais_mats. Não mexe em cena nem textura.
public static class Script {
  static readonly Color[] P = {
    new Color(0.95f,0.90f,0.76f), new Color(0.95f,0.95f,0.92f), new Color(0.97f,0.84f,0.47f), new Color(0.93f,0.67f,0.56f), new Color(0.70f,0.82f,0.68f),
    new Color(0.74f,0.75f,0.76f), new Color(0.64f,0.77f,0.89f), new Color(0.82f,0.52f,0.38f), new Color(0.88f,0.66f,0.66f), new Color(0.87f,0.79f,0.65f),
    new Color(0.98f,0.92f,0.62f), new Color(0.60f,0.70f,0.60f), new Color(0.85f,0.85f,0.80f), new Color(0.78f,0.66f,0.80f), new Color(0.96f,0.78f,0.62f) };
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var raiz = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/Reais/Comprimido";
    var pastas = AssetDatabase.GetSubFolders(raiz).OrderBy(s => s).ToArray(); int n = 0; var sb = new System.Text.StringBuilder();
    for (int i = 0; i < pastas.Length; i++) {
      var c = P[i % P.Length]; float k = new[] { 1f, 0.93f, 1.04f }[(i / P.Length) % 3]; c = new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1);
      foreach (var g in AssetDatabase.FindAssets("Reboco_ t:Material", new[] { pastas[i] })) {
        var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (!m || !m.HasProperty("baseColorFactor")) continue;
        m.SetColor("baseColorFactor", c); EditorUtility.SetDirty(m); n++; sb.Append(System.IO.Path.GetFileName(pastas[i]) + "=" + ColorUtility.ToHtmlStringRGB(c) + " "); }
    }
    AssetDatabase.SaveAssets(); return $"materiais {n}: " + sb;
  }
}
