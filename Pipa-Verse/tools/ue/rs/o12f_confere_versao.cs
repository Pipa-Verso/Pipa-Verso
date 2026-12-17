// o12f: o gerador carregado no editor já é o da correção do cache (versão do modelo no nome)?
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.EditorTools.Cidade.CidadeSetoresCenas, Assembly-CSharp-Editor");
  var f = t?.Assembly.Location; return t == null ? "sem tipo" : "tipo ok; " + PipaVerse.EditorTools.Cidade.PlayCidade.Descricao; } }
