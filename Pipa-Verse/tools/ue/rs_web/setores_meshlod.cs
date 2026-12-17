// agente C 04/11: gerador de LOD do Unity (meshoptimizer) nas células
using UnityEngine;
public static class Script {
  public static string Run() => PipaVerse.Web.WebSetores.TestarMeshLod(new Vector2Int(-1, -1)) + " || " + PipaVerse.Web.WebSetores.TestarMeshLod(new Vector2Int(4, 2));
}
