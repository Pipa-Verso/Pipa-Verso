// #7: custo dos avatares Genies em Play: quantos, vértices/triângulos/submalhas por avatar, ossos, memória de textura.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  var avs = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.Raiz).ToList();
  long vt = 0; var texs = new System.Collections.Generic.HashSet<Texture>();
  foreach (var a in avs) { int v = 0, t = 0, sm = 0, b = 0; foreach (var s in a.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (!s.sharedMesh) continue; v += s.sharedMesh.vertexCount; t += s.sharedMesh.triangles.Length / 3; sm += s.sharedMesh.subMeshCount; b += s.bones.Length;
      foreach (var m in s.sharedMaterials) if (m) foreach (var n in m.GetTexturePropertyNames()) { var x = m.GetTexture(n); if (x) texs.Add(x); } }
    vt += v; if (sb.Length < 900) sb.Append($"{a.name}: v{v} t{t} sub{sm} ossos{b}; "); }
  long mem = texs.Sum(x => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x));
  var motoristas = Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(FindObjectsSortMode.None).Length;
  return $"avatares Genies {avs.Count} (motoristas {motoristas}); vértices total {vt}; texturas {texs.Count} = {mem / 1048576} MB; fps {1f / Time.smoothDeltaTime:F0} | " + sb; } }
