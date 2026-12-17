// 11/11/2026 (pipa-verse-db): só para TESTE em Play (sem gravar): o save do Eduardo está no Cap. 1 (cachorro com o mandado) →
// fecha o diálogo, tira a missão/Prólogo e põe a Missao em Livre, para os testes do réu e da perseguição rodarem no mundo livre.
using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
    string antes = $"emPrologo={Get(j, "emPrologo")} EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} EmCena={PipaVerse.Historia.MotorHistoria.EmCena}";
    var dlg = Get(j, "dialogo") as PipaVerse.Demo.Dialogo; bool tinha = dlg != null && dlg.Ativo; if (tinha) dlg.Cancelar();
    Set(j, "emPrologo", false);
    typeof(PipaVerse.Historia.MotorHistoria).GetField("emMissao", F)?.SetValue(null, false);
    PipaVerse.Historia.MotorHistoria.EmCena = false;
    var mis = Get(j, "missao") as PipaVerse.Demo.Missao;
    if (mis != null && mis.fase != PipaVerse.Demo.Missao.Fase.Livre) mis.IniciarLivre();
    return $"antes {antes} dialogo={tinha} | depois livre={j.MundoLivrePerseguicao} caes={j.MundoLivreParaCaes} fase={(mis != null ? mis.fase.ToString() : "null")}";
  }
}
