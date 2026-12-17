public static class Script { public static string Run() {
  var t = typeof(PipaVerse.Demo.Equip); var m = t.GetMethod("RabiolaMaior"); var g = typeof(PipaVerse.Demo.RolinhosLinha).GetMethod("CriarLinhaSolta");
  return $"RabiolaMaior={(m!=null)} CriarLinhaSolta={(g!=null)} media->{PipaVerse.Demo.Equip.RabiolaMaior("")}"; } }
