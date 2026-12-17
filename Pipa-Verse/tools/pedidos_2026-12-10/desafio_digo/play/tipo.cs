using UnityEngine;
public static class Script {
  public static string Run() {
    var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp");
    var m = t?.GetMethod("LigarDesafioDigo", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    var v = System.Type.GetType("PipaVerse.Avatares.DigoNovoVisual, Assembly-CSharp")?.GetMethod("AnimarComoNpc");
    return "jogo=" + (t!=null) + " ligar=" + (m!=null) + " animarNpc=" + (v!=null);
  }
}
