// Foto de comparação: avatar Genies ao vivo (internet) x cópia offline (prefab), lado a lado, com a câmera do JOGO.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static GameObject copia; static Transform vivo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.GetComponent<PipaVerse.Jogo>() != null);
    vivo = av.Raiz;
    copia = GameObject.Find("Comparar_Genies_Offline");
    if (copia == null) copia = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/AvataresOffline/Jogador/Genies_Jogador.prefab"));
    copia.name = "Comparar_Genies_Offline";
    var sol = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0);   // câmera olhando no sentido da luz (sol atrás dela)
    yaw = Mathf.Atan2(f.x, -f.z);
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return "vivo=" + vivo.name + " pai=" + (vivo.parent ? vivo.parent.name : "-") + " pos=" + vivo.position; }
  static void T() {
    rig.yaw = yaw; rig.distancia = 3.2f; rig.pitch = 0.12f; j.facing = facing0 + Mathf.PI;     // jogador de frente para a câmera
    var cam = Camera.main.transform;
    copia.transform.SetPositionAndRotation(vivo.position + cam.right * 0.9f, vivo.rotation);
    if (EditorApplication.timeSinceStartup - t0 < 2.5) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/genies_comparar.png", 1); } }
