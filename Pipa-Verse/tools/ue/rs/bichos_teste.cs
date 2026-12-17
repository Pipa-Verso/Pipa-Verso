// Conta bichos da mata (dia e, por 40 s, à noite) e fotografa um de cada espécie de perto (teleporta o jogador a 6 m; volta depois).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static double t0; static int etapa, k; static float h0; static Vector3 pos0; static PipaVerse.Jogador j; static PipaVerse.CameraRig rig; static string info; static List<string> esp = new List<string>{ "Capivara", "Quati", "Tatu", "Gamba" };
  static string Conta() { var b = Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None);
    return string.Join(", ", b.GroupBy(x => x.name).Select(g => g.Key + " " + g.Count())) + $" (total {b.Length})"; }
  public static string Run() { if (!Application.isPlaying) return "fora"; j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); pos0 = j.transform.position; h0 = PipaVerse.CicloDiaNoite.Hora;
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    info = "DIA: " + Conta() + "\n"; Time.timeScale = 1f; etapa = 0; k = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; var dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
    if (Time.timeScale == 0f) Time.timeScale = 1f;
    if (etapa == 0) { // um de cada espécie
      if (k >= esp.Count) { etapa = 1; j.Teleportar(pos0); PipaVerse.CicloDiaNoite.DefinirHora(h0); EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", info); return; t0 = EditorApplication.timeSinceStartup; return; }
      var b = Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.StartsWith(esp[k]));
      if (b == null) { info += esp[k] + ": nenhum\n"; k++; return; }
      if (t < 0.1) { var d = Quaternion.Euler(0, 70f, 0) * b.transform.forward; j.Teleportar(b.transform.position + d * 4.5f); }
      var alvo = b.transform.position - j.transform.position; rig.yaw = Mathf.Atan2(alvo.x, -alvo.z); rig.pitch = -0.15f; rig.distancia = 1.2f;
      if (t > 2.5 && t < 2.6 + 0.02) { }
      if (t > 2.5) { var an = b.GetComponentInChildren<Animator>(); var st = an.GetCurrentAnimatorStateInfo(0);
        info += $"{b.name}: em {b.transform.position.ToString("F0")}, estado {(st.IsName("Andar") ? "Andar" : st.IsName("Parado") ? "Parado" : "outro")} speed {an.speed:F2} vel {b.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.magnitude:F2}\n";
        var sp = Camera.main.WorldToScreenPoint(b.transform.position + Vector3.up * 0.2f); info += $"  tela {sp.x:F0} {Screen.height - sp.y:F0} z {sp.z:F1}" + System.Environment.NewLine; ScreenCapture.CaptureScreenshot(dir + $"bicho_{esp[k]}.png", 1); k++; t0 = EditorApplication.timeSinceStartup; } return; }
    if (etapa == 1 && t > 40) { info += "NOITE (40 s): " + Conta() + "\n"; PipaVerse.CicloDiaNoite.DefinirHora(h0); EditorApplication.update -= T;
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", info); } } }
