// 16/10/2026: teste das regras de baú de equipamentos e venda à loja (estado de teste; não toca no save)
using PipaVerse.Demo; using System.Linq;
public static class Script { public static string Run() {
  var r = ""; int f = 0; void C(bool ok, string n) { if (!ok) { f++; r += "FALHA " + n + " | "; } }
  var o = new Equip.OfertaBau(); o.tipos.AddRange(new[] { "vela", "vela", "vela" }); o.niveis.AddRange(new[] { 4, 4, 4 }); C(Equip.PrecoBau(o) == 39, "45 Rubis → 39");
  var o2 = new Equip.OfertaBau(); foreach (var n in new[] { 8, 8 }) { o2.tipos.Add("vela"); o2.niveis.Add(n); } o2.tipos.Add("linha"); o2.niveis.Add(7); // 90+90+60=240
  C(Equip.PrecoBau(o2) == 204, "240 → 204");
  var rnd = new System.Random(3);
  foreach (var cat in new[] { "comum", "avancado", "lendario" }) {
    var of = Equip.GerarOfertas(cat, rnd); var (n, mn, mx) = Equip.Faixa(cat);
    C(of.Count == 3, cat + " 3 ofertas");
    foreach (var x in of) { C(x.tipos.Count == n, cat + " peças"); C(x.niveis.All(v => v >= mn && v <= mx), cat + " faixa"); C(x.niveis.Max() - x.niveis.Min() <= 1, cat + " compatível"); }
  }
  var e = new EstadoEquipamento(); Equip.Inicial(e);
  var a = Equip.CriarItem(e, "armacao", 3, "loja_coins"); C(Equip.PodeVender(e, a, out var v, out _) && v == 70, "armação 3 vende 70");
  C(!Equip.PodeVender(e, Equip.PipaEquipada(e), out _, out _), "pipa equipada não vende");
  var p = Equip.CriarPipa(e, 1, "missao"); C(!Equip.PodeVender(e, p, out _, out _), "pipa montada não vende");
  var l = Equip.CriarItem(e, "linha", 2, "loja_coins"); l.metros = 50; C(!Equip.PodeVender(e, l, out _, out _), "linha gasta não vende");
  var t = Equip.CriarItem(e, "vela", 4, "torneio"); C(!Equip.PodeVender(e, t, out _, out _), "torneio não vende");
  int antes = e.itens.Count; C(Equip.Vender(e, a, out var v2, out _) && e.itens.Count == antes - 1, "vender tira");
  var b = new Equip.OfertaBau { categoria = "lendario" }; b.tipos.Add("vela"); b.niveis.Add(10); b.tipos.Add("cabresto"); b.niveis.Add(9);
  Equip.AbrirBau(e, b); var dez = e.itens.Last(i => i.tipo == "vela"); var nove = e.itens.Last(i => i.tipo == "cabresto");
  C(dez.protegido && !nove.protegido, "baú: nível 10 protegido, 9 não");
  return f == 0 ? "TUDO OK" : f + " falhas: " + r; } }
