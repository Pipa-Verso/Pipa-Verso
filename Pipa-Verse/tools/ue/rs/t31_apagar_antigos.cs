using UnityEngine; using UnityEditor; using System.Linq;
// 29/10 T31 (substituído = apagado): apaga os 12 .glb antigos (malha quebrada) com a pasta Comprimido/<nome> e o LOD/<nome>_LOD1.asset.
// Só apaga se o guid do .glb não aparece mais na cena ReeloCity (conferido aqui). @ARG@ = nome1|nome2|...
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  const string P = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/"; var cena = System.IO.File.ReadAllText(System.IO.Path.GetFullPath("Assets/PipaVerse/Cenas/ReeloCity.unity"));
  var r = ""; AssetDatabase.StartAssetEditing();
  try { foreach (var n in "@ARG@".Split('|')) {
    var g = AssetDatabase.AssetPathToGUID(P + n + ".glb"); if (string.IsNullOrEmpty(g)) { r += "sem " + n + "; "; continue; }
    if (cena.Contains(g)) { r += "AINDA NA CENA " + n + "; "; continue; }
    bool a = AssetDatabase.DeleteAsset(P + n + ".glb"); bool b = AssetDatabase.DeleteAsset(P + "Comprimido/" + n); bool c = AssetDatabase.DeleteAsset(P + "LOD/" + n + "_LOD1.asset");
    r += $"{n}: glb={a} compr={b} lod={c}; "; } }
  finally { AssetDatabase.StopAssetEditing(); }
  AssetDatabase.Refresh(); return r; } }
