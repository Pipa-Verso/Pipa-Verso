// 13/10/2026: monta Resources/BancoSons.asset (Editor/BancoSonsGerar) pelo editor aberto
public static class Script { public static string Run() {
    var t = System.Type.GetType("PipaVerse.EditorTools.BancoSonsGerar, Assembly-CSharp-Editor");
    if (t == null) return "sem BancoSonsGerar (compilou?)";
    return (string)t.GetMethod("Gerar").Invoke(null, null);
} }
