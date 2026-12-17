// 08/10/2026: os modelos Meshy dos moradores não aparecem mais (NPC só Genies) mas as texturas deles (até 8192 px, 981 MB de VRAM)
// continuavam carregadas: tamanho máximo 256 (o Digo fica de fora: não está nesta pasta). Desfazer: tools/ue/npcs_meshy_tex_desfazer.txt
using UnityEditor; using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "ERRO: em Play";
  var sb = new StringBuilder(); int n = 0; var desf = new StringBuilder();
  foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/Personagens/Npcs" })) {
    var p = AssetDatabase.GUIDToAssetPath(g); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) continue;
    if (p.ToLower().Contains("digo")) continue;
    if (ti.maxTextureSize <= 256) continue;
    desf.AppendLine(p + "\t" + ti.maxTextureSize); ti.maxTextureSize = 256; ti.SaveAndReimport(); n++; }
  System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/npcs_meshy_tex_desfazer.txt", desf.ToString());
  return $"texturas reduzidas: {n}"; } }
