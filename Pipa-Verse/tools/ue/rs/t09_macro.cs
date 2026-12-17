// T09 (21/10): recopia só o mapa macro do campão (variação mais forte e base mais clara); configurações ficam no .meta
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  var dst = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/Campao_Macro.png";
  System.IO.File.Copy("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/fonte/Campao_Macro.png", Application.dataPath + dst.Substring(6), true);
  AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
  var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dst); var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
  return $"macro {t.width}x{t.height} {t.format} sRGB={ti.sRGBTexture}";
}}
