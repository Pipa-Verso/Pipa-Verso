// ARG: "ver" | "metros=N" (só no Play, sem gravar: prepara o teste) | "instalar" (instala no carretel a última linha solta da bag, como o botão da bag)
using UnityEngine; using System.Reflection; using System.Linq; using PipaVerse.Demo;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); var e = est.equip;
  var car = Equip.CarretelEquipado(e); var l = Equip.LinhaNoCarretel(e, car); string a = "@ARG@";
  if (a.StartsWith("metros=") && l != null) l.metros = float.Parse(a.Substring(7));
  if (a == "instalar") { var solta = e.itens.LastOrDefault(i => i.tipo == "linha" && i != l && Equip.LinhaNoCarretel(e, car) != i && i.local == "bag");
    if (solta == null) return "sem linha solta"; bool ok = Equip.InstalarLinha(e, solta, car, out var m); l = Equip.LinhaNoCarretel(e, car); return $"instalar ok={ok} {m} -> carretel {l?.metros} m nível {l?.nivel} (capacidade do nível {Equip.Capacidade(l?.nivel ?? 1)} m)"; }
  var soltas = string.Join(",", e.itens.Where(i => i.tipo == "linha" && i != l).Select(i => $"{i.nivel}:{i.metros}m@{i.local}"));
  return $"carretel {car?.nome} linha {l?.metros} m nível {l?.nivel} cap {Equip.Capacidade(l?.nivel ?? 1)}; soltas [{soltas}]"; } }
