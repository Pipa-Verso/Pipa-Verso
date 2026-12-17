// 28/10/2026: custo da física das caudas em Play: mede o tempo de CPU das 86 CaudaFisica (Avancar chamado por fora, 60 vezes) e o fps.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var fis = Object.FindObjectsByType<PipaVerse.CaudaFisica>(FindObjectsSortMode.None).Where(f => f.enabled).ToArray();
  var sw = System.Diagnostics.Stopwatch.StartNew();
  for (int i = 0; i < 60; i++) foreach (var f in fis) f.Avancar(1f / 60f);
  sw.Stop();
  return $"{fis.Length} caudas: {sw.Elapsed.TotalMilliseconds / 60.0:0.00} ms por quadro (o mesmo passo do LateUpdate, com o corte por distância); fps agora {1f / Time.smoothDeltaTime:0} ({Time.smoothDeltaTime * 1000f:0.0} ms)"; } }
