// T17 (21/10/2026): só LEITURA — como são as malhas dos fios da rede elétrica (para a pipa desviar deles)
using System.Linq; using UnityEngine;
public static class Script {
  public static string Run() {
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); if (rede == null) return "sem RedeEletrica";
    string r = "filhos: " + string.Join(", ", Enumerable.Range(0, rede.transform.childCount).Select(i => rede.transform.GetChild(i).name + "(" + rede.transform.GetChild(i).GetComponentsInChildren<MeshFilter>(true).Length + ")")) + "\n";
    int n = 0;
    foreach (var mf in rede.GetComponentsInChildren<MeshFilter>(true)) {
      string cam = ""; for (var t = mf.transform; t != null && t != rede.transform; t = t.parent) cam = "/" + t.name + cam;
      var lc = cam.ToLowerInvariant(); if (!(lc.Contains("fiac") || lc.Contains("ramai") || lc.Contains("linha_trans"))) continue;
      if (n++ < 12) { var m = mf.sharedMesh; var b = mf.GetComponent<Renderer>()?.bounds;
        r += $"{cam} verts={m?.vertexCount} legivel={m?.isReadable} sub={m?.subMeshCount} bounds={b?.size} centro={b?.center} col={mf.GetComponent<Collider>() != null}\n"; }
    }
    return r + $"total fios={n}";
  }
}
