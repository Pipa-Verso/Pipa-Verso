// 03/11/2026: exporta para PNG algumas miniaturas do catálogo (as do Genies são Texture2D .asset) para comparar com as da Reelo Wear.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var dir = "C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/icones/"; Directory.CreateDirectory(dir);
  var sb = new StringBuilder();
  var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/AvatarProprio/Icones" }).Take(6)
    .Concat(AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/AvatarProprio/ReeloWear/Icones" }).Take(3));
  foreach (var g in guids) {
    var p = AssetDatabase.GUIDToAssetPath(g); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (t == null) continue;
    var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); c.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); c.Apply();
    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
    File.WriteAllBytes(dir + Path.GetFileNameWithoutExtension(p) + ".png", c.EncodeToPNG()); Object.DestroyImmediate(c);
    sb.AppendLine($"{p}: {t.width}x{t.height} {t.format}");
  }
  return sb.ToString();
} }
