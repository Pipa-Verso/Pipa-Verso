// Pedido 11/12 item 9 (investigação): em cada ponta das paredes novas da guia (início/fim dos vãos preenchidos), distância até a parede vizinha (velha ou
// da quadra) mais próxima no topo e no pé, e se a ponta toca alguma aresta (furo de emenda).
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { static readonly Vector2[] P = { new Vector2(277.51f, 471.36f), new Vector2(278.30f, 471.38f), new Vector2(280.87f, 472.03f), new Vector2(281.31f, 472.26f), new Vector2(274.00f, 471.80f), new Vector2(273.34f, 471.78f), new Vector2(275.61f, 471.63f), new Vector2(275.94f, 471.54f), new Vector2(278.30f, 487.42f), new Vector2(277.51f, 487.44f) };
  public static string Run() { var vs = new List<(Vector3 p, string q)>();
    foreach (var mr in new[]{ GameObject.Find("MalhaViaria/Calcadas").GetComponent<MeshRenderer>() }.Concat(GameObject.Find("ReeloCityBairros/Bairro_Centro").GetComponentsInChildren<MeshRenderer>().Where(x => x.name.StartsWith("Calcada_quadra_")))) {
      var m = mr.GetComponent<MeshFilter>().sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices; for (int s = 0; s < m.subMeshCount; s++) { if (!mr.sharedMaterials[s].name.StartsWith("Meio_fio")) continue; foreach (var j in m.GetTriangles(s).Distinct()) { var p = W.MultiplyPoint3x4(v[j]); if (P.Any(z => (new Vector2(p.x, p.z) - z).magnitude < 0.06f)) vs.Add((p, mr.name)); } } }
    string r = ""; foreach (var z in P) { var perto = vs.Where(x => (new Vector2(x.p.x, x.p.z) - z).magnitude < 0.06f).ToList(); var dist = perto.Select(x => (new Vector2(x.p.x, x.p.z) - z).magnitude).ToList();
      r += $"({z.x:F2};{z.y:F2}): {perto.Count} vértices de guia a < 6 cm, distâncias {string.Join("/", dist.Select(d => (d * 1000).ToString("F0")).Distinct().Take(6))} mm; "; }
    return r; } }
