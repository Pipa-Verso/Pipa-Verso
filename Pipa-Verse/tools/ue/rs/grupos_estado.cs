using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var gs = PipaVerse.GrupoNpc.todos.Where(g => g != null && g.chefe != null).ToList();
  int lado = 0, atras = 0, longe = 0, andando = 0, parados = 0; var dists = new System.Collections.Generic.List<float>();
  foreach (var g in gs) {
    var pc = g.chefe.transform.position; var eu = g.transform.position; var v = g.chefe.Velocidade; v.y = 0;
    var d = eu - pc; d.y = 0; dists.Add(d.magnitude);
    if (v.magnitude > 0.3f) { andando++; var f = v.normalized; float lat = Mathf.Abs(Vector3.Dot(d, new Vector3(f.z, 0, -f.x))), lon = Vector3.Dot(d, f);
      if (d.magnitude > 2.5f) longe++; else if (lat > 0.45f && Mathf.Abs(lon) < 0.6f) lado++; else atras++; }
    else parados++;
  }
  return $"{PipaVerse.GruposCidade.Resumo} | grupos {gs.Count}: andando {andando} (lado a lado {lado}, em fila {atras}, longe {longe}), parados {parados} | distância média {(dists.Count > 0 ? dists.Average() : 0):F2} m, máx {(dists.Count > 0 ? dists.Max() : 0):F2}"; } }
