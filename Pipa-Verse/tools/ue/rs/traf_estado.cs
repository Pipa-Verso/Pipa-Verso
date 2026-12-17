using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ms = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None);
  int andando = ms.Count(m => m.v > 0.5f), parados = ms.Count(m => m.v <= 0.5f);
  var mot = Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(FindObjectsSortMode.None);
  return $"veículos {ms.Length}: andando {andando}, parados {parados}; motoristas {mot.Length}, prontos {mot.Count(x => x.PoseAtiva)}; fps {1f / Time.smoothDeltaTime:F0}; " +
         string.Join(" ", ms.Where(m => m.name.Contains("Anel") || m.name.Contains("Cidade_0")).Take(8).Select(m => m.name.Replace("Trafego_", "") + "=" + m.v.ToString("F1")));
} }
