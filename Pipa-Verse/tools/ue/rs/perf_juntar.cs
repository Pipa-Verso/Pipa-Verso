// 04/11/2026: quanto cairia o número de objetos juntando malhas paradas por célula × material (estimativa, nada muda)
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (float cel in new[]{32f,64f,128f}) {
    var grupos = new Dictionary<string,int>(); int n = 0, comCol = 0, comLod = 0, mov = 0;
    foreach (var raizNome in new[]{"ReeloCityBairros","ModelosCenario"}) {
      var raiz = GameObject.Find(raizNome); if (raiz == null) continue;
      foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(false)) {
        if (!r.enabled) continue; n++;
        if (r.GetComponent<Collider>() != null) comCol++;
        var lg = r.GetComponentInParent<LODGroup>(); int nivel = -1;
        if (lg != null) { comLod++; var lods = lg.GetLODs(); for (int i = 0; i < lods.Length; i++) if (lods[i].renderers.Contains(r)) { nivel = i; break; } }
        var c = r.bounds.center; string k = Mathf.FloorToInt(c.x/cel)+","+Mathf.FloorToInt(c.z/cel)+"|"+nivel+"|"+r.gameObject.layer+"|"+r.shadowCastingMode;
        foreach (var m in r.sharedMaterials) { var kk = k + "|" + (m != null ? m.GetInstanceID() : 0); grupos[kk] = grupos.TryGetValue(kk, out var x) ? x+1 : 1; }
      }
    }
    sb.AppendLine($"célula {cel} m: {n} renderers (com colisor no mesmo objeto {comCol}, em LODGroup {comLod}) -> {grupos.Count} grupos célula×LOD×material");
  }
  return sb.ToString();
} }
