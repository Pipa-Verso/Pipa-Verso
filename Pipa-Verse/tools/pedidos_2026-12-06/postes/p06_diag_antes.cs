// diagnóstico (só leitura) na CÓPIA da cena de antes: copia p/ _tmp, abre, roda o diag, reabre a ReeloCity e apaga a cópia
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Text; using System.Globalization; using System.IO; using System.Linq;
public static class Script { public static string Run() {
  for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena suja";
  var copia = Directory.GetFiles("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/antes", "ReeloCity_antes_p06_*.unity").First();
  const string TMP = "Assets/PipaVerse/Cenas/_tmp_p06_antes.unity";
  File.Copy(copia, Path.GetFullPath(TMP), true); AssetDatabase.ImportAsset(TMP);
  try { EditorSceneManager.OpenScene(TMP, OpenSceneMode.Single); return Diag(); }
  finally { EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single); AssetDatabase.DeleteAsset(TMP); }
}
static string Diag() {
  var sb = new StringBuilder();
  for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); sb.Append("cena " + s.path + " suja=" + s.isDirty + "\n"); }
  var p = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/diag_xz.txt").Trim().Split(' ');
  var alvo = new Vector3(float.Parse(p[0], CultureInfo.InvariantCulture), 0, float.Parse(p[1], CultureInfo.InvariantCulture));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var b = r.bounds; var c = b.center;
    var q = new Vector3(alvo.x, b.center.y, alvo.z); if (!b.Contains(q) || !r.gameObject.activeInHierarchy || !r.enabled) continue; var mf0 = r.GetComponent<MeshFilter>(); if (b.size.y > 40) continue;
    var t = r.transform; var nome = t.name; while (t.parent != null) { t = t.parent; nome = t.name + "/" + nome; }
    sb.Append("  " + nome + " en=" + r.enabled + " ativo=" + r.gameObject.activeInHierarchy + " c=" + c + " tam=" + b.size + "\n");
  }
  var olho = new Vector3(alvo.x - 12, 45, alvo.z - 12);
  foreach (var h in Physics.RaycastAll(new Ray(olho, (alvo - olho).normalized), 200)) sb.Append(" raio: " + h.collider.name + " " + h.point + "\n");
  var raiz = GameObject.Find("ReeloCityBairros"); if (raiz) sb.Append("raiz pos " + raiz.transform.position + " rot " + raiz.transform.eulerAngles + " esc " + raiz.transform.lossyScale + "\n");
  return sb.ToString();
} }
