using UnityEngine; using System.Reflection;
public static class Script {
    public static string Run() {
        var m = typeof(PipaVerse.Jogador).GetMethod("PassoAgua", BindingFlags.Instance | BindingFlags.NonPublic);
        var t = System.Type.GetType("PipaVerse.AguaMundo, Assembly-CSharp");
        return "PassoAgua=" + (m != null) + " AguaMundo=" + (t != null);
    }
}
