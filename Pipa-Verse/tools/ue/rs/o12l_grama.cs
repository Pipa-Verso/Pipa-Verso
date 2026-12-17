// O12L (16/11): só lê. Malha do Chao_grama_cidade: asset, vértices perto do beira-mar novo (x -236..-217, z 220..246).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros/Chao_grama_cidade"); if (g == null) return "sem";
  var mf = g.GetComponent<MeshFilter>(); var mc = g.GetComponent<MeshCollider>(); var m = mf ? mf.sharedMesh : mc.sharedMesh;
  var vs = m.vertices; var sb = new StringBuilder($"malha {m.name} {AssetDatabase.GetAssetPath(m)} vértices {vs.Length} colisor {(mc ? AssetDatabase.GetAssetPath(mc.sharedMesh) + " " + mc.sharedMesh.name : "-")} prefab={PrefabUtility.IsPartOfPrefabInstance(g)}\n");
  var perto = vs.Select(v => g.transform.TransformPoint(v)).Where(w => w.x > -240 && w.x < -213 && w.z > 216 && w.z < 250).ToList();
  sb.Append($"vértices na área {perto.Count}: " + string.Join(" ", perto.Take(40).Select(w => $"({w.x:F1},{w.y:F2},{w.z:F1})")));
  return sb.ToString(); } }
