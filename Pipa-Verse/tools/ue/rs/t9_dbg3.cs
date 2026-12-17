using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh;
  bool Bad(Vector3 v) => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x);
  int bv = m.vertices.Count(Bad), bn = m.normals.Count(Bad), zn = m.normals.Count(n => n.sqrMagnitude < 0.5f), bt = m.tangents.Count(t => float.IsNaN(t.x) || float.IsNaN(t.w));
  var po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
  int zo = po.normals.Count(n => n.sqrMagnitude < 0.5f);
  var outros = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(q => q && q.name == "tri_pedra_ffffff_1_1_n")).Take(3).Select(r => r.name + ":" + r.GetComponent<MeshFilter>().sharedMesh.name);
  return $"NaN v{bv} n{bn} t{bt}; normais zero novo {zn} original {zo}; outros com o material: {string.Join(" ", outros)}";
} }
