// [19/10/2026] Importa (glTFast) os .glb dos prédios novos já movidos para Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro.
// Fora do Play. Depois roda predios_novos_integrar.cs.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro";
    var arqs = System.IO.Directory.GetFiles(PASTA, "*.glb").Select(a => a.Replace('\\', '/')).ToList();
    AssetDatabase.StartAssetEditing();
    try { foreach (var a in arqs) AssetDatabase.ImportAsset(a, ImportAssetOptions.ForceSynchronousImport); }
    finally { AssetDatabase.StopAssetEditing(); }
    var ruins = arqs.Where(a => AssetDatabase.LoadAssetAtPath<GameObject>(a) == null).ToList();
    return $"importados {arqs.Count - ruins.Count}/{arqs.Count}" + (ruins.Count > 0 ? " sem prefab: " + string.Join(", ", ruins) : "");
  }
}
