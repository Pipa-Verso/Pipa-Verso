// Foto do cabelo do jogador de costas com o renderer normal (SSAO) ou o "SemAO" (modo em tools/ue/cabelo_modo.txt: com | sem)
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Reflection; using System.Linq;
public static class Script { static double t0; static string modo; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw0, f0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(urp);
    int sem = System.Array.FindIndex(lista, d => d != null && d.name.Contains("SemAO")), com = System.Array.FindIndex(lista, d => d != null && !d.name.Contains("SemAO"));
    var cd = Camera.main.GetComponent<UniversalAdditionalCameraData>(); cd.SetRenderer(modo == "sem" ? sem : com);
    j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"renderers: {string.Join(",", lista.Select(d => d?.name))} → {(modo == "sem" ? sem : com)}"; }
  static void T() { rig.yaw = yaw0; rig.distancia = 1.0f; rig.pitch = 0.1f; j.facing = f0 + Mathf.PI * 0.6f;
    if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/cab_ssao_{modo}.png", 2); } }
