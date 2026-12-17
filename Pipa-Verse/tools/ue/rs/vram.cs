// Memória: texturas/malhas carregadas, avatares Genies, memória gráfica reservada (Profiler), carregamento terminou?
using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() {
  long tex = Resources.FindObjectsOfTypeAll<Texture>().Sum(t => Profiler.GetRuntimeMemorySizeLong(t)); long mesh = Resources.FindObjectsOfTypeAll<Mesh>().Sum(m => Profiler.GetRuntimeMemorySizeLong(m));
  int gen = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Count(a => a.Raiz);
  var tc = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetType().Name == "TelaCarregando");
  return $"texturas {tex >> 20} MB, malhas {mesh >> 20} MB, gráfico (driver) {Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB | avatares Genies {gen} | carregando ativo={(tc != null && tc.isActiveAndEnabled)} | multidão {(PipaVerse.MultidaoCidade.Instancia != null)} | quadro {Time.smoothDeltaTime * 1000:F0} ms"; } }
