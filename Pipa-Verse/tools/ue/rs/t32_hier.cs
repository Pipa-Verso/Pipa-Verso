using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  AssetDatabase.Refresh(); var sb = new StringBuilder();
  foreach (var p in new[] { "Assets/PipaVerse/Temp_T32cmp/velho_085.fbx", "Assets/PipaVerse/Temp_T32cmp/novo_085.fbx" }) {
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); sb.Append(p.Substring(p.LastIndexOf('/') + 1) + ": ");
    var mi = (ModelImporter)AssetImporter.GetAtPath(p); sb.Append($"escala arquivo {mi.fileScale} useFileScale {mi.useFileScale} globalScale {mi.globalScale} | ");
    void D(Transform t, int d) { if (d > 3) return; sb.Append(new string('.', d) + $"{t.name} lp={t.localPosition:F3} lr={t.localEulerAngles:F0} ls={t.localScale:F3}; "); foreach (Transform c in t) D(c, d + 1); }
    D(go.transform, 0); sb.Append(" || ");
  }
  return sb.ToString();
} }
