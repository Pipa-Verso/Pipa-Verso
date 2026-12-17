// 16/10/2026: teste das regras da bicicletaria (Bíblia Mestra P1) num estado de teste — não toca no save nem no jogo
using PipaVerse.Demo; using System.Linq;
public static class Script { public static string Run() {
  var r = ""; int falhas = 0;
  void C(bool ok, string nome) { if (!ok) { falhas++; r += "FALHA " + nome + " | "; } }
  var b = new EstadoBike();
  C(Bike.Catalogo.Count == 31, "31 manobras");
  C(Bike.Catalogo.Count(m => m.categoria == "basica") == 10 && Bike.Catalogo.Count(m => m.categoria == "avancada") == 10 && Bike.Catalogo.Count(m => m.categoria == "lendaria") == 10, "10 por categoria");
  C(Bike.Tem(b, "wheelie") && Bike.Equipada(b, "wheelie"), "empinar grátis e equipado");
  C(b.equipadas.Count == 4, "4 vagas");
  int coins = 5000, rubis = 3000;
  // avançada/lendária bloqueadas antes das 10 básicas
  C(!Bike.PodeComprar(b, Bike.De("hop_360"), coins, rubis, out _), "avançada bloqueada");
  C(!Bike.PodeComprar(b, Bike.De("backflip"), coins, rubis, out _), "lendária bloqueada");
  C(!Bike.PodeComprar(b, Bike.De("wheelie"), coins, rubis, out _), "empinar não se compra");
  foreach (var m in Bike.Catalogo.Where(m => m.categoria == "basica").ToList()) C(Bike.Comprar(b, m, ref coins, ref rubis, out _), "comprar " + m.id);
  C(coins == 5000 - 3000, "10 básicas = 3000");
  C(Bike.AvancadasLiberadas(b), "libera avançadas+lendárias juntas");
  C(!Bike.PodeComprar(b, Bike.De("manual"), coins, rubis, out _), "não recompra");
  // só 4 vagas: as 3 primeiras compras ocuparam as livres, a 4ª em diante fica na coleção
  C(b.equipadas.Count(x => x != "") == 4 && Bike.Equipada(b, "wheelie"), "vagas cheias com empinar");
  C(b.colecao.Count == 11, "coleção 11");
  // lendárias: 100, 120, 140… (contagem pela coleção, escolha livre)
  int r0 = rubis; Bike.Comprar(b, Bike.De("decade"), ref coins, ref rubis, out _); C(r0 - rubis == 100, "1ª lendária 100");
  r0 = rubis; Bike.Comprar(b, Bike.De("backflip"), ref coins, ref rubis, out _); C(r0 - rubis == 120, "2ª lendária 120");
  int total = 220; foreach (var m in Bike.Catalogo.Where(m => m.categoria == "lendaria" && !Bike.Tem(b, m.id)).ToList()) { r0 = rubis; Bike.Comprar(b, m, ref coins, ref rubis, out _); total += r0 - rubis; }
  C(total == 1900, "10 lendárias = 1900 (" + total + ")");
  int c0 = coins; Bike.Comprar(b, Bike.De("tabletop"), ref coins, ref rubis, out _); C(c0 - coins == 600, "avançada 600");
  // trocar vaga é grátis e não apaga a anterior
  c0 = coins; var antes = b.equipadas[3];
  C(Bike.Equipar(b, "backflip", 3, out _), "equipar vaga 4"); C(coins == c0 && b.equipadas[3] == "backflip" && Bike.Tem(b, antes), "troca grátis, anterior na coleção");
  C(Bike.Equipar(b, "backflip", 0, out _) && b.equipadas[3] == "" && b.equipadas[0] == "backflip", "mudar de vaga não duplica");
  C(!Bike.Equipar(b, "hop_360", 1, out _), "não equipa sem comprar");
  // tirar o empinar desliga o empinar
  int ve = b.equipadas.IndexOf("wheelie"); if (ve < 0) Bike.Equipar(b, "wheelie", 1, out _);
  Bike.Desequipar(b, "wheelie", out _); C(!Bike.Equipada(b, "wheelie") && Bike.Tem(b, "wheelie"), "empinar fora da vaga");
  // serviços visuais: cobra cada alteração, voltar paga de novo, mesma cor não cobra
  int cv = 200;
  C(Bike.Servico(b, "quadro", "preto", ref cv, out _) && cv == 150, "quadro 50");
  C(Bike.Servico(b, "quadro", "azul", ref cv, out _) && cv == 100, "voltar paga de novo");
  C(!Bike.Servico(b, "quadro", "azul", ref cv, out _) && cv == 100, "mesma cor não cobra");
  C(Bike.Servico(b, "pneu", "branco", ref cv, out _) && cv == 50, "pneus 50");
  C(Bike.Servico(b, "adesivo", "x", ref cv, out _) == false && cv == 50, "adesivo 100 sem saldo");
  // save: o estado da bike vai e volta pelo JsonUtility
  var est = new EstadoDemo(); est.bike = b; var js = UnityEngine.JsonUtility.ToJson(est); var volta = UnityEngine.JsonUtility.FromJson<EstadoDemo>(js);
  C(volta.bike.colecao.Count == b.colecao.Count && volta.bike.corPneu == "branco" && volta.bike.lendariasCompradas == 10, "save ida e volta");
  var velho = UnityEngine.JsonUtility.FromJson<EstadoDemo>("{\"nome\":\"x\"}"); C(velho.bike != null && Bike.Equipada(velho.bike, "wheelie"), "save antigo ganha bike");
  return falhas == 0 ? "TUDO OK (" + Bike.Catalogo.Count + " manobras)" : r;
} }
