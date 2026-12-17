// 26/11/2026: SÓ LEITURA, em Play — por que cada setor está carregado (distância ao jogador, pinos que seguram) e as 20 maiores texturas.
using UnityEngine; using UnityEngine.Profiling; using UnityEngine.SceneManagement; using System.Text; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var s = new StringBuilder();
  Transform jog = null; var tj = System.Type.GetType("PipaVerse.Jogador, Assembly-CSharp") ?? System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.Jogador")).FirstOrDefault(t => t != null);
  if (tj != null) { var p = tj.GetProperty("Atual", BindingFlags.Static | BindingFlags.Public); var o = p?.GetValue(null) as Component; if (o != null) jog = o.transform; }
  Vector3 J = jog != null ? jog.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
  s.Append($"JOGADOR {(jog != null ? "" : "(câmera) ")}em ({J.x:F0}, {J.y:F0}, {J.z:F0})\n");
  var ts = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.Mundo.StreamingSetores")).FirstOrDefault(t => t != null);
  if (ts != null) {
    foreach (var n in new[] { "RaioEntra", "RaioSai", "Medio", "Alcance", "Nivel" }) { var p = ts.GetProperty(n, BindingFlags.Static | BindingFlags.Public); if (p != null) s.Append($"{n}={p.GetValue(null)} "); }
    var fp = ts.GetField("pinos", BindingFlags.Static | BindingFlags.NonPublic); var lista = fp?.GetValue(null) as IList;
    s.Append($"| pinos: {(lista == null ? "n/d" : lista.Count.ToString())}");
    if (lista != null) foreach (var pi in lista) { var t = pi.GetType(); var pos = (Vector3)t.GetField("p").GetValue(pi); var r = (float)t.GetField("raio").GetValue(pi); var d = t.GetField("dono").GetValue(pi); s.Append($" [{d} em ({pos.x:F0},{pos.z:F0}) raio {r:F0} a {Vector3.Distance(pos, J):F0} m]"); }
    s.Append("\n");
  }
  for (int i = 0; i < SceneManager.sceneCount; i++) {
    var c = SceneManager.GetSceneAt(i); if (!c.isLoaded || !(c.name.StartsWith("Perto_") || c.name.StartsWith("Medio_"))) continue;
    Bounds b = new Bounds(); bool tem = false; long nr = 0;
    foreach (var g in c.GetRootGameObjects()) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { nr++; if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
    float d = tem ? Mathf.Sqrt(b.SqrDistance(J)) : -1;
    s.Append($"{c.name}: centro ({b.center.x:F0},{b.center.z:F0}) tamanho {b.size.x:F0}×{b.size.z:F0} | distância da borda ao jogador {d:F0} m | renderers {nr}\n");
  }
  var tx = Resources.FindObjectsOfTypeAll<Texture>().Select(t => (t, m: Profiler.GetRuntimeMemorySizeLong(t))).OrderByDescending(x => x.m).ToList();
  long tot = tx.Sum(x => x.m); s.Append($"TEXTURAS: {tx.Count}, total {tot / 1048576} MB; 20 maiores:\n");
  foreach (var x in tx.Take(20)) { var t2 = x.t as Texture2D; s.Append($"  {x.m / 1048576f:F1} MB {x.t.name} {x.t.width}x{x.t.height} {(t2 != null ? t2.format.ToString() : x.t.GetType().Name)}\n"); }
  return s.ToString(); } }
