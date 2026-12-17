// o12f: gera os derivados do teste (só a Vila em cenas de setor; o resto fica no núcleo). A fonte ReeloCity.unity não muda.
public static class Script { public static string Run() => PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar("Vila", false); }
