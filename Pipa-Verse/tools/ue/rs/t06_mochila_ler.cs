// 06/12 teste: a malha da mochila do jogador é legível? (só lê)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var g = Resources.Load<GameObject>("MochilasGenies/mochila_azul_laranja"); if (g == null) return "nula";
  return string.Join(" | ", g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => $"{s.name} v={s.sharedMesh.vertexCount} legivel={s.sharedMesh.isReadable} ossos={s.bones.Length} bs={s.sharedMesh.blendShapeCount}"));
} }
