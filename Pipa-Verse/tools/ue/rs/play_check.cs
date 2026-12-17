using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var tr = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name == "TrafegoCidade").ToList();
  var sem = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Semaforo_"));
  var vei = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.GetComponent("VeiculoRodas") != null).ToList();
  var j = GameObject.Find("Jogador");
  string fora = string.Join(",", vei.Where(v => !Physics.Raycast(v.position + Vector3.up * 3, Vector3.down, 8f)).Take(5).Select(v => v.name + v.position));
  return $"t={Time.time:F0}s fps~{1f / Time.smoothDeltaTime:F0} trafego={tr.Count} veiculos={vei.Count} semaforos={sem} jogador={j.transform.position} veículos sem chão: [{fora}] ex: {string.Join(" ", vei.Take(6).Select(v => v.name + v.position))}";
} }
