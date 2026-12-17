using System.Linq; using UnityEngine;
public static class Script { public static string Run() {
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var cs = jog.GetComponentsInChildren<MonoBehaviour>().Where(m => m.GetType().Namespace != null && m.GetType().FullName.Contains("Corpo")).Select(m => m.GetType().Name + (m.enabled ? "" : "(off)"));
  var rbs = jog.GetComponentsInChildren<Rigidbody>(); 
  return $"pos {jog.transform.position:F1} | corpo: {string.Join(",", cs)} | rigidbodies {rbs.Length} dinâmicos {rbs.Count(r => !r.isKinematic)}"; } }
