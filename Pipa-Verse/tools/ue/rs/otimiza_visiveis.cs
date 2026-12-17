// 20/10/2026: em Play, triângulos que estão sendo desenhados agora (renderer.isVisible: câmera do jogo e sombras), somados por
// grupo (filho de ReeloCityBairros ou raiz da cena) e as 20 malhas visíveis mais pesadas. Escreve tools/otimiza/visiveis.txt.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var porGrupo = new Dictionary<string, (long tri, int n)>(); var malhas = new Dictionary<string, (long tri, int n)>(); long tot = 0; int vis = 0;
    var cam = Camera.main; var pc = cam ? cam.transform.position : Vector3.zero;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!r.isVisible || !r.enabled) continue;
      Mesh m = null; if (r is SkinnedMeshRenderer sk) m = sk.sharedMesh; else if (r.TryGetComponent<MeshFilter>(out var mf)) m = mf.sharedMesh; if (m == null) continue;
      long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (long)m.GetIndexCount(s) / 3;
      // LOD: só conta se for o nível ativo (o LODGroup liga/desliga renderers; isVisible já reflete isso)
      var raiz = r.transform; while (raiz.parent != null && raiz.parent.name != "ReeloCityBairros") raiz = raiz.parent;
      var g = raiz.name; porGrupo.TryGetValue(g, out var a); porGrupo[g] = (a.tri + t, a.n + 1);
      var k = $"{m.name} ({g})"; malhas.TryGetValue(k, out var b); malhas[k] = (b.tri + t, b.n + 1);
      tot += t; vis++; }
    var linhas = new List<string> { $"VISÍVEIS {vis} renderers, {tot / 1000}k triângulos (câmera em {pc})" };
    linhas.AddRange(porGrupo.OrderByDescending(x => x.Value.tri).Take(30).Select(x => $"{x.Value.tri / 1000,7}k tri {x.Value.n,6} obj  {x.Key}"));
    linhas.Add("--- malhas mais pesadas visíveis:");
    linhas.AddRange(malhas.OrderByDescending(x => x.Value.tri).Take(25).Select(x => $"{x.Value.tri / 1000,7}k tri ×{x.Value.n,4}  {x.Key}"));
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/otimiza/visiveis.txt", linhas);
    return linhas[0];
  }
}
