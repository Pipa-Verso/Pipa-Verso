using System.IO; using UnityEngine; using PipaVerse.Demo; using PipaVerse.Historia;
public static class Script { public static string Run() {
  var orig = Persistencia.Atual; var pasta = Path.Combine(Path.GetTempPath(), "pv_teste_save"); if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
  Persistencia.Atual = new ArmazenamentoLocal(pasta); var s = "";
  try {
    // migração: save antigo da demo no formato v1
    string v1 = "{\"nome\":\"Teste\",\"introConcluida\":true,\"reloCoin\":777,\"reloSafira\":9,\"itens\":[\"pipa_branca\"]}";
    Persistencia.Atual.Gravar("jogador", v1);
    var e = EstadoDemo.Carregar();
    s += $"migr coins={e.reeloCoins} rubis={e.reeloRubis} tut={e.campanha.tutorialBasico} v={e.versao}; ";
    bool a = Carteira.Aplicar(e, "historia:x", 100, 0), b = Carteira.Aplicar(e, "historia:x", 100, 0);
    s += $"premio 1a={a} 2a={b} coins={e.reeloCoins}; ";
    bool c = Carteira.Pagar(e, 5000); s += $"pagar sem saldo={c}; ";
    e.campanha.Gravar("cap7_oferta", "contou"); e.campanha.Gravar("cap7_oferta", "recusou"); e.Salvar();
    var e2 = EstadoDemo.Carregar(); s += $"recarga coins={e2.reeloCoins} escolha={e2.campanha.Escolha("cap7_oferta")} n={e2.campanha.escolhas.Count} arquivo={File.Exists(Path.Combine(pasta,"jogador.json"))}";
  } finally { Persistencia.Atual = orig; }
  return s; } }
