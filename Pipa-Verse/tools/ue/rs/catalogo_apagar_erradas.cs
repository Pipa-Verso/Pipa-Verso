// 14/10: apaga as peças gravadas com a base incompleta (resolvedor do CDN sem o tradutor local)
using UnityEngine; using UnityEditor; using System.Linq; using PipaVerse.AvatarProprio;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "fora do Play";
  var ids = new[] { "WardrobeGear/rec6aMiiUFlnuMbpQ", "WardrobeGear/recJqFSevyCXjmxZD" };
  var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
  int n = cat.entradas.RemoveAll(e => ids.Contains(e.id)); EditorUtility.SetDirty(cat);
  int apagados = 0;
  foreach (var id in ids) {
    var safe = id.Replace('/', '_');
    foreach (var g in AssetDatabase.FindAssets(safe, new[] { "Assets/PipaVerse/AvatarProprio", "Assets/PipaVerse/Resources/AvatarProprio" })) { var p = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileName(p).StartsWith(safe)) { AssetDatabase.DeleteAsset(p); apagados++; } }
  }
  AssetDatabase.SaveAssets();
  return $"entradas removidas {n}, arquivos apagados {apagados}, catálogo agora {cat.entradas.Count}";
} }
