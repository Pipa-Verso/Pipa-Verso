public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.EditorTools.Cidade.PlayCidade, Assembly-CSharp-Editor");
  return t == null ? "PlayCidade NÃO compilou" : (string)t.GetProperty("Descricao").GetValue(null); } }
