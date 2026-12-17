// T18: reimporta os 82 .glb de LOD1 alterados e confere a distância vidro×parede no LOD1 de um prédio
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em play";
  var arqs = System.IO.Directory.GetFiles("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/LowPoly_Predios/Glb", "*.glb").Select(f => "Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/" + System.IO.Path.GetFileName(f)).ToList();
  AssetDatabase.StartAssetEditing(); try { foreach (var a in arqs) AssetDatabase.ImportAsset(a, ImportAssetOptions.ForceUpdate); } finally { AssetDatabase.StopAssetEditing(); }
  var m = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/LP_T31_B116_LOD1.glb").OfType<Mesh>().ToList();
  string s = $"reimportados {arqs.Count}; malhas no LP_T31_B116_LOD1: " + string.Join(",", m.Select(x => x.name + " sub=" + x.subMeshCount + " b=" + x.bounds.size.ToString("F2")));
  return s;
}}
