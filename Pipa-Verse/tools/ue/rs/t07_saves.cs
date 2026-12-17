// 12/12/2026 (T7): carrega cada save de teste (tools/pedidos_2026-12-12b/t7_sem_digo/saves_teste) pelo EstadoDemo.Carregar de verdade,
// SEM gravar (SemGravar), e mostra o que sobrou: M01 liberada, físico, moedas, itens e se o JSON novo ainda tem campo de campanha.
// O save do jogador é copiado antes e devolvido depois pelo bash (com cmp). Fora do Play.
using System.IO; using UnityEngine;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play: nao";
  var pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/saves_teste";
  var save = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json";
  PipaVerse.Demo.EstadoDemo.SemGravar = true; var r = "";
  foreach (var f in Directory.GetFiles(pasta, "*.json")) {
    File.Copy(f, save, true);
    try {
      var e = PipaVerse.Demo.EstadoDemo.Carregar();
      var js = JsonUtility.ToJson(e);
      r += $"{Path.GetFileNameWithoutExtension(f)}: nome={e.nome} coins={e.reeloCoins} itens={e.itens.Count} fisico={e.fisicoEscolhido} rodaVila.etapa={e.rodaVila?.etapa} emAndamento={e.rodaVila?.emAndamento} campoCampanha={js.Contains("\"campanha\"")} intro={js.Contains("introConcluida")} | ";
    } catch (System.Exception ex) { r += $"{Path.GetFileName(f)}: ERRO {ex.Message} | "; }
  }
  return r; } }
