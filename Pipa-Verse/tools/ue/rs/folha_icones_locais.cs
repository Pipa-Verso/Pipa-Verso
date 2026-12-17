using UnityEngine; using UnityEditor; using System.Linq; public static class Script { public static string Run() {
  var ts = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/Resources/AvatarProprio/IconesLocais" }).Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToList();
  int col = 8, lin = (ts.Count + col - 1) / col; var f = new Texture2D(col * 128, lin * 128, TextureFormat.RGBA32, false);
  f.SetPixels(Enumerable.Repeat(new Color(1f, 0.92f, 0.7f), f.width * f.height).ToArray());
  for (int i = 0; i < ts.Count; i++) { var px = ts[i].GetPixels(); int x0 = (i % col) * 128, y0 = (lin - 1 - i / col) * 128; var bg = f.GetPixels(x0, y0, 128, 128); for (int k = 0; k < px.Length; k++) bg[k] = Color.Lerp(bg[k], new Color(px[k].r, px[k].g, px[k].b, 1), px[k].a); f.SetPixels(x0, y0, 128, 128, bg); }
  f.Apply(); System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/ue/icones_locais.png", f.EncodeToPNG()); return ts.Count + " " + string.Join(",", ts.Select(t => t.name)); } }
