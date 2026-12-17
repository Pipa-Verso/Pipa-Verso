// Abre a tela de criação (modo pedido em tools/ue/criacao_modo.txt: "barbearia" | "criacao" | "fechar") com o catálogo local e fotografa.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string arq;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/criacao_modo.txt").Trim();
    var cg = Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>(); if (!cg) return "sem CriacaoGenies";
    if (modo == "fechar") { cg.Mostrar(false); return "fechada"; }
    cg.Mostrar(true, "Teste", modo == "barbearia");
    var mudar = cg.GetType().GetMethod("MudarAba", BindingFlags.NonPublic | BindingFlags.Instance);
    var abaTipo = cg.GetType().GetNestedType("Aba", BindingFlags.NonPublic);
    var aba = System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/criacao_aba.txt") ? System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/criacao_aba.txt").Trim() : "Cabelo";
    mudar.Invoke(cg, new[] { System.Enum.Parse(abaTipo, aba) });
    arq = "criacao_" + modo + "_" + aba.ToLower();
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    var status = cg.GetType().GetField("statusTexto", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(cg) as UnityEngine.UI.Text;
    var grade = cg.GetType().GetField("grade", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(cg) as RectTransform;
    return $"aberta {modo}/{aba}";
  }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 2.5) return; EditorApplication.update -= T;
    var cg = Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>();
    var grade = cg.GetType().GetField("grade", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(cg) as RectTransform;
    var status = cg.GetType().GetField("statusTexto", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(cg) as UnityEngine.UI.Text;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/criacao_teste.txt", $"opções={(grade ? grade.childCount : -1)} status='{(status ? status.text : "?")}'");
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/{arq}.png", 1); } }
