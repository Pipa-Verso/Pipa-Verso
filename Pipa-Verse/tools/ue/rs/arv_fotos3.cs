// R1 (20/10/2026): fotos em MODO DE EDIÇÃO (fora do Play) — câmera temporária só no editor, destruída no fim de cada foto.
// Lista: tools/agentes_20-10/R1/saida/unity/fotos_arv.txt  (nome;ex;ez;alt;tx;tz;alt_alvo;fov;orto) -> R1/fotos_unity/<nome>.png
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var R = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/"; var dir = R + "fotos_unity/"; Directory.CreateDirectory(dir);
  var ci = CultureInfo.InvariantCulture; int n = 0; string so = "TODAS";
  var arvs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterials.Any(m => m && (m.name.Contains("Folha") || m.name.Contains("folha") || m.name.Contains("Copa")))).ToArray(); var veg = Object.FindObjectsByType<PipaVerse.VegetacaoChao>(FindObjectsSortMode.None); var abs = Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsSortMode.None);
  float Chao(float x, float z) { return Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0; }
  foreach (var l in File.ReadAllLines(R + "saida/unity/fotos_arv.txt")) {
    var a = l.Split(';'); if (a.Length < 9) continue; if (so != "" && so != "TODAS" && !a[0].StartsWith(so)) continue;
    float F(int i) => float.Parse(a[i], ci);
    var eye = new Vector3(F(1), 0, F(2)); eye.y = Chao(eye.x, eye.z) + F(3); var alvo = new Vector3(F(4), 0, F(5)); alvo.y = Chao(alvo.x, alvo.z) + F(6);
    var go = new GameObject("_r1_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Vector3.up);
    if (F(8) > 0) { cam.orthographic = true; cam.orthographicSize = F(8) * 9f / 32f; } else cam.fieldOfView = F(7);
    cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500; cam.clearFlags = CameraClearFlags.Skybox;
    int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; foreach (var v in veg) v.enabled = !a[0].EndsWith("_semveg"); foreach (var v in abs) v.enabled = !a[0].EndsWith("_semab"); foreach (var r in arvs) r.enabled = !a[0].EndsWith("_semarv"); cam.Render(); foreach (var r in arvs) r.enabled = true; foreach (var v in veg) v.enabled = true; foreach (var v in abs) v.enabled = true;
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + a[0] + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); n++;
  }
  return "fotos " + n;
} }
