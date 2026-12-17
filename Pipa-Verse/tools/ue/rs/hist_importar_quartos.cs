using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  AssetDatabase.ImportAsset("Assets/PipaVerse/Cenario/Prologo/Quarto_Crianca.glb", ImportAssetOptions.ForceUpdate);
  AssetDatabase.ImportAsset("Assets/PipaVerse/Cenario/Prologo/Quarto_Adulto.glb", ImportAssetOptions.ForceUpdate);
  var s = "";
  foreach (var n in new[]{"Quarto_Crianca","Quarto_Adulto"}) {
    var g = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Cenario/Prologo/{n}.glb");
    if (g == null) { s += n + "=NAO IMPORTOU; "; continue; }
    var rs = g.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    s += $"{n}: {rs.Length} renderers, tam {b.size}, centro {b.center}; ";
  }
  return s; } }
