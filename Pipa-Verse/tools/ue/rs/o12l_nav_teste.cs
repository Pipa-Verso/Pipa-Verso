// O12L (16/11): só lê. Carrega o NavMesh do Centro por um instante (como o PovoarCidade no Play) e pergunta se há NavMesh dentro do 93.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var d = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/PipaVerse/Resources/NavMeshBairros/Centro.asset"); var inst = NavMesh.AddNavMeshData(d); var sb = new StringBuilder($"navmesh {d.name} pos {d.position} \n");
  try { foreach (var p in new[] { new Vector3(412f, 0.3f, 360f), new Vector3(408f, 0.3f, 361f), new Vector3(416f, 0.3f, 359f), new Vector3(274f, 0.3f, 455f), new Vector3(425f, 0.3f, 280f) }) {
      bool ok = NavMesh.SamplePosition(p, out var h, 0.6f, NavMesh.AllAreas); sb.Append($"{p}: {(ok ? "NavMesh em " + h.position.ToString("F2") : "sem NavMesh")}\n"); }
    var tri = NavMesh.CalculateTriangulation(); sb.Append($"triângulos do NavMesh carregado: {tri.indices.Length / 3}");
  } finally { NavMesh.RemoveNavMeshData(inst); }
  return sb.ToString(); } }
