using UnityEngine; using UnityEngine.UI; using System.Reflection;
// T21 (21/10/2026, 2ª) — SÓ FOTO em modo de edição: o quadro da prévia da barbearia montado com AS MESMAS chamadas de
// CriacaoGenies.Configurar (moldura Pv.Cartao, máscara Pv.Arredondado + Mask, RawImage esticada, e os cantos suaves novos
// CriacaoGenies.CantosSuaves), num Canvas 1280x720 desenhado a 2560x1440 (2 px por unidade, como o print do Eduardo).
// A imagem dentro do quadro é o render do jogo da barbearia (provas2/previa_grande_q000.png, avatar do Eduardo com a capa).
// ANTES = só o Mask (1ª entrega, cantos em degraus); DEPOIS = Mask + cantos suaves. Tudo temporário, apagado no fim.
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T21_barbearia_quadro_toalha/provas2/";
  public static string Run() {
    string res = ""; var lixo = new System.Collections.Generic.List<Object>();
    try {
      var tex = new Texture2D(2, 2); tex.LoadImage(System.IO.File.ReadAllBytes(P + "previa_grande_q000.png")); lixo.Add(tex);
      foreach (var depois in new[] { false, true }) {
        var cg = new GameObject("t21_uicam_tmp"); cg.hideFlags = HideFlags.HideAndDontSave; lixo.Add(cg);
        var cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.gray; cam.cullingMask = 1 << 5; cam.orthographic = true;
        var rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32); lixo.Add(rt); cam.targetTexture = rt;
        cg.transform.position = new Vector3(0, -5000, 0);
        var cv = new GameObject("t21_canvas_tmp", typeof(Canvas), typeof(CanvasScaler)); cv.hideFlags = HideFlags.HideAndDontSave; lixo.Add(cv); cv.layer = 5;
        var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
        var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
        // --- mesmas linhas de CriacaoGenies.Configurar
        var raiz = PipaVerse.UI.UIUtil.Painel(canvas.transform, "criacao_genies", PipaVerse.UI.Pv.Papel);
        PipaVerse.UI.UIUtil.Esticar(raiz);
        var molduraPrev = PipaVerse.UI.Pv.Cartao(raiz, "moldura_previa", PipaVerse.UI.Pv.Creme, 28f, 7f);
        PipaVerse.UI.UIUtil.Ancorar(molduraPrev, new Vector2(0.5f, 0.5f), new Vector2(-250, -8), new Vector2(496, 616));
        var mascaraPrev = PipaVerse.UI.Pv.Arredondado(raiz, "mascara_previa", Color.white, 20f);
        mascaraPrev.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        PipaVerse.UI.UIUtil.Ancorar(mascaraPrev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-250, -8), new Vector2(480, 600));
        var pgo = new GameObject("preview", typeof(RectTransform), typeof(RawImage));
        pgo.transform.SetParent(mascaraPrev.rectTransform, false);
        var preview = pgo.GetComponent<RawImage>(); preview.texture = tex;
        PipaVerse.UI.UIUtil.Esticar(preview.rectTransform);
        if (depois) typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("CantosSuaves", BindingFlags.NonPublic | BindingFlags.Static)
                      .Invoke(null, new object[] { raiz, new Vector2(-250, -8), new Vector2(480, 600), 20f, PipaVerse.UI.Pv.Creme });
        foreach (var t in cv.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = 5; t.gameObject.hideFlags = HideFlags.HideAndDontSave; }
        Canvas.ForceUpdateCanvases(); cam.Render(); Canvas.ForceUpdateCanvases(); cam.Render();
        RenderTexture.active = rt; var o = new Texture2D(2560, 1440, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, 2560, 1440), 0, 0); o.Apply(); RenderTexture.active = null;
        var arq = P + (depois ? "ui_quadro_depois.png" : "ui_quadro_antes.png"); System.IO.File.WriteAllBytes(arq, o.EncodeToPNG()); Object.DestroyImmediate(o);
        res += arq + "\n";
        cam.targetTexture = null; Object.DestroyImmediate(cv); lixo.Remove(cv);
      }
    } catch (System.Exception e) { res += "ERRO " + e; }
    finally { foreach (var l in lixo) if (l != null) Object.DestroyImmediate(l); }
    return res;
  }
}
