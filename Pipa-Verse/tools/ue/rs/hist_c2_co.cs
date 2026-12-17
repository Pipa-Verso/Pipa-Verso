using UnityEngine;
public static class Script {
  static int n;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); n = 0; j.StartCoroutine(R()); return "ok " + j.isActiveAndEnabled; }
  static System.Collections.IEnumerator R() { for (int i = 0; i < 100; i++) { n++; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/co.txt", n + " " + Time.frameCount); yield return null; } }
}
