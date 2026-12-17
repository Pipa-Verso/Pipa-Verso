// Pedido 11/12 item 17b (prova, sem Play e sem save): num equipamento novo na memória, rolinhos somam sem teto por nível, a soma não
// rebaixa o nível, o Completar volta à soma, a venda e a oferta "Completar" usam a soma. Saída: cada passo com OK/FALHA.
using PipaVerse.Demo; using System.Text;
public static class Script { public static string Run() { var e = new EstadoEquipamento { maiorNivel = 3 }; var sb = new StringBuilder(); int falhas = 0;
  void Ver(string o, bool ok) { sb.Append((ok ? "OK " : "FALHA ") + o + "; "); if (!ok) falhas++; }
  var car = Equip.CriarItem(e, "carretel", 1, "teste"); e.carretel = car.uid;
  var l1 = Equip.CriarItem(e, "linha", 1, "teste"); Equip.InstalarLinha(e, l1, car, out var m0);
  for (int i = 0; i < 2; i++) { var r = Equip.CriarItem(e, "linha", 1, "teste"); Ver($"rolinho nv1 nº{i + 2} instalado ({m0})", Equip.InstalarLinha(e, r, car, out m0)); }
  var l = Equip.LinhaNoCarretel(e, car);
  Ver($"3 rolinhos nv1 = {l.metros} m (50+50+50, teto do nv1 era 50)", System.Math.Abs(l.metros - 150f) < 0.01f);
  var r2 = Equip.CriarItem(e, "linha", 2, "teste"); Equip.InstalarLinha(e, r2, car, out m0);
  Ver($"+ rolinho nv2 = {l.metros} m; nível da linha {l.nivel} (não rebaixa nem muda)", System.Math.Abs(l.metros - 210f) < 0.01f && l.nivel == 1);
  Ver($"Cheio = {Equip.Cheio(l)} m", System.Math.Abs(Equip.Cheio(l) - 210f) < 0.01f);
  Equip.PerderLinha(e, 30f); Ver($"perdeu 30 m: {l.metros} m", System.Math.Abs(l.metros - 180f) < 0.01f);
  Ver("oferta Completar aparece (metros < Cheio)", l.metros < Equip.Cheio(l) - 0.01f);
  Equip.CompletarLinha(l); Ver($"Completar volta a {l.metros} m (a soma, não os {Equip.Capacidade(l.nivel)} m do nível)", System.Math.Abs(l.metros - 210f) < 0.01f);
  l.dentro = ""; e.carretel = ""; bool pode = Equip.PodeVender(e, l, out int v, out string porque);
  Ver($"venda da linha somada cheia: pode={pode} ({porque})", pode || !porque.Contains("gasta"));
  return (falhas == 0 ? "TUDO OK | " : falhas + " FALHA(S) | ") + sb; } }
