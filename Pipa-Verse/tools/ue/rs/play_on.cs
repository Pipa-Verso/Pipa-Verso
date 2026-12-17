// 08/10/2026: entra no Play pela fila do editor (RevisaoFila, comando "play"), fora da chamada do relay — se a chamada ficasse
// aberta durante a recarga de domínio, o relay do Unity AI Assistant a repetia e tirava o editor do Play.
public static class Script { public static string Run() { System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../tools/revisao_pedido.txt"), "play"); return "play (pela fila)"; } }
