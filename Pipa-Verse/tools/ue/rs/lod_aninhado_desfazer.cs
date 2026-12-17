// 20/10/2026: o otimiza_lod_predios.cs pôs LODGroup em instâncias de .glb que JÁ estavam dentro de um LODGroup (Praca_Casa1 tinha
// LOD0 = Praca_Casa1.glb e LOD1 = Praca_Casa1_LOD1.glb). Dois LODGroups mandando nas mesmas peças = desenho dobrado/piscando.
// Desfaz o MEU LOD (filho "LOD1" com peças "_LOD1" + o LODGroup) onde houver outro LODGroup acima. ARG "contar" ou "desfazer".
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    int n = 0; var ex = new System.Collections.Generic.List<string>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var l1 = lg.transform.Find("LOD1"); if (l1 == null || l1.childCount == 0 || !l1.GetChild(0).name.EndsWith("_LOD1")) continue;   // não é meu
      var acima = lg.transform.parent != null ? lg.transform.parent.GetComponentInParent<LODGroup>(true) : null; if (acima == null) continue;
      n++; if (ex.Count < 8) ex.Add(lg.name + " ⊂ " + acima.name);
      if (ARG == "desfazer") { Object.DestroyImmediate(l1.gameObject); Object.DestroyImmediate(lg); } }
    if (ARG == "desfazer") { var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c); }
    return $"{ARG}: {n} LODs meus dentro de outro LOD | " + string.Join(", ", ex);
  } }
