using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static string arq;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var g = PipaVerse.GrupoNpc.todos.Where(x => x != null && x.chefe != null && x.chefe.Velocidade.magnitude > 0.4f && (x.transform.position - x.chefe.transform.position).magnitude < 1.3f).OrderBy(x => x.name).FirstOrDefault();
    if (g == null) return "nenhuma dupla andando junta agora";
    var v = g.chefe.Velocidade; v.y = 0; var f = v.normalized; var meio = (g.transform.position + g.chefe.transform.position) * 0.5f;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = meio + f * 5.5f + new Vector3(f.z, 0, -f.x) * 1.2f;
    j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(meio - p);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var d = meio - p; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 1.4f; rig.pitch = -0.05f;
    arq = "grupo_" + (System.DateTime.Now.Second % 3); t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"{g.chefe.name} + {g.name} ({(g.transform.position - g.chefe.transform.position).magnitude:F2} m) → {arq}"; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 1.8) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/{arq}.png", 2); } }
