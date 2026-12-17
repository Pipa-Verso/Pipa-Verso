// [19/10/2026] Fotos em Play de pontos dados (@ARG@ = "nome:x,y,z,giro,alt,dist;..."), câmera movida só no render, meio-dia,
// canvas e UI Toolkit escondidos durante as fotos e devolvidos no fim. Saída: tools/mapeamento/fotos_pontos/.
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Collections; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (!j) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/mapeamento/fotos_pontos/"; System.IO.Directory.CreateDirectory(F);
    if (System.IO.File.Exists(F + "pronto.txt")) System.IO.File.Delete(F + "pronto.txt");
    var pts = "@ARG@".Split(';').Where(s => s.Contains(':')).Select(s => { var a = s.Split(':'); var v = a[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return (a[0], new Vector3(v[0], v[1], v[2]), v[3], v[4], v[5]); }).ToList();
    IEnumerator Rot() {
      var canv = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled).ToList(); foreach (var c in canv) c.enabled = false;
      var docs = Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None).Where(d => d.rootVisualElement != null).ToList();
      var disp = docs.Select(d => d.rootVisualElement.style.display).ToList(); foreach (var d in docs) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
      float h0 = PipaVerse.CicloDiaNoite.Hora; Vector3 pos = Vector3.zero; Quaternion rot = Quaternion.identity;
      System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
      RenderPipelineManager.beginCameraRendering += cb;
      foreach (var (nome, p, giro, alt, dist) in pts) {
        PipaVerse.CicloDiaNoite.DefinirHora(11f);
        var d = Quaternion.Euler(0, giro, 0) * Vector3.forward; pos = p - d * dist + Vector3.up * alt; rot = Quaternion.LookRotation(p + d * (alt < 4 ? 6f : 0f) - pos);
        yield return new WaitForSeconds(1.5f); yield return new WaitForEndOfFrame();
        var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + nome + ".jpg", tx.EncodeToJPG(90)); Object.Destroy(tx);
      }
      RenderPipelineManager.beginCameraRendering -= cb; PipaVerse.CicloDiaNoite.DefinirHora(h0);
      foreach (var c in canv) if (c) c.enabled = true;
      for (int i = 0; i < docs.Count; i++) if (docs[i] && docs[i].rootVisualElement != null) docs[i].rootVisualElement.style.display = disp[i];
      System.IO.File.WriteAllText(F + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "fotos iniciadas: " + pts.Count;
  }
}
