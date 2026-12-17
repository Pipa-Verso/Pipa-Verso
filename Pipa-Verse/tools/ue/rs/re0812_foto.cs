// [09/12/2026] fotos da rede 0812 no editor (fora do Play): câmera temporária -> PNG em production/qa/evidence/rede-eletrica-2026-12-09/
using UnityEngine; using System.IO;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/rede-eletrica-2026-12-09/";
  static void Foto(string nome, Vector3 pos, Vector3 alvo, float fov = 50f) {
    var go = new GameObject("_cam_re0812"); go.hideFlags = HideFlags.HideAndDontSave;
    var c = go.AddComponent<Camera>(); c.fieldOfView = fov; c.nearClipPlane = 0.1f; c.farClipPlane = 1500f;
    go.transform.position = pos; go.transform.LookAt(alvo);
    var rt = new RenderTexture(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    File.WriteAllBytes(D + nome + ".png", t.EncodeToPNG());
    RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
  }
  public static string Run() {
    var a = System.Environment.GetEnvironmentVariable("RE_FOTOS") ?? "patamar";
    foreach (var l in File.ReadAllLines(D + "_fotos.txt")) {
      var s = l.Split(';'); if (s.Length < 7 || l.StartsWith("#")) continue;
      Foto(s[0], new Vector3(float.Parse(s[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(s[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(s[3], System.Globalization.CultureInfo.InvariantCulture)),
                 new Vector3(float.Parse(s[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(s[5], System.Globalization.CultureInfo.InvariantCulture), float.Parse(s[6], System.Globalization.CultureInfo.InvariantCulture)));
    }
    return "ok " + string.Join(",", Directory.GetFiles(D, "*.png"));
  }
}
