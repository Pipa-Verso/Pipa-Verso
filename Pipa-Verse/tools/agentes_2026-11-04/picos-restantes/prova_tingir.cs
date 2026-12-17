// 04/11/2026 agente E (picos-restantes): prova com o código REAL do TingirRoupas (por reflexão), fora do Play.
// Para algumas texturas de roupa do projeto: lê os pixels, roda o Calcular (tingimento + trama) e faz a textura final pelo
// caminho antigo (Criar: Apply+Compress no quadro) e pelo novo (CriarSemTravar: mipmaps na thread + ladrilhos).
// Conta os bytes diferentes em todos os níveis e grava prints (antes | depois | diferença x16) em prints/.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/picos-restantes/";
  public static string Run() {
    var sb = new StringBuilder();
    var tT = System.Type.GetType("PipaVerse.Avatares.TingirRoupas, Assembly-CSharp");
    var bf = BindingFlags.NonPublic | BindingFlags.Static;
    var mLer = tT.GetMethod("Ler", bf); var mCalc = tT.GetMethod("Calcular", bf); var mProvar = tT.GetMethod("Provar", bf);
    // texturas de roupa dos avatares offline (mesmo tipo das da Genies), com e sem tinta, com e sem tecido
    var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/TexturasGlb" });
    var casos = new List<(string tecido, bool pintar, Color cor, bool brancos)> {
      ("malha", true, new Color(0.8f, 0.15f, 0.12f), false), ("jeans", false, Color.white, false), ("xadrez", true, new Color(0.2f, 0.3f, 0.6f), true), ("trico", true, new Color(0.9f, 0.8f, 0.3f), false) };
    int k = 0;
    foreach (var g in guids) {
      var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
      if (tex == null || tex.width < 512) continue;
      var caso = casos[k % casos.Count];
      var alb = Ler(tex, false);
      var nrm = Ler(tex, true);   // a mesma textura como "normal": exercita o caminho dos dados
      var args = new object[] { alb, nrm, caso.pintar, caso.cor, caso.brancos, null, caso.tecido, 1.4f / 1024f, null, null, false };
      mCalc.Invoke(null, args);
      var saiA = (Color32[])args[8]; var saiN = (Color32[])args[9];
      foreach (var (px, normal, rot) in new[] { (saiA, false, "cor"), (saiN, true, "normal") }) {
        if (px == null) continue;
        var pa = new object[] { px, normal, null, null };
        var r = (string)mProvar.Invoke(null, pa);
        var antiga = (Texture2D)pa[2]; var nova = (Texture2D)pa[3];
        sb.AppendLine($"{tex.name} [{caso.tecido}{(caso.pintar ? " tingido" : "")}] {rot}: {r}");
        if (antiga != null && nova != null) {
          Print(antiga, nova, PASTA + $"prints/tingir_{k}_{caso.tecido}_{rot}.png");
          Object.DestroyImmediate(antiga); Object.DestroyImmediate(nova);
        }
      }
      if (++k >= 4) break;
    }
    System.IO.File.WriteAllText(PASTA + "medidas/prova_tingir.txt", sb.ToString());
    return sb.ToString();
  }
  // cópia do TingirRoupas.Ler com DestroyImmediate (fora do Play)
  static Color32[] Ler(Texture src, bool dados) {
    bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB);
    var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    var antes = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = rt;
    var tmp = new Texture2D(1024, 1024, TextureFormat.RGBA32, false, !srgb);
    tmp.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0, false);
    RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
    var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
  }
  // antes | depois | |diferença| x16 (preto = idêntico), em 512 para o arquivo não ficar enorme (mip 1, também comparado byte a byte)
  static void Print(Texture2D a, Texture2D b, string arq) {
    int m = 1; int w = Mathf.Max(1, a.width >> m), h = Mathf.Max(1, a.height >> m);
    var pa = a.GetPixels32(m); var pb = b.GetPixels32(m);
    var o = new Texture2D(w * 3, h, TextureFormat.RGBA32, false);
    var po = new Color32[w * 3 * h];
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
      var A = pa[y * w + x]; var B = pb[y * w + x]; A.a = B.a = 255;
      po[y * w * 3 + x] = A; po[y * w * 3 + w + x] = B;
      po[y * w * 3 + 2 * w + x] = new Color32((byte)Mathf.Min(255, 16 * Mathf.Abs(A.r - B.r)), (byte)Mathf.Min(255, 16 * Mathf.Abs(A.g - B.g)), (byte)Mathf.Min(255, 16 * Mathf.Abs(A.b - B.b)), 255);
    }
    o.SetPixels32(po); o.Apply();
    System.IO.File.WriteAllBytes(arq, o.EncodeToPNG());
    Object.DestroyImmediate(o);
  }
}
