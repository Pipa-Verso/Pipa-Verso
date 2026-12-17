using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var s = "";
  foreach (var n in new[] { "ReeloCityBairros/MalhaViaria/Preenchimento_frestas", "ReeloCityBairros/Bairro_Arena/Calcada_externa.001", "ReeloCityBairros/MalhaViaria/Lotes_predios_removidos", "ReeloCityBairros/MalhaViaria/Calcada_encosto_T1" }) {
    var g = GameObject.Find(n); if (!g) { s += "SEM " + n + "\n"; continue; } var m = g.GetComponent<MeshFilter>().sharedMesh; var mr = g.GetComponent<MeshRenderer>();
    s += n.Split('/').Last() + " mesh=" + m.name + " v=" + m.vertexCount + " mats=" + string.Join(",", mr.sharedMaterials.Select((x, i) => (x ? x.name : "null") + ":" + (i < m.subMeshCount ? m.GetIndexCount(i) / 3 : 0))) + "\n"; }
  return s; } }
