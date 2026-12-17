// 29/10/2026 (pipa-verse-cc): quem gera os draws no quadro atual — renderers visíveis (câmera ou sombra) por grupo da cena (só lê)
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cam = Camera.main; var o = cam.transform.position; var g = new Dictionary<string, (int r, int sub, long tri, float dmin)>();
  int semLod = 0, pequenos = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.isVisible || r is ParticleSystemRenderer) continue;
    var t = r.transform; var nomes = new List<string>(); for (var x = t; x != null; x = x.parent) nomes.Add(x.name); nomes.Reverse();
    string k = string.Join("/", nomes.Take(Mathf.Min(3, nomes.Count - 1 > 0 ? nomes.Count - 1 : 1)));
    int sub = 1; long tri = 0; Mesh m = null;
    if (r is MeshRenderer) { var f = r.GetComponent<MeshFilter>(); m = f != null ? f.sharedMesh : null; } else if (r is SkinnedMeshRenderer sk) m = sk.sharedMesh;
    if (m != null) { sub = m.subMeshCount; for (int s = 0; s < sub; s++) tri += m.GetIndexCount(s) / 3; }
    float d = Vector3.Distance(o, r.bounds.center);
    if (r.GetComponentInParent<LODGroup>() == null) semLod++;
    if (r.bounds.size.magnitude < 1f && d > 40f) pequenos++;
    g.TryGetValue(k, out var v); g[k] = (v.r + 1, v.sub + sub, v.tri + tri, v.r == 0 ? d : Mathf.Min(v.dmin, d)); }
  var top = g.OrderByDescending(x => x.Value.sub).Take(25).Select(x => $"{x.Value.sub} sub/{x.Value.r} r/{x.Value.tri / 1000}k tri/{x.Value.dmin:F0}m {x.Key}");
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/otimiza/quem_desenha.txt", string.Join("\n", top) + $"\nsem LOD: {semLod}; pequenos (<1 m) a mais de 40 m: {pequenos}");
  return "total subs=" + g.Values.Sum(x => x.sub) + " renderers=" + g.Values.Sum(x => x.r) + " semLod=" + semLod + " pequenosLonge=" + pequenos; } }
