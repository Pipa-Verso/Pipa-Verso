using UnityEngine; using UnityEditor; using System.Linq; using System.Diagnostics;
public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "não está em Play";
  var cam = Camera.main; var s = $"cam={cam.transform.position} ";
  // custo de render isolado: renderiza a câmera principal N vezes em RT e mede (CPU), alternando partes da cena
  var rt = new RenderTexture(1280, 720, 24); var ant = cam.targetTexture; cam.targetTexture = rt;
  float Med() { cam.Render(); var w = Stopwatch.StartNew(); for (int i = 0; i < 5; i++) cam.Render(); return w.ElapsedMilliseconds / 5f; }
  var flo = GameObject.Find("ReeloCityBairros/Floresta"); var cid = GameObject.Find("ReeloCityBairros");
  var lods = cid.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Aberturas_LOD").Select(t => t.gameObject).ToList();
  var casas = cid.transform.Find("CasasQuadrasNovas").gameObject;
  s += $"tudo={Med():F1}ms; ";
  flo.SetActive(false); s += $"sem floresta={Med():F1}ms; "; flo.SetActive(true);
  foreach (var g in lods) g.SetActive(false); s += $"sem aberturas={Med():F1}ms; "; foreach (var g in lods) g.SetActive(true);
  casas.SetActive(false); s += $"sem casas novas={Med():F1}ms; "; casas.SetActive(true);
  cam.targetTexture = ant; rt.Release();
  var col = flo.transform.Find("FlorestaColisores"); s += $"colisores floresta={(col ? col.childCount : 0)}; dt atual {Time.smoothDeltaTime * 1000:F0} ms";
  return s;
} }
