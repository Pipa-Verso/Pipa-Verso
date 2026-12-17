// 29/10/2026 (pipa-verse-cc): conta componentes quentes no Play (só lê)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  string[] tipos = { "InstaladorIaNpc", "Motorista", "CaudaFisica", "LodPersonagens", "PeladaPES", "ObstaculosNpc", "SonsCidade", "NVBoids", "PesNoChaoNpc", "EmpinarComoJogador", "VidaNpc", "CerebroNpc", "Animator", "SkinnedMeshRenderer", "VeiculoRodas", "Rigidbody", "Personagem", "AtropelamentoTrafego", "SensorImpactoMundo", "TocadorPES", "PoseCalculadaGenies", "CarretelNaMao", "Pipa" };
  var todos = Object.FindObjectsByType<Component>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var g = todos.Where(c => c != null).GroupBy(c => c.GetType().Name).ToDictionary(x => x.Key, x => x.Count());
  return string.Join("; ", tipos.Select(t => t + "=" + (g.TryGetValue(t, out var n) ? n : 0))) + $"; total comps={todos.Length} GOs={Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length}"; } }
