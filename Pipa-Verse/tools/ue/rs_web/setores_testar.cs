// agente C 04/11: solda por posição (topologia) — redução
using UnityEngine; using UnityMeshSimplifier;
public static class Script {
  static SimplificationOptions O() => new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false, EnableSmartLink = false, VertexLinkDistance = 0.001, MaxIterationCount = 100, Agressiveness = 7, ManualUVComponentCount = true, UVComponentCount = 2 };
  public static string Run() {
    var v = new[] { O() }; var n = new[] { "topologia" };
    return PipaVerse.Web.WebSetores.Testar(new Vector2Int(-1, -1), v, n) + PipaVerse.Web.WebSetores.Testar(new Vector2Int(4, 2), v, n) + PipaVerse.Web.WebSetores.Testar(new Vector2Int(0, -1), v, n);
  }
}
