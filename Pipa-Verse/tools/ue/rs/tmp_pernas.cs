using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const string K = "tmp_pernas";
  public static string Run() {
    string arg = "@ARG@";
    if (arg == "ler") { var l = System.AppDomain.CurrentDomain.GetData(K) as Dictionary<string, int>; return l == null ? "nada" : string.Join("\n", l.OrderByDescending(x => x.Value).Take(25).Select(x => x.Value + "x " + x.Key)); }
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).ToList();
    var cont = new Dictionary<string, int>(); System.AppDomain.CurrentDomain.SetData(K, cont);
    var ant = ps.ToDictionary(p => p, p => p.transform.position); float t0 = Time.time, tq = Time.time; int quadros = 0;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time - t0 > 20f) { Application.onBeforeRender -= cb; return; } float dt = Time.time - tq; tq = Time.time; if (dt < 1e-4f) return; quadros++;
      foreach (var p in ps) { if (!p) continue; var d = p.transform.position - ant[p]; d.y = 0; float v = d.magnitude / dt; ant[p] = p.transform.position; if (v < 0.08f || v > 12f) continue;
        string r = p.ClipeReal ?? "-"; float w = (r.StartsWith("andar") || r.StartsWith("correr")) ? p.PesoDoClipe(r) : 0f; var emp = p.GetComponent<PipaVerse.EmpinarComoJogador>(); float pp = emp && emp.PoseAtiva ? emp.PosePesoPernas : 0f; float wl = w * (1f - pp);
        string faixa = v < 0.3f ? "0,08–0,3" : v < 1f ? "0,3–1" : v < 2f ? "1–2" : v < 3.7f ? "2–3,7" : ">3,7";
        if (wl >= 0.5f) continue; var mv = p.GetComponent<PipaVerse.Demo.PersonagemMovel>(); var ag = p.GetComponent<UnityEngine.AI.NavMeshAgent>(); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; string Campo(string n) { if (!mv) return "-"; var f = mv.GetType().GetField(n, bf); return f == null ? "?" : f.GetValue(mv)?.ToString(); }
        string chave = $"{p.name.Substring(10)} v {faixa} | {r} | movel={(mv ? mv.enabled.ToString() : "-")} andando={(mv ? mv.Andando.ToString() : "-")} indo={Campo("indo")} pernasAndando={Campo("PernasAndando")} agente={(ag ? (ag.enabled + "/" + ag.velocity.magnitude.ToString("F2") + "/upd=" + ag.updatePosition) : "-")} ocupado={p.Ocupado}";
        cont[chave] = cont.TryGetValue(chave, out var c) ? c + 1 : 1; } };
    Application.onBeforeRender += cb; return "gravando " + ps.Count + " crianças 20 s";
  } }
