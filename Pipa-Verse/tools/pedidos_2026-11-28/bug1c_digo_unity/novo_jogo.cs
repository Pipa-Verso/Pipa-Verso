// BUG1C (2º): Novo Jogo pelo menu da Abertura = o mesmo que clicar em "Começar" (TelaAbertura.PercursoComecar), sem gravar no disco
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; PipaVerse.Demo.TelaAbertura.PercursoComecar(); return "Começar pedido na cena " + cena; } }
