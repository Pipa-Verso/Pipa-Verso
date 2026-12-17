using UnityEngine;
public static class Script { public static string Run() { var s=""; var r=GameObject.Find("Interiores");
 foreach (Transform t in r.transform) { var mc=t.GetComponentsInChildren<MeshCollider>(true).Length; var bc=t.GetComponentsInChildren<BoxCollider>(true).Length; var l=t.GetComponentsInChildren<Light>(true); 
  s += $"{t.name} pos {t.position} ativo {t.gameObject.activeSelf} filhos[{string.Join(",", System.Linq.Enumerable.Take(System.Linq.Enumerable.Select(System.Linq.Enumerable.Cast<Transform>(t), c=>c.name), 12))}] mc {mc} bc {bc} luzes {l.Length} camada {LayerMask.LayerToName(t.GetComponentInChildren<Renderer>(true)?.gameObject.layer ?? 0)} | "; }
 return s; } }
