using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
  var g = c.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && (f.sharedMesh.name.StartsWith("AbGLB_porta") || f.sharedMesh.name.StartsWith("PlantaGLB"))).GroupBy(f => f.sharedMesh.name + (f.gameObject.activeInHierarchy ? "" : "(off)"));
  var predios = c.Cast<Transform>().Count(t => t.name.StartsWith("Predio_Q"));
  var semPorta = c.Cast<Transform>().Where(t => t.name.StartsWith("Predio_Q") && t.gameObject.activeSelf && !t.GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh && f.sharedMesh.name.StartsWith("AbGLB_porta"))).Select(t => t.name).ToList();
  return string.Join(", ", g.Select(x => x.Key + "=" + x.Count())) + $" | prédios {predios}, sem porta de asset: {semPorta.Count} {string.Join(",", semPorta.Take(15))}";
} }
