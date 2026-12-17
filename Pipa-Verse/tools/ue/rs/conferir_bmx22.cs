using System.Linq; public static class Script { public static string Run() {
  var ids = PipaVerse.Demo.Bike.Executaveis.ToArray(); var falta = ids.Where(i => PipaVerse.ManobraBmx.De(PipaVerse.ManobraBmx.IdClipe(i)) == null).ToArray();
  var b = PipaVerse.ManobraBmx.De("hop_barspin");
  return $"executaveis={ids.Length} sem_clipe=[{string.Join(",", falta)}] barspin q={b?.quadros} laco={b?.laco} pecas={b?.Theta(0)}";
} }
