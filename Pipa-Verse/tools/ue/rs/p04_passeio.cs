// 23–24/11/2026 (P04): DESLIZAMENTO medido no pé de apoio (pedido: "pé de apoio sem escorregar, ≤ 2 cm por passo").
// @ARG@ = "<n> <seg> [empinador|todos]" | "ler". Pega os N personagens mais perto do jogador (empinadores ou todos) e, a cada quadro:
//  - velocidade do corpo no chão, clipe, "pernas"/"peso" do EmpinarComoJogador (se houver), giro da coxa (°/s);
//  - PISADA: o pé mais baixo é o de apoio; enquanto ele é o de apoio, soma o quanto ele anda no plano (escorregar). Cada troca de pé
//    fecha uma pisada; vale só pisada com o corpo andando (> 0,2 m/s) e com ≥ 0,12 s.
// Saída: por personagem, nº de pisadas, escorregar mediano e máximo (cm), quantas > 2 cm; e o resumo. Log: medidas/passeio.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static string arq = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/passeio.txt";
  class S { public PipaVerse.Personagem p; public Vector3 pos; public Quaternion coxa; public bool tem; public int apoio = -1; public Vector3 peAnt; public float escorr, escorrSin, tApoio, vSoma; public int nV; public List<float> sinais = new List<float>();
    public List<float> pisadas = new List<float>(); public List<string> amostras = new List<string>(); public float giroSoma; public int nAnd, nAndParado; public Dictionary<string, int> clipes = new Dictionary<string, int>(); }
  static List<S> alvos = new List<S>(); static double t0, tAnt, dur; static string id;
  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(arq) ? System.IO.File.ReadAllText(arq) : "nada";
    var a = ARG.Split(' '); int n = int.Parse(a[0]); dur = double.Parse(a[1]); bool so = a.Length < 3 || a[2] == "empinador";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    alvos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
      .Where(p => p.Animator != null && p.Animator.isHuman && p.GetComponentInParent<PipaVerse.Jogador>() == null && (!so || p.name.StartsWith("Empinador_")))
      .OrderBy(p => (p.transform.position - j.transform.position).sqrMagnitude).Take(n).Select(p => new S { p = p }).ToList();
    t0 = tAnt = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_passeio", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "pisadas: " + string.Join(", ", alvos.Select(s => s.p.name));
  }
  static int quadro;
  static void Tick() {
    if (SessionState.GetString("p04_passeio", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount;
    double agora = EditorApplication.timeSinceStartup; float dt = Mathf.Max(1e-4f, Time.deltaTime);
    foreach (var s in alvos) {
      var p = s.p; if (p == null || p.Animator == null) continue; var an = p.Animator;
      var coxa = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var pe = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.RightFoot) };
      if (coxa == null || pe[0] == null || pe[1] == null) continue;
      var pos = p.transform.position;
      if (!s.tem) { s.tem = true; s.pos = pos; s.coxa = coxa.localRotation; continue; }
      var dv = pos - s.pos; dv.y = 0; float v = dv.magnitude / dt; s.pos = pos;
      float giro = Quaternion.Angle(s.coxa, coxa.localRotation) / dt; s.coxa = coxa.localRotation;
      string clipe = p.Animacao ?? "-"; s.clipes[clipe] = s.clipes.TryGetValue(clipe, out var k) ? k + 1 : 1;
      if (v > 0.2f) { s.nAnd++; s.giroSoma += giro; if (giro < 8f) s.nAndParado++; }
      int apoio = pe[0].position.y <= pe[1].position.y ? 0 : 1;
      if (apoio != s.apoio) {
        if (s.apoio >= 0 && s.tApoio >= 0.12f && s.nV > 0 && s.vSoma / s.nV > 0.2f) { s.pisadas.Add(s.escorr); s.sinais.Add(s.escorrSin); }
        s.apoio = apoio; s.escorr = 0f; s.escorrSin = 0f; s.tApoio = 0f; s.vSoma = 0f; s.nV = 0; s.peAnt = pe[apoio].position;
      } else {
        var d = pe[apoio].position - s.peAnt; d.y = 0; s.escorr += d.magnitude; { var fw = p.transform.forward; fw.y = 0; s.escorrSin += Vector3.Dot(d, fw.normalized); }   // 25/11 (P04): + = pé de apoio vai junto com o corpo (pernas lentas); − = pé recua (pernas rápidas) s.peAnt = pe[apoio].position; s.tApoio += dt; s.vSoma += v; s.nV++;
      }
      var e = p.GetComponent<PipaVerse.EmpinarComoJogador>();
      if (e != null && s.amostras.Count < 400 && v > 0.2f) {
        var t = e.GetType(); float pernas = (float)t.GetField("pernas", BF).GetValue(e); var pf = t.GetField("peso", BF); float peso = pf != null ? (float)pf.GetValue(e) : -1f;
        var mov = p.GetComponent<PipaVerse.Demo.PersonagemMovel>(); var ag = mov != null ? mov.agente : null;
        s.amostras.Add($"{agora - t0:0.00} v={v:0.00} agVel={(ag != null && ag.enabled ? ag.velocity.magnitude : -1):0.00} clipe={clipe} andando={(mov != null && mov.Andando)} pernas={pernas:0.00} peso={peso:0.00} giro={giro:0}");
      }
    }
    if (agora - t0 < dur) return;
    EditorApplication.update -= Tick;
    var sb = new System.Text.StringBuilder(); int tot = 0, ruins = 0;
    foreach (var s in alvos) {
      var l = s.pisadas.OrderBy(x => x).ToList(); tot += l.Count; int r = l.Count(x => x > 0.02f); ruins += r;
      sb.AppendLine($"{s.p.name}: andando {s.nAnd} quadros (pernas paradas {s.nAndParado}, giro médio {(s.nAnd > 0 ? s.giroSoma / s.nAnd : 0):0} °/s) | pisadas {l.Count}, escorregar mediano {(l.Count > 0 ? l[l.Count / 2] * 100 : 0):0.0} cm (SINAL mediano {(s.sinais.Count > 0 ? s.sinais.OrderBy(x => x).ToList()[s.sinais.Count / 2] * 100 : 0):+0.0;-0.0} cm: + pernas lentas, − rápidas), máx {(l.Count > 0 ? l.Max() * 100 : 0):0.0} cm, > 2 cm: {r} | clipes {string.Join(",", s.clipes.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + ":" + x.Value))}");
    }
    sb.Insert(0, $"== PISADAS: {tot} pisadas andando, {ruins} com o pé de apoio escorregando > 2 cm\n");
    sb.AppendLine("-- amostras do empinador andando (v, velocidade do agente, clipe, pernas da pose, giro da coxa):");
    foreach (var s in alvos.Where(x => x.amostras.Count > 0).Take(4)) { sb.AppendLine("  # " + s.p.name); foreach (var x in s.amostras.Take(60)) sb.AppendLine("    " + x); }
    System.IO.File.WriteAllText(arq, sb.ToString());
  }
}
