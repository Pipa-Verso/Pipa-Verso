// 19/10/2026: teste do jogo sem a missão da demo (Cap. 1 e Cap. 2 pelos marcadores do mapa), em Play. ARG:
//  pergunta     — Prólogo feito, nada do Cap. 1, sem resposta ao Digo: jogador na entrada e a pergunta do fim do Prólogo
//  avancar      — passa a fala do diálogo
//  escolher N   — responde a pergunta do diálogo (1 = "Bora, me mostra", 2 = "Vou explorar sozinho")
//  cap1feito    — Capítulo 1 inteiro dado como feito, sem missão em andamento (marcador do Cap. 2)
//  pisar ID     — põe o jogador em cima do marcador ID (m1.1, m2.1…)
//  estado       — fase do mundo, campanha, diálogo, marcadores ativos, empinadores e o "chamar o Digo" antigo
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var e = (PipaVerse.Demo.EstadoDemo)G(j, "estado"); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var dlg = (PipaVerse.Demo.Dialogo)G(j, "dialogo"); var mi = (PipaVerse.Demo.Missao)G(j, "missao");
    var c = e.campanha;
    if (ARG == "pergunta") {
      c.prologoConcluido = true; c.missao = ""; c.passo = 0; c.capitulo = ""; c.missoesConcluidas.Clear(); c.capitulosConcluidos.Clear();
      e.introConcluida = false; e.Salvar();
      typeof(PipaVerse.Jogo).GetMethod("EntrarNoJogo", F).Invoke(j, null);
      var menu = (Component)G(j, "menu"); menu.SendMessage("Mostrar", false, SendMessageOptions.DontRequireReceiver);
      typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true);
      var tc0 = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); if (tc0 && tc0.Aberta) ((Component)G(tc0, "raiz")).gameObject.SetActive(false);
      jog.Teleportar((Vector3)G(j, "spawn"));
      mi.PerguntarTutorialAposPrologo();
      return "pergunta feita"; }
    if (ARG == "avancar") { if (!dlg.Ativo) return "sem diálogo"; typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F).Invoke(dlg, null); return "avançou"; }
    if (ARG.StartsWith("escolher ")) { typeof(PipaVerse.Demo.Dialogo).GetMethod("Escolher", F).Invoke(dlg, new object[] { int.Parse(ARG.Substring(9)) }); return "escolheu " + ARG.Substring(9); }
    if (ARG == "cap1feito") { c.missao = ""; c.passo = 0; foreach (var m in new[] { "1.1", "1.2", "1.3", "1.4", "1.5", "1.R" }) if (!c.missoesConcluidas.Contains(m)) c.missoesConcluidas.Add(m);
      if (!c.capitulosConcluidos.Contains("cap01")) c.capitulosConcluidos.Add("cap01"); e.introConcluida = true; e.Salvar(); return "cap01 feito"; }
    // corte: o que a Missao chama quando a linha do jogador corta uma pipa (aoJogadorCortar = Jogo.RecompensaCorte)
    if (ARG == "corte") { int antes = e.reeloCoins; mi.aoJogadorCortar?.Invoke();
      var arq = System.IO.Path.Combine(Application.persistentDataPath, "save", "jogador.json"); var txt = System.IO.File.ReadAllText(arq);
      var m0 = System.Text.RegularExpressions.Regex.Match(txt, @"""reeloCoins""\s*:\s*(\d+)");
      return $"coins {antes} -> {e.reeloCoins}; no save: {m0.Groups[1].Value}; ligado={(mi.aoJogadorCortar != null)}"; }
    var lista = (System.Collections.IList)G(j, "marcadoresMissao");
    if (ARG.StartsWith("pisar ")) { foreach (var m in lista) if ((string)G(m, "id") == ARG.Substring(6)) { var p = (Vector3)G(m, "pos"); jog.Teleportar(p + Vector3.up * 0.05f); return "jogador no marcador " + p; } return "marcador não achado"; }
    var ativos = string.Join(",", lista.Cast<object>().Where(m => (bool)G(m, "ativo")).Select(m => (string)G(m, "id")));
    int empinadores = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Empinador_"));
    bool chamarAntigo = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).Any(i => i.name.StartsWith("cap0"));
    return $"fase={mi.fase} intro={e.introConcluida} cap={c.capitulo} missao='{c.missao}' passo={c.passo} emMissao={PipaVerse.Historia.MotorHistoria.EmMissao} dialogo={dlg.Ativo} marcadores=[{ativos}] empinadores={empinadores} chamarAntigo={chamarAntigo} pos={jog.Posicao.ToString("0.0")}";
  }
}
