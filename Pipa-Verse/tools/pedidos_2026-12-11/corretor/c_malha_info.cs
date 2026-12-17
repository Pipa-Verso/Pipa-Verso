// ARG = caminho: malha, vértices, submalhas, materiais, colisor e caminho do asset
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("@ARG@"); if (!g) return "sem"; var mf = g.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; var mc = g.GetComponent<MeshCollider>();
  return $"malha={m?.name} v={m?.vertexCount} sub={m?.subMeshCount} tris={m?.triangles.Length/3} asset={AssetDatabase.GetAssetPath(m)} mats={string.Join(",", g.GetComponent<Renderer>().sharedMaterials.Select(x => x ? x.name : "-"))} colisor={(mc ? (mc.sharedMesh == m ? "mesma malha" : mc.sharedMesh?.name) : "não")} pos={g.transform.position} esc={g.transform.lossyScale}"; } }
