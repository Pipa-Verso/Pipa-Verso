// T22: lista malhas BUILT-IN do Unity (Cube/Sphere/Cylinder/Capsule/Quad/Plane) usadas na cena ReeloCity e nos prefabs de Assets. SÓ LEITURA.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text;
public static class Script {
  static string Caminho(Transform t) { var s = new List<string>(); while (t != null) { s.Add(t.name); t = t.parent; } s.Reverse(); return string.Join("/", s); }
  static void Ver(GameObject raiz, string onde, StringBuilder sb, ref int n) {
    foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (m == null) continue; var p = AssetDatabase.GetAssetPath(m);
      if (p.StartsWith("Library/") || p == "Resources/unity_builtin_extra") {
        var r = mf.GetComponent<Renderer>();
        sb.Append($"{onde}\t{Caminho(mf.transform)}\t{m.name}\t{p}\tativo={mf.gameObject.activeInHierarchy}\trender={(r ? r.enabled.ToString() : "sem")}\tpos={mf.transform.position}\tesc={mf.transform.lossyScale}\n"); n++; }
    }
  }
  public static string Run() {
    var sb = new StringBuilder(); int n = 0; var t0 = System.DateTime.Now; int ini = int.Parse("@ARG@");
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/mapa_builtin.tsv";
    if (ini == 0) { System.IO.File.WriteAllText(arq, ""); foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) Ver(r, "cena", sb, ref n); }
    var gs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }); int i = ini;
    for (; i < gs.Length && (System.DateTime.Now - t0).TotalSeconds < 30; i++) { var p = AssetDatabase.GUIDToAssetPath(gs[i]); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (go) Ver(go, p, sb, ref n); }
    System.IO.File.AppendAllText(arq, sb.ToString());
    return $"builtin={n} proximo={i} de {gs.Length} tempo={(System.DateTime.Now - t0).TotalSeconds:F1}s";
  }
}
