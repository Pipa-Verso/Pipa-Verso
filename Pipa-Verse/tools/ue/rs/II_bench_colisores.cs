// 05/11/2026 agente II — (d) fora do Play, não salva: tempo de registrar os colisores da cidade na física (desligar e religar
// todos os MeshColliders e, separado, BoxColliders da ReeloCityBairros) e tempo de "cozinhar" as malhas de colisão distintas
// (Physics.BakeMesh), que é o que o Unity faz na carga quando a malha não vem pré-cozida.
using UnityEngine; using UnityEngine.SceneManagement; using System.Linq; using System.Diagnostics;
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = SceneManager.GetSceneByName("ReeloCity").GetRootGameObjects().First(g => g.name == "ReeloCityBairros");
  var mcs = raiz.GetComponentsInChildren<MeshCollider>(true).Where(c => c.enabled && c.gameObject.activeInHierarchy).ToArray();
  var bcs = raiz.GetComponentsInChildren<BoxCollider>(true).Where(c => c.enabled && c.gameObject.activeInHierarchy).ToArray();
  var sw = Stopwatch.StartNew();
  foreach (var c in mcs) c.enabled = false; Physics.SyncTransforms(); long off = sw.ElapsedMilliseconds; sw.Restart();
  foreach (var c in mcs) c.enabled = true; Physics.SyncTransforms(); long on = sw.ElapsedMilliseconds; sw.Restart();
  foreach (var c in bcs) c.enabled = false; Physics.SyncTransforms(); long boff = sw.ElapsedMilliseconds; sw.Restart();
  foreach (var c in bcs) c.enabled = true; Physics.SyncTransforms(); long bon = sw.ElapsedMilliseconds;
  var malhas = mcs.Select(c => c.sharedMesh).Where(m => m && m.isReadable).Distinct().ToArray();
  long tris = malhas.Sum(m => (long)m.triangles.Length / 3);
  sw.Restart(); foreach (var m in malhas) Physics.BakeMesh(m.GetInstanceID(), false); long bake = sw.ElapsedMilliseconds;
  int naoLegiveis = mcs.Select(c => c.sharedMesh).Where(m => m && !m.isReadable).Distinct().Count();
  return $"MeshColliders={mcs.Length} religar={on} ms (desligar {off} ms) | BoxColliders={bcs.Length} religar={bon} ms | malhas de colisao distintas={malhas.Length} ({tris} tri) cozinhar todas={bake} ms; nao legiveis={naoLegiveis}";
} }
