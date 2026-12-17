// agente C2 04/11: renderiza um quadrado com o material original (telha_cinza, reboco laranja) em vista rasante, para conferir a calibração.
using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    var mats = Resources.FindObjectsOfTypeAll<Material>().Where(m => m.name == "telha_cinza" || m.name == "tri_reboco_f14727_0.95_0.8_n").GroupBy(m => m.name).Select(g => g.First()).ToArray();
    var dist = AssetDatabase.LoadAssetAtPath<Material>("Assets/WebGerado/Setores/SetorDistante.mat");
    bool nev = RenderSettings.fog; RenderSettings.fog = false;
    var go = GameObject.CreatePrimitive(PrimitiveType.Quad); go.hideFlags = HideFlags.DontSave; Object.DestroyImmediate(go.GetComponent<Collider>());
    var camGo = new GameObject("_c") { hideFlags = HideFlags.DontSave }; var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = 0.3f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.01f; cam.farClipPlane = 10;
    var rt = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var tx = new Texture2D(64, 64, TextureFormat.RGBA32, false);
    var sol = RenderSettings.sun; sb.AppendLine($"sol {(sol ? sol.name + " " + sol.color + " i=" + sol.intensity + " dir=" + sol.transform.forward : "nenhum")} ambiente {RenderSettings.ambientMode} {RenderSettings.ambientLight}");
    foreach (var m in mats) {
      foreach (var (nome, rot) in new[] { ("chao", Quaternion.Euler(90, 0, 0)), ("parede_sul", Quaternion.Euler(0, 0, 0)), ("parede_norte", Quaternion.Euler(0, 180, 0)) }) {
        go.transform.SetPositionAndRotation(new Vector3(290, 60, -110), rot);
        foreach (var ang in new[] { 0f, 65f }) {
          var n = rot * Vector3.back; var lado = rot * Vector3.up;
          var dir = Quaternion.AngleAxis(ang, Vector3.Cross(n, lado)) * n;
          camGo.transform.position = go.transform.position + dir * 2f; camGo.transform.LookAt(go.transform.position, lado);
          go.GetComponent<MeshRenderer>().sharedMaterial = m;
          cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); tx.Apply(); RenderTexture.active = null;
          var c = tx.GetPixels32().Where(p => p.r + p.g + p.b > 0).Select(p => (Color)p).ToArray();
          var med = c.Length == 0 ? Color.black : new Color(c.Average(p => p.r), c.Average(p => p.g), c.Average(p => p.b));
          File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/web/prints/setores/calib_{m.name.Substring(0, 8)}_{nome}_{ang}.png", tx.EncodeToPNG());
          sb.AppendLine($"{m.name} {nome} ângulo {ang}: média sRGB {med} ({c.Length} px)");
        }
      }
    }
    RenderSettings.fog = nev; cam.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); rt.Release();
    return sb.ToString();
  }
}
