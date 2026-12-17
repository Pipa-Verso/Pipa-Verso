using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_rapido";
  public static string Run() {
    string arg = "gravar";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as List<string>; return l == null ? "nada" : string.Join("\n", l.Distinct().Take(30)); }
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).ToList();
    var ant = ps.ToDictionary(p => p, p => p.transform.position); var log = new List<string>(); System.AppDomain.CurrentDomain.SetData(K, log); float t0 = Time.time, tq = Time.time;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 20f) { Application.onBeforeRender -= cb; return; } float dt = Time.time - tq; tq = Time.time; if (dt < 1e-4f) return;
      foreach (var p in ps) { if (!p) continue; var v = Vector3.Distance(new Vector3(p.transform.position.x, 0, p.transform.position.z), new Vector3(ant[p].x, 0, ant[p].z)) / dt; ant[p] = p.transform.position;
        if (v > 2.2f && v < 15f) { var mv = p.GetComponent<PipaVerse.Demo.PersonagemMovel>(); var ag = p.GetComponent<UnityEngine.AI.NavMeshAgent>();
          log.Add($"{p.name} v={v:F1} clipe={p.ClipeReal} Movel={(mv ? (mv.enabled + " andando=" + mv.Andando) : "-")} agente={(ag ? (ag.enabled + " vel=" + ag.velocity.magnitude.ToString("F1")) : "-")} pai={(p.transform.parent ? p.transform.parent.name : "-")} comps={string.Join(",", p.GetComponents<MonoBehaviour>().Where(c => c && c.enabled).Select(c => c.GetType().Name).Where(n => n.Contains("Persegu") || n.Contains("Corr") || n.Contains("Fug") || n.Contains("Segu") || n.Contains("Pipa")))}"); } } };
    Application.onBeforeRender += cb; return "gravando 20 s";
  } }
