// o12f: abre (aditiva, só leitura) a cena Perto_4_5 e a Medio_2_2 e mede a caixa do 117_kelowna e das malhas dele; fecha sem gravar
using System.Linq; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play";
  var sb = new System.Text.StringBuilder();
  foreach (var nome in new[] { "Perto_4_5", "Medio_2_2" }) {
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/" + nome + ".unity", OpenSceneMode.Additive);
    foreach (var r in c.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains("117_kelowna") && x.parent != null && !x.parent.name.Contains("117_kelowna"))) {
      var rs = t.GetComponentsInChildren<MeshRenderer>(true); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
      var m = rs.Select(x => x.GetComponent<MeshFilter>()?.sharedMesh).Where(x => x != null).Select(x => AssetDatabase.GetAssetPath(x)).Distinct().Take(3);
      sb.Append($"{nome}/{t.name}: caixa {b.size.x:F1} × {b.size.y:F1} × {b.size.z:F1} m ({rs.Length} renderizadores; malhas {string.Join(", ", m.Select(System.IO.Path.GetFileName))}) || ");
    }
    EditorSceneManager.CloseScene(c, true);
  }
  return sb.ToString(); } }
