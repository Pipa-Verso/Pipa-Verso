// T04 v4: SÓ LEITURA — "nada entra em nada": para cada colisor das peças do T04 (Vila_Muros_T04), conta vértices de OUTRAS malhas
// visíveis que estão DENTRO da caixa (menos chão/terreno). Lista objeto, nº de vértices dentro e profundidade máxima.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); if (!raiz) return "sem Vila_Muros_T04";
    var caixas = raiz.GetComponentsInChildren<BoxCollider>().ToList();
    var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && !r.transform.IsChildOf(raiz.transform)).ToList();
    foreach (var bc in caixas) {
      var wb = bc.bounds; var achados = new List<string>();
      foreach (var r in rends) {
        if (!r.bounds.Intersects(wb)) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
        Vector3[] vs; try { vs = mf.sharedMesh.vertices; } catch { continue; }
        var M = r.transform.localToWorldMatrix; int n = 0; float prof = 0;
        foreach (var v in vs) { var w = M.MultiplyPoint3x4(v); var l = bc.transform.InverseTransformPoint(w) - bc.center; var h = bc.size * 0.5f;
          float dx = h.x - Mathf.Abs(l.x), dy = h.y - Mathf.Abs(l.y), dz = h.z - Mathf.Abs(l.z); if (dx > 0.005f && dy > 0.005f && dz > 0.005f) { n++; prof = Mathf.Max(prof, Mathf.Min(dx, Mathf.Min(dy, dz))); } }
        if (n > 0) achados.Add($"{P(r.transform).Replace("ReeloCityBairros/", "")} ({n} vért., {prof * 100:F1} cm)");
      }
      sb.AppendLine($"{bc.name}[{bc.center:F2}] {wb.min:F2}..{wb.max:F2}: {(achados.Count == 0 ? "nada dentro" : string.Join(" ; ", achados))}");
    }
    return sb.ToString();
  }
}
