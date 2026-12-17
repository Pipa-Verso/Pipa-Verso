using UnityEngine; using UnityEngine.Profiling; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var rts = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.dimension == UnityEngine.Rendering.TextureDimension.Tex2DArray && t.IsCreated()).ToArray();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); string jog = "?";
  foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None))
    if (av.GetComponentInParent<PipaVerse.Jogador>() != null || (av.Raiz != null && av.Raiz.GetComponentInParent<PipaVerse.Jogador>() != null))
      foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_Tattoos")) jog = m.GetTexture("_Tattoos")?.GetType().Name;
  return $"liberadas {PipaVerse.TatuagensVazias.Liberadas} | RT de tatuagem ainda ativas {rts.Length} ({rts.Sum(t => Profiler.GetRuntimeMemorySizeLong(t)) >> 20} MB) | tatuagem do jogador: {jog} | driver {Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB | quadro {Time.smoothDeltaTime * 1000:F0} ms"; } }
