// 31/10/2026 — TESTE EM PLAY (só quando liberarem o Play; seguir as regras de tools/AGENTES_REGRAS_20-10.md: trava, cópia do save,
// sem_gravar.cs, play_on.cs, fundo_on.cs). Abre a Reelo Wear e o guarda-roupa nas abas Masculino/Feminino, conta os cartões e
// tira foto do que a câmera do JOGO já mostra (ScreenCapture, 1280 px; nada de câmera temporária nem RenderTexture — LEI).
// Fases pelo ARG (sed @ARG@), uma por chamada, com ~2 s entre elas (a foto sai no fim do quadro):
//   "loja"          abre a Reelo Wear (aba do corpo do jogador) e fotografa;   "loja masc" / "loja fem"  troca a aba e fotografa
//   "guarda"        abre o guarda-roupa (criação, só a aba Roupas, como no prólogo); "guarda masc" / "guarda fem"
//   "fechar"        fecha tudo SEM confirmar nada (a ficha do jogador não muda).
// Fotos: tools/roupas/unity/fotos_play/abas_<fase>.png
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string Fotos = "D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/fotos_play/";
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "este teste é só para o Play (nada feito)";
    var arg = "@ARG@".Trim().Split(' ');
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jogo == null) return "sem Jogo na cena";
    var inv = (PipaVerse.Demo.Inventario)typeof(PipaVerse.Jogo).GetField("inventario", P).GetValue(jogo);
    var cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    Directory.CreateDirectory(Fotos);
    string r;
    switch (arg[0]) {
      case "loja": {
        if (arg.Length == 1) inv.Abrir("roupas");
        else { typeof(PipaVerse.Demo.Inventario).GetField("aba", P).SetValue(inv, arg[1]); typeof(PipaVerse.Demo.Inventario).GetMethod("Redesenhar", P).Invoke(inv, null); }
        var aba = (string)typeof(PipaVerse.Demo.Inventario).GetField("aba", P).GetValue(inv);
        var linhas = (System.Collections.IList)typeof(PipaVerse.Demo.Inventario).GetField("linhas", P).GetValue(inv);
        r = $"loja aberta={inv.Aberto} aba={aba} cartões={linhas.Count}";
        break;
      }
      case "guarda": {
        if (arg.Length == 1) cri.MostrarEtapa("O guarda-roupa", "Fechar teste", true, () => { });
        else typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("MudarPublico", P).Invoke(cri, new object[] { arg[1] == "masc" });
        var masc = (bool)typeof(PipaVerse.Demo.CriacaoGenies).GetProperty("AbaMasculina", P).GetValue(cri);
        var subs = (System.Collections.IDictionary)typeof(PipaVerse.Demo.CriacaoGenies).GetField("botoesSub", P).GetValue(cri);
        var grade = (RectTransform)typeof(PipaVerse.Demo.CriacaoGenies).GetField("grade", P).GetValue(cri);
        r = $"guarda-roupa aberto={cri.Aberto} aba={(masc ? "Masculino" : "Feminino")} categorias={string.Join(",", subs.Keys.Cast<string>())} células(quadro anterior)={grade.childCount}";
        break;
      }
      case "fechar":
        if (inv.Aberto) inv.Fechar();
        // na etapa do guarda-roupa, "Confirmar" só fecha e devolve as abas (não grava ficha); fora dela, só esconde
        if (cri.Aberto) { if ((bool)typeof(PipaVerse.Demo.CriacaoGenies).GetField("modoEtapa", P).GetValue(cri)) typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("Confirmar", P).Invoke(cri, null); else cri.Mostrar(false); }
        return "fechado";
      default: return "ARG? loja [masc|fem] | guarda [masc|fem] | fechar";
    }
    var nome = Fotos + "abas_" + string.Join("_", arg) + ".png";
    ScreenCapture.CaptureScreenshot(nome);
    return r + " | foto (fim do quadro): " + nome;
  }
}
