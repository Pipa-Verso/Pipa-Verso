// HH (05/11/2026): conferência depois do controle — cenas, luz/céu, câmeras, cães, Digo, duplicados; foto do jogo
using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  sb.Append("cenas=" + SceneManager.sceneCount + " [");
  for (int i = 0; i < SceneManager.sceneCount; i++) sb.Append(SceneManager.GetSceneAt(i).name + (SceneManager.GetSceneAt(i).isLoaded ? "" : "(nao)") + " ");
  sb.Append("] ativa=" + SceneManager.GetActiveScene().name);
  sb.Append($" | fog={RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogStartDistance:F0}-{RenderSettings.fogEndDistance:F0} amb={RenderSettings.ambientMode} sky={RenderSettings.ambientSkyColor} skybox={(RenderSettings.skybox ? RenderSettings.skybox.name : "-")} sol={(RenderSettings.sun ? RenderSettings.sun.name : "-")} probe0={RenderSettings.ambientProbe[0, 0]:F3},{RenderSettings.ambientProbe[1, 0]:F3},{RenderSettings.ambientProbe[2, 0]:F3} refl={RenderSettings.defaultReflectionMode} intens={RenderSettings.ambientIntensity:F2}");
  sb.Append(" | cameras=" + string.Join(",", Camera.allCameras.Select(c => c.name + "@" + c.depth)));
  sb.Append(" listeners=" + Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled));
  sb.Append($" | caesRua={PipaVerse.AnimaisCidade.caes.Count} pontosRua={PipaVerse.AnimaisCidade.pontosRua.Count} caesDono={Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.None).Length} caoDeRua={Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None).Length}");
  var digo = Object.FindObjectsByType<PipaVerse.Avatares.DigoNovoVisual>(FindObjectsSortMode.None);
  sb.Append(" digoVisual=" + string.Join(",", digo.Select(d => d.Visual != null)));
  int tr = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
  var city = SceneManager.GetSceneByName("ReeloCity");
  var roots = city.IsValid() ? city.GetRootGameObjects() : new GameObject[0];
  var dups = roots.GroupBy(r => r.name).Where(g => g.Count() > 1).Select(g => g.Key + "x" + g.Count());
  sb.Append($" | transforms={tr} raizesCidade={roots.Length} dupRaizes=[{string.Join(",", dups)}]");
  sb.Append($" | mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576}MB mono={UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576}MB");
  System.IO.File.WriteAllLines(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/HH_aditivo/medicoes/foto.txt").Trim().Replace(".png","_raizes.txt").Replace("production/qa/evidence/ativacao-2026-11-05/","tools/agentes_2026-11-05/HH_aditivo/medicoes/"), roots.Select(r => r.name + (r.activeSelf ? "" : " (off)")).OrderBy(x => x).ToArray());
  var dd = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(g => g.transform.parent == null && g.scene.name == "DontDestroyOnLoad").Select(g => g.name).OrderBy(x => x);
  sb.Append(" | ddol=[" + string.Join(",", dd) + "]");
  var foto = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/HH_aditivo/medicoes/foto.txt").Trim();
  ScreenCapture.CaptureScreenshot(foto); sb.Append(" foto=" + foto);
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/HH_aditivo/medicoes/conferir_ultimo.txt", sb.ToString());
  return sb.ToString(); } }
