using System.Linq; using UnityEngine; public static class Script { public static string Run() {
    var asm = System.AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
    string r = "";
    foreach (var n in new[] { "PipaVerse.UI.BarraManobras", "PipaVerse.ManobraPipa", "PipaVerse.Demo.PipaManobras", "PipaVerse.Demo.EstadoPipaManobras" })
        r += n.Split('.').Last() + "=" + (asm != null && asm.GetType(n) != null) + " ";
    int ic = 0; foreach (var id in new[] { "bike_wheelie", "skate_kickflip", "pipa_oito" }) if (Resources.Load<Texture2D>("Manobras/" + id) != null) ic++;
    var t = Resources.Load<Texture2D>("Manobras/pipa_oito");
    return r + $"icones {ic}/3 " + (t != null ? $"{t.width}x{t.height} {t.format}" : "");
} }
