// 03/11/2026: foto em Play de um objeto achado pelo nome. Pedido em tools/ue/rs/foto_alvo.txt, uma linha por foto:
//   nome_da_foto;trecho_do_nome_do_objeto;distancia_m;altura_rel_m;angulo_graus(0 = de frente do objeto);fov
// Saída: production/qa/evidence/build-otimizada-2026-11-03/<nome>.png e o relatório devolvido (objeto achado, posição).
using UnityEngine; using System.IO; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
  var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/build-otimizada-2026-11-03/"; Directory.CreateDirectory(dir);
  var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/foto_alvo.txt")) {
    var a = l.Split(';'); if (a.Length < 6 || l.StartsWith("#")) continue;
    var alvo = todos.Where(t => t != null && t.name.ToLowerInvariant().Contains(a[1].ToLowerInvariant())).OrderBy(t => t.name.Length).FirstOrDefault();
    if (alvo == null) { sb.AppendLine(a[0] + ": NÃO ACHOU '" + a[1] + "'"); continue; }
    // centro pelo maior renderer do objeto (o pivô pode estar nos pés)
    var rs = alvo.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(alvo.position, Vector3.one);
    foreach (var r in rs) b.Encapsulate(r.bounds);
    float dist = float.Parse(a[2], ci), alt = float.Parse(a[3], ci), ang = float.Parse(a[4], ci), fov = float.Parse(a[5], ci);
    var centro = b.center + Vector3.up * alt;
    var frente = Quaternion.Euler(0, ang, 0) * alvo.forward; frente.y = 0; if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward; frente.Normalize();
    var olho = centro + frente * dist;
    var go = new GameObject("_foto_alvo_tmp"); var cam = go.AddComponent<Camera>();
    go.transform.position = olho; go.transform.rotation = Quaternion.LookRotation(centro - olho, Vector3.up);
    cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 2500;
    var main = Camera.main; if (main != null) { cam.cullingMask = main.cullingMask; cam.clearFlags = main.clearFlags; cam.backgroundColor = main.backgroundColor; }
    // pós-processamento como a câmera do jogo (exposição, cor, bloom): sem isso a foto não bate com o que o jogador vê
    var urpCam = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
    urpCam.renderPostProcessing = true;
    if (main != null) { var mu = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(main); urpCam.antialiasing = mu.antialiasing; urpCam.volumeLayerMask = mu.volumeLayerMask; }
    int W = 1280, H = 960; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(dir + a[0] + ".png", tx.EncodeToPNG());
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
    sb.AppendLine($"{a[0]}: '{alvo.name}' em {b.center}, tamanho {b.size}, {rs.Length} renderers");
  }
  return sb.ToString();
} }
