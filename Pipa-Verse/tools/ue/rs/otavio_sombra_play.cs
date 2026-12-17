// 12/12/2026: no Play, confere no Otávio vivo: renderers que projetam/recebem sombra (tem de dar 0), malhas antigas ligadas e triângulos.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var v = Object.FindFirstObjectByType<PipaVerse.Avatares.OtavioNovoVisual>(); if (v == null) return "sem Otávio novo";
  var raiz = v.transform;
  var rs = raiz.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff).ToArray();
  int proj = rs.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off), rec = rs.Count(r => r.receiveShadows);
  var mod = raiz.Find("Model"); int antigos = mod != null ? mod.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled && r.gameObject.activeInHierarchy) : -1;
  long tri = 0; foreach (var r in rs) { Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (m != null) tri += m.triangles.Length / 3; }
  var nomes = string.Join(",", rs.Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off || r.receiveShadows).Select(r => r.name));
  return $"ligados={rs.Length} projetam={proj} recebem={rec} antigosLigados={antigos} tri={tri} {nomes}";
} }
