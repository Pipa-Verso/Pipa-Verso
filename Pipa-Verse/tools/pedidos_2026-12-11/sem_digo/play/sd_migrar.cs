// 11/12/2026: carrega o save real SEM gravar (EstadoDemo.SemGravar) e mostra o estado depois de TirarMissoesDoDigo; + jogo novo (Novo)
using PipaVerse; using PipaVerse.Demo;
public static class Script {
  static string D(EstadoDemo e) {
    var c = e.campanha; var r = e.rodaVila;
    return $"nome={e.nome} intro={e.introConcluida} prologo={c.prologoConcluido} tutBasico={c.tutorialBasico} cap='{c.capitulo}' missao='{c.missao}' passo={c.passo} | roda: iniciado={r?.iniciado} tutFeito={r?.tutorialFeito} tutOpc={r?.tutorialOpcional} etapa={r?.etapa} coins={e.reeloCoins}";
  }
  public static string Run() {
    EstadoDemo.SemGravar = true;
    try {
      var e = EstadoDemo.Carregar();
      var n = EstadoDemo.Novo();
      return $"semCampanha={ModoJogo.SemCampanhaDigo} || SAVE: {D(e)} || NOVO: {D(n)}";
    } finally { EstadoDemo.SemGravar = false; }
  }
}
