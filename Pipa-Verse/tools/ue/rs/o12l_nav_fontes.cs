// O12L (16/11): só lê. Fontes que o NavMesh do Centro junta (mesma receita do o12g_nav_Centro2): quantas, por tipo, e se os LP_ entram.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var c = new Vector3(371f, 0f, 371.5f); var m = new Vector2(167f, 163f); var lim = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
  var fontes = new List<NavMeshBuildSource>(); var mask = PipaVerse.Tri.MascaraCenario;
  NavMeshBuilder.CollectSources(lim, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
  var sb = new StringBuilder($"fontes {fontes.Count}: " + string.Join(", ", fontes.GroupBy(f => f.shape).Select(g => g.Key + " " + g.Count())) + "\n");
  var nomes = fontes.Select(f => f.component ? f.component.name : "-").ToList(); sb.Append($"LP_ entre as fontes: {nomes.Count(n => n.StartsWith("LP_"))}\n");
  var lp = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).First(l => l.name.StartsWith("LP_93")); var bc = lp.GetComponent<BoxCollider>();
  sb.Append($"LP_93 BoxCollider ligado {bc.enabled} ativo {bc.gameObject.activeInHierarchy} camada {bc.gameObject.layer} na máscara {((mask >> bc.gameObject.layer) & 1)} estático {GameObjectUtility.GetStaticEditorFlags(bc.gameObject)}\n");
  sb.Append("amostra: " + string.Join(", ", nomes.Take(15)));
  return sb.ToString(); } }
