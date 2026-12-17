// T19 (21/10/2026) só leitura: malhas dos objetos segurados na loja de pipas e da pipa realista.
using UnityEngine; using System.Text;
public static class Script {
  static string C(Transform t, Transform r) { string s = t.name; while (t.parent != null && t != r && t.parent != r) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void L(StringBuilder sb, string tit, GameObject g) {
    sb.AppendLine("== " + tit + (g == null ? " (nulo)" : ""));
    if (g == null) return;
    g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.transform.localScale = Vector3.one;
    foreach (var t in g.GetComponentsInChildren<Transform>(true)) sb.AppendLine($"  T {C(t, g.transform)} lp={t.localPosition:F4} lr={t.localEulerAngles:F1} ls={t.localScale:F4}");
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
      var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
      string mats = ""; foreach (var mm in r.sharedMaterials) mats += (mm ? mm.name + "(" + (mm.HasProperty("_BaseColor") ? mm.GetColor("_BaseColor").ToString("F2") : "-") + ")" : "-") + ",";
      sb.AppendLine($"  R {C(r.transform, g.transform)} ativo={r.gameObject.activeInHierarchy} mundo min={r.bounds.min:F4} max={r.bounds.max:F4} malha={(m ? m.name + " v=" + m.vertexCount + " sub=" + m.subMeshCount + " legivel=" + m.isReadable + " lb=" + m.bounds.size.ToString("F4") : "-")} mats={mats}");
    }
  }
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var n in new[] { "Lojas/segurar_carretel_na_mao", "Lojas/Carretel_Vazio", "Lojas/segurar_rabiola_na_mao", "Lojas/segurar_amarracao_na_mao" }) {
      var p = Resources.Load<GameObject>(n); var g = p ? Object.Instantiate(p) : null; L(sb, n, g); if (g) Object.DestroyImmediate(g);
    }
    var jogo = Object.FindAnyObjectByType<PipaVerse.Jogo>();
    var pc = jogo ? jogo.prefabCarretel : null; sb.AppendLine("prefabCarretel = " + (pc ? pc.name + " " + UnityEditor.AssetDatabase.GetAssetPath(pc) : "nulo"));
    if (pc) { var g = Object.Instantiate(pc); L(sb, "prefabCarretel", g); Object.DestroyImmediate(g); }
    var k = PipaVerse.Pipa.ConstruirMalha(Color.white, vitrine: true); L(sb, "PipaRealista escala 1", k); Object.DestroyImmediate(k);
    foreach (var j in new[] { "segurar_carretel_na_mao", "segurar_rabiola_na_mao", "pipa_na_mao" }) { var ta = Resources.Load<TextAsset>(j); sb.AppendLine(j + ": " + (ta ? ta.text.Substring(0, 160) : "nulo")); }
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T19_inventario_pipa/diag.txt";
    System.IO.File.WriteAllText(f, sb.ToString()); return "ok " + f;
  }
}
