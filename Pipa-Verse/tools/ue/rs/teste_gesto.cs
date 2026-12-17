// Teste dos gestos (09/10/2026): pega um morador (o mesmo a cada chamada), para ele, toca o gesto de tools/ue/gesto.txt
// ("Celular 60" = gesto, quadro de espera em s) e fotografa de frente/lado.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string nome, gesto; static int lado; static PipaVerse.GestosNpc alvo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var arg = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/gesto.txt").Trim().Split(' ');
    gesto = arg[0]; lado = arg.Length > 1 ? int.Parse(arg[1]) : 0;
    var todos = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(g => g.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto && a.alturaAlvo > 1.5f).OrderBy(g => g.name).ToArray();
    if (todos.Length == 0) return "sem GestosNpc prontos";
    alvo = todos[0];
    var nav = alvo.GetComponent<PipaVerse.NavegacaoNpc>(); nav?.Pausar(true);
    var vida = alvo.GetComponent<PipaVerse.VidaNpc>(); if (vida != null) vida.enabled = false;   // sem balão na foto
    foreach (var b in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (b.renderMode == RenderMode.WorldSpace && b.name.Contains("Balao")) b.gameObject.SetActive(false);
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (jd != null) {
      var ft = jd.GetType().GetField("tela", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public); if (ft != null) ft.SetValue(jd, System.Enum.Parse(ft.FieldType, "Jogo"));
      var fm = jd.GetType().GetField("menu", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public); var mm = fm?.GetValue(jd);
      
      mm?.GetType().GetMethod("Mostrar", new[] { typeof(bool), typeof(bool), typeof(bool) })?.Invoke(mm, new object[] { false, false, false });
      Time.timeScale = 1f; }
    var ag = alvo.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null) ag.enabled = false;
    var g = (PipaVerse.GestosNpc.Gesto)System.Enum.Parse(typeof(PipaVerse.GestosNpc.Gesto), gesto);
    alvo.Tocar(g, 30f);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var f = alvo.transform.forward; var r = alvo.transform.right;
    var p = alvo.transform.position + (lado != 1 ? f * 2.4f + r * 0.5f : r * 2.4f + f * 0.7f);
    j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(alvo.transform.position - p);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo.transform.position - p; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 1.4f; rig.pitch = -0.08f;
    nome = alvo.name; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"{nome} tocando {gesto} (lado {lado})"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < (gesto == "Acenar" ? 1.6 : gesto == "Apontar" ? 1.9 : gesto == "Beber" ? (lado == 2 ? 0.7 : 2.6) : 3.0)) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/gesto_{gesto}_{lado}.png", 2);
    Debug.Log($"[gesto] {nome} {gesto} atual={alvo.Atual} pose={alvo.PoseAtiva} peso={alvo.PosePeso:F2}"); } }
