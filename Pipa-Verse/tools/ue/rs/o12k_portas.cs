// o12k (15/11/2026): prova no Play das portas das casas da Vila (O12I) — @ARG@:
//   contar            -> portas do LugaresCidade: total, as das casas da Vila (json da malha), as outras perto das casas da Vila
//   npcs              -> moradores com agenda, distância ao jogador e à porta da Vila mais perto
//   ir X Z            -> jogador para (X, chão, Z)
//   forcar N          -> os N moradores ativos mais perto de uma porta livre da Vila vão para ela (atividade Casa, como a agenda faz)
//   seguir            -> estado dos que foram mandados (distância à porta, Descricao, escondido = entrou)
using UnityEngine; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Globalization;
public static class Script {
  const string CH = "o12k_portas_seguidos";
  static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@"; var a = arg.Split(' ');
    var lc = PipaVerse.LugaresCidade.Instancia;
    if (a[0] == "ir") {
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
      var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF);
      var r = mi.Invoke(j, new object[] { new Vector3(float.Parse(a[1], CultureInfo.InvariantCulture), float.NaN, float.Parse(a[2], CultureInfo.InvariantCulture)) });
      return "jogador em " + r;
    }
    if (lc == null) return "sem LugaresCidade";
    if (!lc.Pronto) return "LugaresCidade ainda não pronto";
    var vila = new List<PipaVerse.LugaresCidade.Lugar>(); var outras = new List<PipaVerse.LugaresCidade.Lugar>();
    foreach (var l in lc.lugares) if (l.tipo == PipaVerse.LugaresCidade.Tipo.Porta) { if (l.nome.StartsWith("CasaNova_VilaPraca_")) vila.Add(l); else outras.Add(l); }
    if (a[0] == "contar") {
      int perto = 0, pracaCasa1 = 0; var nomesPerto = new Dictionary<string, int>();
      foreach (var o in outras) {
        if (o.nome.Contains("Praca_Casa1")) pracaCasa1++;
        foreach (var v in vila) if ((o.pos - v.pos).sqrMagnitude < 25f * 25f) { perto++; nomesPerto[o.nome] = 1; break; }
      }
      var porMod = new Dictionary<string, int>();
      foreach (var v in vila) { string m = v.nome.Contains("Vila_Casa1") ? "Vila_Casa1" : v.nome.Contains("Vila_Casa2") ? "Vila_Casa2" : "Vila_Casa3"; porMod[m] = (porMod.TryGetValue(m, out var c) ? c : 0) + 1; }
      var sm = new StringBuilder(); foreach (var kv in porMod) sm.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
      var ex = new StringBuilder(); for (int i = 0; i < Mathf.Min(6, vila.Count); i++) ex.Append(vila[i].nome).Append(' ').Append(vila[i].pos.ToString("F1")).Append("; ");
      var exo = new StringBuilder(); int k2 = 0; foreach (var kv in nomesPerto) { if (k2++ >= 8) break; exo.Append(kv.Key).Append("; "); }
      int totP = vila.Count + outras.Count;
      return $"portas no total {totP} | casas da Vila (json pela malha): {vila.Count} lugares, passaram {PipaVerse.LugaresCidade.PortasModeloAchadas} de {PipaVerse.LugaresCidade.PortasModeloTotal} ({sm}) | " +
             $"outras portas a até 25 m das casas da Vila: {perto} ({exo}) | com 'Praca_Casa1' no nome: {pracaCasa1} | exemplos: {ex}";
    }
    var agendas = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None);
    var jog = PipaVerse.Jogador.Atual; Vector3 pj = jog != null ? jog.transform.position : Vector3.zero;
    if (a[0] == "npcs") {
      var sb = new StringBuilder($"jogador {pj:F0}; agendas {agendas.Length}; portas Vila {vila.Count}\n");
      var lista = new List<(float d, string s)>();
      foreach (var ag in agendas) {
        if (!ag.isActiveAndEnabled) continue; var p = ag.transform.position; float dv = float.MaxValue; string pv = "";
        foreach (var v in vila) { float d = (v.pos - p).magnitude; if (d < dv) { dv = d; pv = v.nome; } }
        lista.Add(((p - pj).magnitude, $"{ag.name} p={p:F0} dJog={(p - pj).magnitude:F0} portaVila={dv:F0} m ({pv}) | {ag.Descricao}"));
      }
      lista.Sort((x, y) => x.d.CompareTo(y.d)); for (int i = 0; i < Mathf.Min(25, lista.Count); i++) sb.Append(lista[i].s).Append('\n');
      return sb.ToString();
    }
    if (a[0] == "forcar") {
      int n = int.Parse(a[1]); var t = typeof(PipaVerse.AgendaNpc);
      var fLugar = t.GetField("lugar", BF); var fFase = t.GetField("fase", BF); var fAtv = t.GetField("atv", BF); var fTFase = t.GetField("tFase", BF);
      var fNav = t.GetField("nav", BF); var mLib = t.GetMethod("Liberar", BF); var fGes = t.GetField("gestos", BF);
      var cand = new List<(float d, PipaVerse.AgendaNpc ag, PipaVerse.LugaresCidade.Lugar l)>();
      foreach (var ag in agendas) {
        if (!ag.isActiveAndEnabled) continue; var nav = fNav.GetValue(ag) as PipaVerse.NavegacaoNpc; if (nav == null || !nav.Ativa) continue;
        if (ag.Escondido) continue; var p = ag.transform.position; if ((p - pj).magnitude > 120f) continue;
        PipaVerse.LugaresCidade.Lugar mel = null; float dm = float.MaxValue;
        foreach (var v in vila) { if (!v.Livre) continue; float d = (v.pos - p).magnitude; if (d > 4f && d < dm) { dm = d; mel = v; } }
        if (mel != null && dm < 140f) cand.Add((dm, ag, mel));
      }
      cand.Sort((x, y) => x.d.CompareTo(y.d));
      var seg = System.AppDomain.CurrentDomain.GetData(CH) as List<object[]> ?? new List<object[]>();
      var sb = new StringBuilder(); int feitos = 0; var usadas = new HashSet<PipaVerse.LugaresCidade.Lugar>();
      foreach (var c in cand) {
        if (feitos >= n) break; if (usadas.Contains(c.l)) continue; usadas.Add(c.l);
        mLib.Invoke(c.ag, null); (fGes.GetValue(c.ag) as PipaVerse.GestosNpc)?.Parar();
        fLugar.SetValue(c.ag, c.l); c.l.ocupado++;
        fAtv.SetValue(c.ag, System.Enum.ToObject(fAtv.FieldType, 4));     // Atividade.Casa
        fFase.SetValue(c.ag, System.Enum.ToObject(fFase.FieldType, 1));   // Fase.Indo
        fTFase.SetValue(c.ag, 0f);
        var nav = fNav.GetValue(c.ag) as PipaVerse.NavegacaoNpc; nav.IrPara(c.l.chegada);
        seg.Add(new object[] { c.ag, c.l, Time.time, c.ag.transform.position });
        sb.Append($"{c.ag.name} -> {c.l.nome} a {c.d:F1} m (porta {c.l.pos:F1}, olhar {c.l.olhar:F2}); ");
        feitos++;
      }
      System.AppDomain.CurrentDomain.SetData(CH, seg);
      return $"mandados {feitos} (candidatos {cand.Count}): {sb}";
    }
    if (a[0] == "seguir") {
      var seg = System.AppDomain.CurrentDomain.GetData(CH) as List<object[]>; if (seg == null) return "ninguém mandado";
      var sb = new StringBuilder(); int entraram = 0;
      foreach (var s in seg) {
        var ag = s[0] as PipaVerse.AgendaNpc; var l = (PipaVerse.LugaresCidade.Lugar)s[1]; float t0 = (float)s[2];
        if (ag == null) { sb.Append("(sumiu da cena); "); continue; }
        var p = ag.transform.position; bool esc = ag.Escondido; if (esc) entraram++;
        int rOn = 0; foreach (var r in ag.GetComponentsInChildren<Renderer>()) if (r.enabled) rOn++;
        sb.Append($"\n{ag.name}: {ag.Descricao} | dist porta {(new Vector3(p.x, 0, p.z) - new Vector3(l.pos.x, 0, l.pos.z)).magnitude:F2} m | escondido={esc} renderers ligados={rOn} | {Time.time - t0:F0} s | p={p:F1}");
      }
      return $"entraram {entraram} de {seg.Count}: {sb}";
    }
    return "arg? " + arg;
  }
}
