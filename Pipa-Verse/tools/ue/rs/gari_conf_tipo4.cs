public static class Script { public static string Run() { var t = typeof(PipaVerse.VarredorPraca); var F = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
  return "TrocarMalha=" + (t.GetMethod("TrocarMalhaDaVassoura", F) != null) + " Envolver=" + (t.GetMethod("Envolver", F) != null) + " MaosOcupadas=" + (t.GetProperty("MaosOcupadas") != null); } }
