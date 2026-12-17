// 04/12/2026 (laços → fitas): só lê. Lista objetos das cenas carregadas cujo nome/malha/material lembra laço/sacola/rabiola.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  public static string Run() {
    var re = new Regex("(la[cç]o|sacol|rabiola|Tira)", RegexOptions.IgnoreCase);
    var sb = new StringBuilder(); var cont = new Dictionary<string,int>();
    for (int si = 0; si < UnityEngine.SceneManagement.SceneManager.sceneCount; si++) {
      var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(si); sb.Append("cena " + sc.name + " carregada=" + sc.isLoaded + "\n");
      if (!sc.isLoaded) continue;
      foreach (var r in sc.GetRootGameObjects())
        foreach (var mr in r.GetComponentsInChildren<Renderer>(true)) {
          var mf = mr.GetComponent<MeshFilter>(); string mn = mf && mf.sharedMesh ? mf.sharedMesh.name : (mr is SkinnedMeshRenderer s && s.sharedMesh ? s.sharedMesh.name : "");
          string mat = mr.sharedMaterial ? mr.sharedMaterial.name : "";
          if (!re.IsMatch(mr.name) && !re.IsMatch(mn) && !re.IsMatch(mat)) continue;
          var t = mr.transform; string p = t.name; int d = 0; while (t.parent && d < 3) { t = t.parent; p = t.name + "/" + p; d++; }
          string chave = Regex.Replace(p, "[0-9]+", "#") + " | " + Regex.Replace(mat, "[0-9]+", "#") + " | ativo=" + mr.gameObject.activeInHierarchy + " ren=" + mr.enabled;
          cont[chave] = cont.TryGetValue(chave, out var c) ? c + 1 : 1;
        }
    }
    foreach (var kv in cont) sb.Append(kv.Value + "x " + kv.Key + "\n");
    return sb.ToString();
  }
}
