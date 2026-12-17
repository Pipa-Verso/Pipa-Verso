using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var mc = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosReais/Predio_Q14_116").GetComponentsInChildren<MeshCollider>().First(c => c.name == "Corpo_2");
  var m = mc.sharedMesh; return $"b={m.bounds} tris={string.Join(",", m.triangles)} v=" + string.Join(" ", m.vertices.Select(v => $"({v.x:F2};{v.y:F2};{v.z:F2})"));
}}
