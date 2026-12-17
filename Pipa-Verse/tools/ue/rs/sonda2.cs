using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var t = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Calcadas"); if (!t) return "sem";
  var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
  return $"ativo {t.activeInHierarchy} mesh {mf.sharedMesh.name} readable {mf.sharedMesh.isReadable} bounds {mr.bounds} mats {string.Join(",", mr.sharedMaterials.Select(m => m.name))} col {t.GetComponent<Collider>()}";
} }
