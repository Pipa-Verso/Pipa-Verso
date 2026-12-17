using UnityEngine; using UnityEngine.UI; using PipaVerse.UI;
// T21 (21/10/2026) — SÓ FOTO, fora do Play: monta, num Canvas temporário (HideAndDontSave, apagado no fim), o quadro da prévia
// da barbearia com as MESMAS funções e medidas do CriacaoGenies (Pv.Cartao 496x616 raio 28 + prévia 480x600) e fotografa
// ANTES (prévia solta, cantos retos) e DEPOIS (prévia dentro da máscara arredondada, raio 20). A imagem da prévia é o print do
// Eduardo (recortado). Nada da cena é alterado nem salvo.
public static class Script { public static string Run() {
  string pasta = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T21_barbearia_quadro_toalha/provas/";
  var png = System.IO.File.ReadAllBytes("C:/Users/Usuário/Pictures/Screenshots/Captura de tela 2026-10-21 120636.png");
  var tex = new Texture2D(2, 2); tex.LoadImage(png);
  // só a imagem de dentro da moldura do print (56..970 x 45..1188, origem em cima)
  int x0 = 56, x1 = 970, yTop = 45, yBot = 1188; int w = x1 - x0, h = yBot - yTop;
  var dentro = new Texture2D(w, h); dentro.SetPixels(tex.GetPixels(x0, tex.height - yBot, w, h)); dentro.Apply();
  string saida = "";
  foreach (var depois in new[] { false, true }) {
    var cg = new GameObject("t21_cam_tmp"); cg.hideFlags = HideFlags.HideAndDontSave; cg.transform.position = new Vector3(0, -5000, 0);
    var cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f); cam.cullingMask = 1 << 5; cam.orthographic = true;
    var rt = new RenderTexture(700, 820, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
    var cv = new GameObject("t21_canvas_tmp", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); cv.hideFlags = HideFlags.HideAndDontSave; cv.layer = 5;
    var canvas = cv.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 5;
    var raiz = (Transform)cv.transform;
    var moldura = Pv.Cartao(raiz, "moldura_previa", Pv.Creme, 28f, 7f);
    UIUtil.Ancorar(moldura, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(496, 616));
    var pgo = new GameObject("preview", typeof(RectTransform), typeof(RawImage));
    var prev = pgo.GetComponent<RawImage>(); prev.texture = dentro;
    if (depois) {
      var mascara = Pv.Arredondado(raiz, "mascara_previa", Color.white, 20f);
      mascara.gameObject.AddComponent<Mask>().showMaskGraphic = false;
      UIUtil.Ancorar(mascara.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(480, 600));
      pgo.transform.SetParent(mascara.rectTransform, false); UIUtil.Esticar(prev.rectTransform);
    } else {
      pgo.transform.SetParent(raiz, false);
      UIUtil.Ancorar(prev.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(480, 600));
    }
    foreach (var t in cv.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = 5; t.gameObject.hideFlags = HideFlags.HideAndDontSave; }
    Canvas.ForceUpdateCanvases(); cam.Render();
    RenderTexture.active = rt; var o = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); o.Apply();
    // medição: pixel do canto da prévia (2 px para dentro do canto de cima à esquerda) — antes = imagem; depois = creme da moldura
    int cx = rt.width / 2 - 240 + 2, cy = rt.height / 2 + 300 - 2; var cor = o.GetPixel(cx, cy);
    var f = pasta + (depois ? "depois" : "antes") + "_quadro_previa.png"; System.IO.File.WriteAllBytes(f, o.EncodeToPNG());
    saida += f + " canto=" + cor + "\n";
    RenderTexture.active = null; cam.targetTexture = null;
    Object.DestroyImmediate(cv); Object.DestroyImmediate(cg); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(o);
  }
  Object.DestroyImmediate(tex); Object.DestroyImmediate(dentro);
  return saida;
}}
