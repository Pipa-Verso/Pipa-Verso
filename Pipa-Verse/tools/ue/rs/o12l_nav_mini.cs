// O12L (16/11): só lê. Assa um NavMesh pequeno em volta do 93 (mesma receita) e pergunta se há NavMesh dentro; com e sem a caixa do 93.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var cfg = NavMesh.GetSettingsByID(0); cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f; cfg.overrideTileSize = true; cfg.tileSize = 256;
  var lim = new Bounds(new Vector3(411f, 40f, 361f), new Vector3(60f, 140f, 40f)); var mask = PipaVerse.Tri.MascaraCenario;
  var fontes = new List<NavMeshBuildSource>(); var marc = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).Select(l => new NavMeshBuildMarkup { root = l.transform, overrideArea = true, area = 1 }).ToList();
  NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, marc, fontes);
  var sb = new StringBuilder($"cfg raio {cfg.agentRadius} altura {cfg.agentHeight} degrau {cfg.agentClimb} inclinação {cfg.agentSlope}; fontes {fontes.Count}\n");
  var b93 = fontes.Where(f => f.component && f.component.name.StartsWith("LP_93")).ToList(); foreach (var f in b93) sb.Append($"fonte 93: {f.shape} size {f.size} matriz pos {f.transform.GetColumn(3)}\n");
  var d = NavMeshBuilder.BuildNavMeshData(cfg, fontes, lim, Vector3.zero, Quaternion.identity); var inst = NavMesh.AddNavMeshData(d);
  try { bool ok = NavMesh.SamplePosition(new Vector3(412f, 0.3f, 360f), out var h, 0.6f, NavMesh.AllAreas); sb.Append($"dentro do 93: {(ok ? "NavMesh em " + h.position.ToString("F2") : "sem NavMesh")}\n"); } finally { NavMesh.RemoveNavMeshData(inst); }
  return sb.ToString(); } }
