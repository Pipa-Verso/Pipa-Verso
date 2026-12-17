// 04/12/2026: só lê. Filhos do Hall_Exposicao e da Oficina_Quintal_G125 (pipas/rabiolas).
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var nome in new[] { "Hall_Exposicao", "Oficina_Quintal_G125", "Hall_da_Fama" }) {
      var ts = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name == nome && t.gameObject.scene.IsValid()).ToArray();
      foreach (var raiz in ts) {
        sb.Append($"== {nome} ativo={raiz.gameObject.activeInHierarchy} filhos={raiz.childCount} pos={raiz.position}\n");
        var cont = new Dictionary<string,int>();
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
          var mf = r.GetComponent<MeshFilter>();
          string k = System.Text.RegularExpressions.Regex.Replace(r.name, "[0-9]+", "#") + " mesh=" + (mf && mf.sharedMesh ? System.Text.RegularExpressions.Regex.Replace(mf.sharedMesh.name, "[0-9]+", "#") : "-") + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "-") + " on=" + (r.enabled && r.gameObject.activeInHierarchy);
          cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1;
        }
        foreach (var kv in cont.OrderBy(k => k.Key)) sb.Append($"  {kv.Value}x {kv.Key}\n");
      }
    }
    return sb.ToString();
  }
}
