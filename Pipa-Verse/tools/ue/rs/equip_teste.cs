// 16/10/2026: teste das regras de equipamento (Bíblia Mestra) num estado de teste — não toca no save nem no jogo
using PipaVerse.Demo; using System.Linq;
public static class Script { public static string Run() {
  var r = ""; int falhas = 0;
  void C(bool ok, string nome) { if (!ok) { falhas++; r += "FALHA " + nome + " | "; } }
  var e = new EstadoEquipamento(); Equip.Inicial(e);
  C(Equip.PodeEmpinar(e, out _), "inicial empina");
  C(Equip.LinhaNoCarretel(e, Equip.CarretelEquipado(e)).metros == 50, "linha 50 m");
  C(Equip.ComponentesDe(e, Equip.PipaEquipada(e)).Count == 5, "5 peças");
  // desgaste 10% e limite de 30 m
  Equip.DesgastarLinhaFimBatalha(e); C(System.Math.Abs(Equip.LinhaNoCarretel(e, Equip.CarretelEquipado(e)).metros - 45f) < 0.01f, "desgaste 45");
  var l = Equip.LinhaNoCarretel(e, Equip.CarretelEquipado(e)); l.metros = 30f; C(!Equip.PodeEmpinar(e, out _), "30 m não empina");
  Equip.CompletarLinha(l); C(l.metros == 50f, "completar 50");
  C(Equip.PrecoCompletarCoins(5) == 200 && Equip.PrecoCompletarCoins(1) == 20, "preço completar");
  // compatibilidade: carretel nível 3 com pipa nível 1 não
  var c3 = Equip.CriarCarretelComLinha(e, 3, "loja_coins"); C(!Equip.EquiparCarretel(e, c3, out _), "1 com 3 bloqueia");
  var c2 = Equip.CriarCarretelComLinha(e, 2, "colecionavel"); C(Equip.EquiparCarretel(e, c2, out _), "1 com 2 ok"); C(e.maiorNivel == 2, "maior nivel 2");
  // não pular níveis: pipa nível 4 com maior nível 2
  var p4 = Equip.CriarPipa(e, 4, "loja_coins", "bau"); C(!Equip.Mover(e, p4, "bag", out _) || !Equip.EquiparPipa(e, p4, out _), "nivel 4 bloqueia");
  // bag: só uma pipa extra
  var e2 = new EstadoEquipamento(); Equip.Inicial(e2);
  var px = Equip.CriarPipa(e2, 1, "missao"); C(Equip.PipasExtrasNaBag(e2) == 1, "1 extra"); C(!Equip.CabeNaBag(e2, "pipa"), "2a extra não cabe");
  // desmontar no baú precisa de espaço; montar de novo
  C(Equip.Mover(e2, px, "bau", out _), "mover baú"); C(Equip.EspacosBau(e2) == 1, "baú 1");
  C(Equip.Desmontar(e2, px, out _), "desmontar"); C(Equip.EspacosBau(e2) == 5, "baú 5 peças");
  var pecas = Equip.Soltos(e2, "bau").ToList(); C(Equip.Montar(e2, pecas, out var nova, out _), "montar"); C(Equip.EspacosBau(e2) == 1, "baú 1 de novo");
  // proteção: peça comprada com Rubis protege a pipa montada
  var e3 = new EstadoEquipamento(); Equip.Inicial(e3); var arm = Equip.CriarItem(e3, "armacao", 1, "loja_rubis");
  var pp = Equip.PipaEquipada(e3); var velha = Equip.ComponentesDe(e3, pp).First(k => k.tipo == "armacao");
  velha.dentro = ""; arm.dentro = pp.uid; C(Equip.Protegida(e3, pp), "rubis protege pipa"); C(!velha.protegido, "peça comum segue comum");
  // pipa equipada não desmonta; vai para a loja e volta
  C(!Equip.Desmontar(e3, pp, out _), "equipada não desmonta");
  Equip.MandarParaLoja(e3, pp); C(Equip.PipaEquipada(e3) == null && !Equip.PodeEmpinar(e3, out _), "na loja sem pipa");
  C(Equip.Recuperar(e3, pp, out _) && Equip.PipaEquipada(e3) == pp, "recuperar re-equipa");
  C(Equip.PrecoRecuperacao(1) == 250 && Equip.PrecoRecuperacao(6) == 350 && Equip.PrecoRecuperacao(9) == 500, "preço recuperação");
  // instalar linha: antiga volta à bag; linha 3 não cabe em carretel 2
  var e4 = new EstadoEquipamento(); Equip.Inicial(e4); var nl = Equip.CriarItem(e4, "linha", 1, "loja_coins"); nl.metros = 50;
  var car = Equip.CarretelEquipado(e4); var antiga = Equip.LinhaNoCarretel(e4, car); antiga.metros = 33;
  C(Equip.InstalarLinha(e4, nl, car, out _) && antiga.dentro == "" && antiga.metros == 33, "troca de linha");
  var l3 = Equip.CriarItem(e4, "linha", 3, "loja_coins"); C(!Equip.InstalarLinha(e4, l3, car, out _), "linha 3 não cabe no carretel 1");
  return (falhas == 0 ? "TUDO OK" : falhas + " falhas: " + r) ;
} }
