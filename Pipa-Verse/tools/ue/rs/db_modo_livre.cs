// 11/11/2026 (pipa-verse-db): só para TESTE em Play (sem gravar): fecha o diálogo e põe a Missao em Livre, para os testes rodarem
// no mundo livre. 12/12/2026 (T7): o Modo História (Prólogo, MotorHistoria) foi APAGADO; a trava de cena agora é Jogo.EmCena.
using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    string antes = $"EmCena={Jogo.EmCena}";
    var dlg = Get(j, "dialogo") as PipaVerse.Demo.Dialogo; bool tinha = dlg != null && dlg.Ativo; if (tinha) dlg.Cancelar();
    Jogo.EmCena = false;
    var mis = Get(j, "missao") as PipaVerse.Demo.Missao;
    if (mis != null && mis.fase != PipaVerse.Demo.Missao.Fase.Livre) mis.IniciarLivre();
    return $"antes {antes} dialogo={tinha} | depois livre={j.MundoLivrePerseguicao} caes={j.MundoLivreParaCaes} fase={(mis != null ? mis.fase.ToString() : "null")}";
  }
}
