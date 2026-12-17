// Item 11 (02/12): apaga as 11 cópias com nome dobrado (Torre_Tn_Torre_Tn_Corpo_elev.001.asset) gravadas por engano pela 1ª
// tentativa da 2ª passada (nome tirado da malha já cortada). Nenhuma cena aponta para elas (a cena aponta para Torre_Tn_Corpo_elev.001.asset).
using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var l = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/PipaVerse/Environment/Centro/Elevadores/MalhasCortadas" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetFileName(p), @"^Torre_T\d+_Torre_T\d+_")).ToList();
  foreach (var p in l) AssetDatabase.DeleteAsset(p);
  return "apagadas " + l.Count + ": " + string.Join(", ", l); } }
