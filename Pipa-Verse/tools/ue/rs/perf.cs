// Mede ~150 quadros: CPU (thread principal), GPU, scripts (Update/LateUpdate), render, GC; grava em tools/ue/perf.txt.
// Modo (tools/ue/perf_modo.txt): "normal" | "sem_scripts_npc" (desliga VidaNpc/AgendaNpc/GrupoNpc/GestosNpc/NavegacaoNpc) | "sem_avatares" (esconde avatares NPC)
using UnityEngine; using UnityEditor; using Unity.Profiling; using System.Linq; using System.Collections.Generic;
public static class Script {
  static ProfilerRecorder rUpd, rLate, rRender, rGc, rMain; static int n; static double sCpu, sGpu, sUpd, sLate, sRen, sMain; static string modo; static List<Behaviour> desligados = new List<Behaviour>(); static List<Renderer> escondidos = new List<Renderer>();
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/perf_modo.txt").Trim();
    desligados.Clear(); escondidos.Clear();
    if (modo == "sem_scripts_npc") foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { var t = b.GetType().Name; if ((t == "VidaNpc" || t == "AgendaNpc" || t == "GrupoNpc" || t == "GestosNpc" || t == "NavegacaoNpc") && b.enabled) { b.enabled = false; desligados.Add(b); } }
    if (modo == "sem_avatares") foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None)) { if (av.Raiz == null || av.GetComponentInParent<PipaVerse.Jogador>() != null) continue; foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; escondidos.Add(r); } }
    rUpd = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "BehaviourUpdate"); rLate = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "LateBehaviourUpdate");
    rRender = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Camera.Render"); rMain = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
    n = 0; sCpu = sGpu = sUpd = sLate = sRen = sMain = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return $"medindo modo {modo} (desligados {desligados.Count}, escondidos {escondidos.Count})"; }
  static void T() {
    FrameTimingManager.CaptureFrameTimings(); var ft = new FrameTiming[1]; uint k = FrameTimingManager.GetLatestTimings(1, ft);
    n++; if (n < 30) return;
    if (k > 0) { sCpu += ft[0].cpuMainThreadFrameTime; sGpu += ft[0].gpuFrameTime; }
    sUpd += rUpd.LastValue * 1e-6; sLate += rLate.LastValue * 1e-6; sRen += rRender.LastValue * 1e-6; sMain += rMain.LastValue * 1e-6;
    if (n < 180) return;
    EditorApplication.update -= T; int m = n - 30;
    var txt = $"{modo}: quadro {Time.smoothDeltaTime * 1000:F0} ms | CPU principal {sCpu / m:F1} ms | GPU {sGpu / m:F1} ms | Update {sUpd / m:F1} ms | LateUpdate {sLate / m:F1} ms | Camera.Render {sRen / m:F1} ms | MainThread {sMain / m:F1} ms";
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/perf.txt", txt + "\n");
    rUpd.Dispose(); rLate.Dispose(); rRender.Dispose(); rMain.Dispose();
    foreach (var b in desligados) if (b != null) b.enabled = true; foreach (var r in escondidos) if (r != null) r.enabled = true; } }
