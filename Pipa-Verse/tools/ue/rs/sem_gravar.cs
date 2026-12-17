// 20/10/2026: liga a trava "não gravar" do save (testes no Play não mexem no save do Eduardo). Rodar ANTES do play_on.cs:
// a trava do editor (SessionState, 40 min) sobrevive ao recarregar do domínio; com_gravar.cs desliga.
public static class Script { public static string Run() {
  UnityEditor.SessionState.SetString("PV_SemGravarAte", System.DateTime.UtcNow.AddMinutes(40).Ticks.ToString());
  PipaVerse.Demo.EstadoDemo.SemGravar = true; return "sem gravar (40 min)"; } }
