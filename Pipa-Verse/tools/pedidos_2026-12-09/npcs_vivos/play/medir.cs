// 09/12/2026: NPCs vivos — mede no Play (nada grava): A) Praça do Vento como antes (cérebro desligado) 30 s; B) com o cérebro 60 s;
// C) pipa do jogador no ar perto da praça (piloto de teste segurando o lugar dela) 60 s; D) Pracinha da Vila com o cérebro 50 s.
// Grava medir.txt.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections.Generic; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/npcs_vivos/play/medir.txt";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o?.GetType().GetField(n, F)?.GetValue(o);
  static Missao mis; static Jogador jog; static Vento vt; static EditorApplication.CallbackFunction cb;
  static int fase; static double t0; static float somaVel; static int nVel; static Dictionary<Pipa, Vector2> faixa = new Dictionary<Pipa, Vector2>();
  static Dictionary<Pipa, EstadoPipa> antes = new Dictionary<Pipa, EstadoPipa>(); static int cortesNpc, cortesJog, maxJog, maxDuelo, amostras, somaJog, somaDuelo, contatoJog;
  static int[] feitas0 = new int[5]; static int at0, atj0, co0, fu0, rej0, enr0;
  static readonly float[] DUR = { 30f, 60f, 60f, 50f };
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static List<object> Lista() => ((System.Collections.IEnumerable)G(mis, "praca_")).Cast<object>().ToList();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true; mis = Object.FindFirstObjectByType<Missao>(); jog = mis.jogador; vt = mis.vento;
    var l = Lista();
    var g0 = l.Where(e => (int)G(e, "grupo") == 0).ToList();
    var centro = new Vector3(775f, 0.4f, 36f);
    System.IO.File.WriteAllText(ARQ, $"Praça do Vento: {g0.Count} crianças; distância ao centro: máx {g0.Max(e => Vector3.Distance(((Vector3)G(e, "posto")), centro)):0} m; lado×vento ocupados: {g0.Min(e => ((Vector3)G(e, "posto")).x):0}..{g0.Max(e => ((Vector3)G(e, "posto")).x):0} x, {g0.Min(e => ((Vector3)G(e, "posto")).z):0}..{g0.Max(e => ((Vector3)G(e, "posto")).z):0} z | jogador {jog.transform.position}\n");
    // vizinho mais perto de cada criança da praça (grupinhos)
    var postos = g0.Select(e => (Vector3)G(e, "posto")).ToList();
    var viz = postos.Select(p => postos.Where(q => q != p).Select(q => Vector3.Distance(p, q)).DefaultIfEmpty(0).Min()).OrderBy(x => x).ToList();
    Log($"vizinho mais perto (m): mín {viz.First():0.0} mediana {viz[viz.Count / 2]:0.0} máx {viz.Last():0.0}");
    { var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(743f, 0.54f, 14f); cc.enabled = true; }
    fase = 0; Comecar(); t0 += 20.0; /* 20 s para o setor da praça carregar */ if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "instalado";
  }
  static void Comecar() {
    CerebroEmpinador.Ligado = fase != 0; t0 = EditorApplication.timeSinceStartup; somaVel = 0; nVel = 0; faixa.Clear(); antes.Clear(); cortesNpc = cortesJog = maxJog = maxDuelo = amostras = somaJog = somaDuelo = contatoJog = 0;
    feitas0 = new int[5]; at0 = atj0 = co0 = fu0 = rej0 = 0; enr0 = 0;
    foreach (var c in CerebroEmpinador.PorPipa.Values) { for (int i = 0; i < 5; i++) feitas0[i] += c.Feitas[i]; at0 += c.Ataques; atj0 += c.AtaquesJogador; co0 += c.Contras; fu0 += c.Fugas; rej0 += c.Rejeitadas; }
    foreach (var e in Lista()) enr0 += ((Rival)G(e, "bot")).Enroscos;
    if (fase == 2) { var p = mis.pipaJogador; Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true; if (!p.Active) p.Lancar(jog.PosicaoMao()); }
    if (fase == 3) {
      Jogo.PilotoTeste = false; var p = mis.pipaJogador; if (p.Active) p.Guardar();
      var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(-26f, 6f, -26f) + Vector3.up * 2f; cc.enabled = true;
      t0 += 20.0;   // 20 s para o setor da Vila carregar e as pipas subirem antes de medir
    }
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (t < 0) return;
    int g = fase == 3 ? 1 : 0; var olho = jog.transform.position; var pj = mis.pipaJogador;
    var W = vt.DirecaoBase(); var L = Vector3.Cross(Vector3.up, W).normalized;
    int nj = 0, nd = 0;
    foreach (var e in Lista()) {
      if ((int)G(e, "grupo") != g) continue; var k = (Pipa)G(e, "kite");
      if (!antes.TryGetValue(k, out var st)) st = k.state;
      if (st == EstadoPipa.Voando && k.state == EstadoPipa.Cortada) cortesNpc++;
      antes[k] = k.state;
      if (k.state != EstadoPipa.Voando || (k.position - olho).magnitude > 120f) continue;
      somaVel += k.velocity.magnitude; nVel++;
      float x = Vector3.Dot(k.position, L), y = k.position.y; // faixa lateral e vertical
      if (!faixa.TryGetValue(k, out var f)) f = new Vector2(1e9f, -1e9f); faixa[k] = new Vector2(Mathf.Min(f.x, x), Mathf.Max(f.y, x));
      var c = (CerebroEmpinador)G(e, "cerebro");
      if (c != null && c.modo == CerebroEmpinador.Modo.Atacando) { if (c.alvo == pj) nj++; else nd++; }
    }
    if (pj != null && mis.EmContato(pj)) contatoJog++;
    amostras++; somaJog += nj; somaDuelo += nd; maxJog = Mathf.Max(maxJog, nj); maxDuelo = Mathf.Max(maxDuelo, nd);
    if (pj != null && fase == 2 && pj.state == EstadoPipa.Cortada && !antes.ContainsKey(pj)) { cortesJog++; antes[pj] = pj.state; }
    if (t < DUR[fase]) return;
    int[] fe = new int[5]; int at = 0, atj = 0, co = 0, fu = 0, rej = 0, enr = 0;
    foreach (var c in CerebroEmpinador.PorPipa.Values) { for (int i = 0; i < 5; i++) fe[i] += c.Feitas[i]; at += c.Ataques; atj += c.AtaquesJogador; co += c.Contras; fu += c.Fugas; rej += c.Rejeitadas; }
    foreach (var e in Lista()) enr += ((Rival)G(e, "bot")).Enroscos;
    string nome = new[] { "A) Praça do Vento — COMO ERA (cérebro desligado)", "B) Praça do Vento — COM O CÉREBRO", "C) Praça do Vento — pipa do JOGADOR no ar", "D) Pracinha da Vila — COM O CÉREBRO" }[fase];
    var faixas = faixa.Values.Select(v => v.y - v.x).OrderBy(v => v).ToList();
    Log($"{nome} ({DUR[fase]:0} s): pipas medidas {faixa.Count} | velocidade média da pipa {(nVel > 0 ? somaVel / nVel : 0):0.0} m/s | faixa lateral por pipa: mediana {(faixas.Count > 0 ? faixas[faixas.Count / 2] : 0):0.0} m, máx {(faixas.Count > 0 ? faixas.Last() : 0):0.0} m"
      + $" | manobras varrida {fe[1] - feitas0[1]} embicada {fe[2] - feitas0[2]} giro {fe[3] - feitas0[3]} subida {fe[4] - feitas0[4]} segurar {fe[0] - feitas0[0]} (recusadas por fio/prédio {rej - rej0})"
      + $" | ataques {at - at0} (à pipa do jogador {atj - atj0}), contra-ataques {co - co0}, fugas {fu - fu0} | disputas entre crianças ao mesmo tempo: média {(amostras > 0 ? (float)somaDuelo / amostras : 0):0.0} máx {maxDuelo}"
      + $" | atacando o jogador ao mesmo tempo: média {(amostras > 0 ? (float)somaJog / amostras : 0):0.0} máx {maxJog}, quadros com a linha do jogador cruzada {contatoJog}, jogador cortado {cortesJog}"
      + $" | pipas de criança cortadas {cortesNpc} | enroscos no fio {enr - enr0}");
    fase++;
    if (fase >= 3) { Jogo.PilotoTeste = false; CerebroEmpinador.Ligado = true; Log("FIM"); EditorApplication.update -= cb; return; }
    Comecar();
  }
}
