// 18/10/2026: reimporta os 2 .glb da mansão Praca_Casa2 (grama nova) e confere o material do gramado na cena.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) return "em Play - nada feito";
    string d = "Assets/PipaVerse/Cenario/CasasNovas/";
    AssetDatabase.ImportAsset(d + "Praca_Casa2.glb", ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset(d + "Praca_Casa2_LOD1.glb", ImportAssetOptions.ForceUpdate);
    var s = "";
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Praca_Casa2") && t.parent && t.parent.name == "Praca")) {
      s += t.name + ": ";
      foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        foreach (var m in r.sharedMaterials) if (m && (m.name.Contains("Grama") || m.name.Contains("Material.006"))) s += r.name + "=" + m.name + "(" + AssetDatabase.GetAssetPath(m) + ") tex=" + (m.mainTexture ? m.mainTexture.name : "-") + "; ";
      s += "\n";
    }
    return s == "" ? "mansão não achada" : s;
  }
}
