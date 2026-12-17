// 18/10/2026: a versão de longe da mansão usa os materiais da de perto por referência; o material do gramado mudou de nome
// (Material.006 -> Grama_mansao_real) no reimport. Religa o gramado do "Longe" ao material novo e salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) return "em Play - nada feito";
    var t = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Praca").Cast<Transform>().First(x => x.name.Contains("Casa2"));
    var longe = t.Find("Longe");
    var grama = t.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.IsChildOf(longe)).SelectMany(r => r.sharedMaterials).First(m => m && m.name == "Grama_mansao_real");
    string s = ""; int nulos = 0;
    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) {
      var ms = r.sharedMaterials; bool mudou = false;
      for (int k = 0; k < ms.Length; k++) {
        if (!ms[k]) nulos++;
        if (r.transform.IsChildOf(longe) && r.name.EndsWith("Material.006") && (!ms[k] || ms[k] != grama)) { s += r.name + " antes=" + (ms[k] ? ms[k].name : "nulo") + "; "; ms[k] = grama; mudou = true; }
      }
      if (mudou) { r.sharedMaterials = ms; EditorUtility.SetDirty(r); }
    }
    var cena = t.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    return s + " | slots nulos antes=" + nulos + " | cena " + cena.name + " salva=" + ok;
  }
}
