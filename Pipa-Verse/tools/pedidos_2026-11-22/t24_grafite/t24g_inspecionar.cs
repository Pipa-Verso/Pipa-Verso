// t24g (22/11/2026): só LÊ. Lista, na cena aberta (todas as cenas carregadas), os renderers das pistas de skate e qualquer renderer
// com material/malha de grafite/pixação (Pix, graf, tag), com caminho, posição, bounds, submalhas e materiais/texturas.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  sb.AppendLine("play=" + EditorApplication.isPlaying);
  for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); sb.AppendLine("cena " + s.path + " loaded=" + s.isLoaded + " dirty=" + s.isDirty); }
  foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) {
    if (EditorUtility.IsPersistent(r) || !r.gameObject.scene.IsValid()) continue;
    string caminho = r.name; var t = r.transform.parent; while (t != null) { caminho = t.name + "/" + caminho; t = t.parent; }
    var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
    string mats = string.Join(",", r.sharedMaterials.Select(x => x == null ? "null" : x.name + "[" + (x.mainTexture ? x.mainTexture.name : "-") + "]"));
    string low = (caminho + " " + mats + " " + (m ? m.name : "")).ToLower();
    if (!(low.Contains("pix") || low.Contains("graf") || low.Contains("tag_") || low.Contains("pista_skate") || low.Contains("skatereelo"))) continue;
    sb.AppendLine($"{r.gameObject.scene.name} | {caminho} | ativo={r.gameObject.activeInHierarchy} | malha={(m ? m.name + " sub=" + m.subMeshCount + " v=" + m.vertexCount : "-")} | mats={mats} | centro={r.bounds.center} tam={r.bounds.size}");
  }
  return sb.ToString();
} }
