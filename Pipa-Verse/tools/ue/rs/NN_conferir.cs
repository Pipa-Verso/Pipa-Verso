// 06/11/2026 agente NN (copia do II_conferir.cs do agente II) — contagem de objetos da ReeloCity (em Play ou fora) e conferências: LODGroups com renderizador sumido,
// plantas instanciadas carregadas, cenas/câmeras. Saída em tools/agentes_2026-11-06/NN_malhas/medicoes/conferir_<rotulo>.txt
// (rótulo em II_objetos/rotulo.txt).
using System.Linq; using UnityEngine; using UnityEngine.SceneManagement; using System.Text;
public static class Script { public static string Run() {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/NN_malhas/";
  var rot = System.IO.File.ReadAllText(DIR + "rotulo.txt").Trim();
  var sb = new StringBuilder();
  var city = SceneManager.GetSceneByName("ReeloCity");
  if (!city.IsValid() || !city.isLoaded) return "ERRO: ReeloCity nao carregada";
  var roots = city.GetRootGameObjects();
  int tr = 0, mr = 0, lod = 0, col = 0, lodNull = 0;
  foreach (var r in roots) {
    tr += r.GetComponentsInChildren<Transform>(true).Length; mr += r.GetComponentsInChildren<MeshRenderer>(true).Length;
    col += r.GetComponentsInChildren<Collider>(true).Length;
    foreach (var g in r.GetComponentsInChildren<LODGroup>(true)) { lod++; if (g.GetLODs().Any(l => l.renderers.Any(x => x == null))) lodNull++; }
  }
  sb.Append($"play={Application.isPlaying} ReeloCity: GOs={tr} MeshRenderers={mr} LODGroups={lod} colisores={col} LODGroupsComRendererNulo={lodNull}");
  int pis = 0;
#if UNITY_EDITOR
  foreach (var r in roots) pis += r.GetComponentsInChildren<Transform>(true).Count(t => UnityEditor.PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
  sb.Append($" raizesPrefab={pis}");
#endif
  var bairros = roots.FirstOrDefault(r => r.name == "ReeloCityBairros");
  if (bairros) {
    sb.Append(" | ReeloCityBairros GOs=" + bairros.GetComponentsInChildren<Transform>(true).Length + " MR=" + bairros.GetComponentsInChildren<MeshRenderer>(true).Length);
    foreach (var p in new[] { "CasasNovas/Quadras_T07", "CasasNovas/Quadras", "CasasNovas/Praca", "Bairro_Vila/Vila_FrentesPedra", "Bairro_Praca", "Bairro_Parque" }) {
      var t = bairros.transform.Find(p); if (!t) { sb.Append($" {p}=?"); continue; }
      sb.Append($" {p}: GOs={t.GetComponentsInChildren<Transform>(true).Length} MR={t.GetComponentsInChildren<MeshRenderer>(true).Length}");
    }
  }
  var pl = Object.FindObjectsByType<PipaVerse.PlantasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  sb.Append(" | plantasInstanciadas=" + string.Join(",", pl.Select(p => p.Carregadas + "/" + p.isActiveAndEnabled)) + " desenhadasUltCam=" + PipaVerse.PlantasInstanciadas.UltDesenhadas);
  sb.Append(" | cenas=" + SceneManager.sceneCount + " cameras=" + string.Join(",", Camera.allCameras.Select(c => c.name)));
  sb.Append($" | mem={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576}MB");
  System.IO.Directory.CreateDirectory(DIR + "medicoes");
  System.IO.File.WriteAllText(DIR + "medicoes/conferir_" + rot + ".txt", sb.ToString());
  return sb.ToString(); } }
