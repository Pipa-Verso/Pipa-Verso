// 20/10/2026: desliga a trava de teste do save (fim do teste, antes de o Eduardo jogar)
public static class Script { public static string Run() {
  UnityEditor.SessionState.EraseString("PV_SemGravarAte"); PipaVerse.Demo.EstadoDemo.SemGravar = false; return "gravando normal"; } }
