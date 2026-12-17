// 29/10: exporta para PNG (só leitura) as texturas do rosto do Genies para a prévia do Digo no Blender
using UnityEngine; using UnityEditor;
public static class Script {
  static string Salvar(string caminho, string nome) {
    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho); if (t == null) return nome + ": não achei; ";
    var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); c.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); c.Apply();
    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
    System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex");
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/digo_genies/tex/" + nome + ".png", c.EncodeToPNG());
    Object.DestroyImmediate(c); return nome + $" {t.width}x{t.height}; ";
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var T = "Assets/PipaVerse/AvatarProprio/Texturas/";
    return Salvar(T + "860f468e9ec51508.eyebrows-0001-default_lock01_skin0000_AlbedoTransparency.asset", "sobrancelha")
      + Salvar("Assets/PipaVerse/AvatarProprio/Shaders/Shaders/Dependencies/Assets/iris_RGBShadow.png", "iris")
      + Salvar(T + "Pacote/eyes_pupil_default.png", "pupila");
  }
}
