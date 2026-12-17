// 24/11/2026 (P03): FORA do Play, com o núcleo gerado + Perto_13_1 abertos: quais renderizadores cruzam o volume dos bancos da pista
// (as ripas cruzadas aparecem até no editor, sem física). Lista nome, cena, caminho, malha, posição, giro e escala. Nada é gravado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (EditorApplication.isPlaying) return "em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta";
    var nuc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity", OpenSceneMode.Additive);
    var sb = new StringBuilder();
    var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var nome in new[] { "Banco_027", "Banco_passeio_012" }) {
      var b = c.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == nome);
      if (b == null) { sb.AppendLine(nome + ": não achado"); continue; }
      var mr = b.GetComponent<Renderer>(); var cx = mr.bounds; cx.Expand(-0.05f);
      sb.AppendLine($"== {nome} {mr.bounds.center} ±{mr.bounds.extents}");
      foreach (var r in rs) {
        if (r == mr || !r.enabled) continue;
        var s = r.bounds.size;
        if (!cx.Intersects(r.bounds)) continue;
        var mf = r.GetComponent<MeshFilter>();
        sb.AppendLine($"  {r.name} cena={r.gameObject.scene.name} caminho={Cam(r.transform)} malha={(mf && mf.sharedMesh ? mf.sharedMesh.name + "/" + mf.sharedMesh.vertexCount + "v " + AssetDatabase.GetAssetPath(mf.sharedMesh) : "-")} pos={r.transform.position} rot={r.transform.eulerAngles} esc={r.transform.lossyScale} limites={r.bounds.center}±{r.bounds.extents} forceOff={r.forceRenderingOff}");
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos/quem_cruza.txt", sb.ToString());
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
    return "ok";
  }
}
