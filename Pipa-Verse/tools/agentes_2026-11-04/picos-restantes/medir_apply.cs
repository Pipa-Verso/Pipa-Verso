// agente E: em Play, quanto custa cada passo do "mipmaps pelo Apply" (sem RT, sem câmera)
using UnityEngine; using System.Diagnostics; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder(); var sw = new Stopwatch(); var px = new Color32[1024 * 1024];
    for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)i, (byte)(i >> 8), (byte)(i >> 3), 255);
    for (int k = 0; k < 4; k++) {
      sw.Restart(); var t = new Texture2D(1024, 1024, TextureFormat.RGBA32, true, false); double a = sw.Elapsed.TotalMilliseconds;
      sw.Restart(); t.SetPixels32(px); double b = sw.Elapsed.TotalMilliseconds;
      sw.Restart(); t.Apply(true, false); double c = sw.Elapsed.TotalMilliseconds;
      sw.Restart(); Object.DestroyImmediate(t); double d = sw.Elapsed.TotalMilliseconds;
      sw.Restart(); var u = new Texture2D(256, 256, TextureFormat.RGBA32, false, false); u.SetPixelData(new Color32[65536], 0); u.Compress(false); double e = sw.Elapsed.TotalMilliseconds;
      sw.Restart(); Object.DestroyImmediate(u); double f = sw.Elapsed.TotalMilliseconds;
      sb.AppendLine($"criar {a:F1} set {b:F1} apply {c:F1} destroy {d:F1} | ladrilho {e:F1} destroy {f:F1}");
    }
    return sb.ToString();
  }
}
