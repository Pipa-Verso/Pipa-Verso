// O12G — importa UM .glb (ARG = caminho no Assets), esperando terminar, e devolve a memória do editor.
using UnityEngine; using UnityEditor;
public static class Script { const string ARG = "Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/LP_93_mega_moduler_apartment_building_LOD1.glb";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var t = System.Diagnostics.Stopwatch.StartNew();
    AssetDatabase.ImportAsset(ARG, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    var ok = AssetDatabase.LoadMainAssetAtPath(ARG) != null;
    return $"{System.IO.Path.GetFileName(ARG)} importado={ok} {t.Elapsed.TotalSeconds:F0}s | memória {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB reservada {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576} MB";
  } }
