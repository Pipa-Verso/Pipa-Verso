using UnityEngine;
// 19/10/2026: confere a carteira de um jogo novo (EstadoDemo.Novo e Resetar) sem ler nem gravar o save do Eduardo.
public static class Script {
  public static string Run() {
    var n = PipaVerse.Demo.EstadoDemo.Novo();
    var r = new PipaVerse.Demo.EstadoDemo(); r.reeloCoins = 7; r.reeloRubis = 1; r.Resetar();
    return $"Novo: {n.reeloCoins} RC / {n.reeloRubis} Rubis | Resetar: {r.reeloCoins} RC / {r.reeloRubis} Rubis";
  }
}
