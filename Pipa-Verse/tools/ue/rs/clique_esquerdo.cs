using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var ent = typeof(PipaVerse.Jogo).GetField("entrada", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(jogo);
        ent.GetType().GetMethod("TravarMouse").Invoke(ent, null);                 // mouse já travado (como no jogo depois do 1º clique)
        var m = Mouse.current; if (m == null) return "sem mouse";
        var s = new MouseState(); s.WithButton(MouseButton.Left, true); InputSystem.QueueStateEvent(m, s);
        InputSystem.Update();
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        var travado = ent.GetType().GetField("pointerLocked")?.GetValue(ent) ?? ent.GetType().GetProperty("pointerLocked")?.GetValue(ent);
        return $"clique enviado; travado={travado} nadando={j.Nadando} pos={j.transform.position:F2}";
    }
}
