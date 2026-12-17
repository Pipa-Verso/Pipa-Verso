// P08 (23/11/2026): SÓ LÊ, fora do Play. Rodar: bash rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p08_grama/p08_diag_editor.cs" 120
// Mostra o que o editor realmente importou para o chão da Laje Nova (LN_piso / PipaVerse/ChaoTerraGrama):
// shader com erro? suportado? cada textura do material (nula?, formato importado, sRGB, tamanho, mips, streaming) e a média que a
// GPU entrega de cada uma (Blit para uma RenderTexture de 64x64 e leitura; nada é gravado no projeto).
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/LN_piso.mat");
    if (m == null) return "LN_piso não carregou";
    var sh = m.shader;
    sb.Append($"shader={sh.name} suportado={sh.isSupported} erro={ShaderUtil.ShaderHasError(sh)} passes={m.passCount} | ");
    foreach (var msg in ShaderUtil.GetShaderMessages(sh)) sb.Append($"MSG[{msg.severity}] {msg.message} l{msg.line}; ");
    foreach (var n in new[] { "_TerraCor", "_TerraN", "_TerraR", "_GramaCor", "_GramaN", "_GramaR", "_Mascara" }) {
      var t = m.HasProperty(n) ? m.GetTexture(n) as Texture2D : null;
      if (t == null) { sb.Append($"| {n}=NULO "); continue; }
      var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
      sb.Append($"| {n}={t.name} {t.width}x{t.height} fmt={t.format} gfx={t.graphicsFormat} mips={t.mipmapCount} stream={t.streamingMipmaps}");
      if (imp != null) sb.Append($" sRGB={imp.sRGBTexture} tipo={imp.textureType} pc={imp.GetPlatformTextureSettings("Standalone").format}");
      var rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
      Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
      var cp = new Texture2D(64, 64, TextureFormat.RGBA32, false, true); cp.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); cp.Apply(); RenderTexture.active = ant;
      Color s = Color.clear; foreach (var c in cp.GetPixels()) s += c; s /= 64 * 64;
      sb.Append($" GPU_media=({s.r:F2},{s.g:F2},{s.b:F2},{s.a:F2}) ");
      Object.DestroyImmediate(cp); RenderTexture.ReleaseTemporary(rt);
    }
    sb.Append($"| _Smoothness={m.GetFloat("_Smoothness"):F2} _BaseColor={m.GetColor("_BaseColor")} _GramaBase={m.GetFloat("_GramaBase"):F2}");
    return sb.ToString();
  }
}
