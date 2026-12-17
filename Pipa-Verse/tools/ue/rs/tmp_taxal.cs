// 08/12/2026: só leitura. Taxa da correção da trava no apoio (quanto o pé da animação anda no mundo por s) ÷ velocidade do corpo, nas crianças andando.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { const string K = "tmp_taxa";
  public static string Run() {
    string arg = "ler";
    if (arg == "ler") { var f = System.AppDomain.CurrentDomain.GetData(K) as System.Func<string>; return f == null ? "nada" : f(); }
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Avatares.PesNoChaoNpc);
    var fTrava = T.GetField("travaA", BF); var fV = T.GetField("vBaseQ", BF); var fAD = T.GetField("travaAD", BF); var fAP = T.GetField("travaAP", BF);
    var jog = PipaVerse.Jogador.Atual.transform.position;
    var lista = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() != null).OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(10).ToList();
    var ant = new Dictionary<string, Vector3>(); var raizA = new Dictionary<string, Vector3>(); float somaPe = 0, somaCorpo = 0, somaFrente = 0; int n = 0; var por = new Dictionary<string, float[]>();
    System.AppDomain.CurrentDomain.SetData(K, (System.Func<string>)(() => $"quadros travados {n} | pé da animação no mundo {somaPe / Mathf.Max(1e-4f, somaCorpo):F3} × a velocidade do corpo (para trás {somaFrente / Mathf.Max(1e-4f, somaCorpo):F3}) | " + string.Join(" | ", por.Select(x => $"{x.Key} {x.Value[0] / Mathf.Max(1e-4f, x.Value[1]):F2} (v {x.Value[1] / Mathf.Max(1e-4f, x.Value[2]):F2})"))));
    float fim = Time.time + 4f; int ultQ = -1;
    UnityEngine.Events.UnityAction cb = null;
    cb = () => { if (Time.time > fim) { Application.onBeforeRender -= cb; return; } if (Time.frameCount == ultQ || Time.deltaTime <= 0) return; ultQ = Time.frameCount;
      foreach (var p in lista) { if (p == null || !(p.ClipeReal ?? "").StartsWith("andar")) continue; var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
        var raiz = p.transform.position; Vector3 ra; bool temR = raizA.TryGetValue(p.name, out ra); raizA[p.name] = raiz; if (!temR) continue; var dr = raiz - ra; dr.y = 0; float corpo = dr.magnitude; if (corpo < 1e-4f) continue;
        for (int k = 0; k < 2; k++) { string key = p.name + k; bool tr = ((bool[])fTrava.GetValue(pes))[k]; var ad = ((Vector3[])fAD.GetValue(pes))[k];
          if (tr && ant.TryGetValue(key, out var adA)) { var dd = ad - adA; dd.y = 0; somaPe += dd.magnitude; somaCorpo += corpo; somaFrente += Vector3.Dot(dd, dr.normalized); n++;
            if (!por.ContainsKey(p.name)) por[p.name] = new float[3]; por[p.name][0] += dd.magnitude; por[p.name][1] += corpo; por[p.name][2] += Time.deltaTime; }
          if (tr) ant[key] = ad; else ant.Remove(key); } } };
    Application.onBeforeRender += cb; return "gravando " + lista.Count;
  } }
