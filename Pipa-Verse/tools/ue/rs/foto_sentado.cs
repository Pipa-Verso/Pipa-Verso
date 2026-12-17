// Acha um morador sentado (AgendaNpc "Sentar Fazendo") e fotografa de lado/frente; mede quadril x assento.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.AgendaNpc alvo; static string res;
  public static string Run() { if (!Application.isPlaying) return "fora";
    alvo = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).FirstOrDefault(a => a.Descricao.StartsWith("Sentar Fazendo"));
    if (alvo == null) return "ninguém sentado agora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var f = alvo.transform.forward; var p = alvo.transform.position + f * 3.2f + alvo.transform.right * 1.2f;
    j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(alvo.transform.position - p);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo.transform.position - p; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 2.2f; rig.pitch = -0.1f;
    var av = alvo.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var q = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
    res = $"{alvo.name} {alvo.Descricao} quadril y {q.position.y:F2} raiz y {alvo.transform.position.y:F2}";
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T; return res; }
  static void T() { if (EditorApplication.timeSinceStartup - t0 < 5.0) return; EditorApplication.update -= T; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/sentado.png", 2); } }
