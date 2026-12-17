// o12a: põe o modo de Play da cidade (Pipa Verse › Cidade). Troque CidadeInteira por Automatico / SempreSetores / CidadeInteira.
public static class Script { public static string Run() { var a = PipaVerse.EditorTools.Cidade.PlayCidade.Atual;
  PipaVerse.EditorTools.Cidade.PlayCidade.Atual = PipaVerse.EditorTools.Cidade.PlayCidade.Modo.CidadeInteira;
  return $"modo {a} -> {PipaVerse.EditorTools.Cidade.PlayCidade.Atual}"; } }
