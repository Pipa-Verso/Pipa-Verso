// 18/11/2026 tarefa 3: cópia do t1_foto_instrucao (11/11) para a dica de canto nova.
// 11/11/2026 (tarefa 1, cartão "como comprar" das lojas): foto do cartão REAL (PipaVerse.UI.InstrucaoLoja) em MODO DE EDIÇÃO,
// numa cena de prévia separada (EditorSceneManager.NewPreviewScene: nada entra na ReeloCity, nada é salvo). Recusa em Play.
// Canvas 1280x720 (a mesma referência do HUD), fundo azul da sala da Reelo Pipas, PNG em production/qa/evidence/pedidos_2026-11-18/t3/previa/.
using UnityEngine; using UnityEngine.UI; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t3/previa/";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado: play/compilando";
    System.IO.Directory.CreateDirectory(SAIDA);
    var cfg = PipaVerse.UI.ConfigInstrucaoLoja.Carregar();
    var log = "config=" + cfg.name + " seg=" + cfg.segundosNaTela + " vezes=" + cfg.vezesPorLoja + " tecla=" + cfg.teclaAjuda + "\n";
    var casos = new[] { ("pipas", 0), ("pipas", 1), ("pipas", 2), ("roupas", 0), ("barbearia", 0), ("barbearia", 1), ("bicicletaria", 0), ("skate", 0) };
    foreach (var (loja, modo) in casos) log += Foto(cfg, loja, modo) + "\n";
    return log;
  }
  static string Foto(PipaVerse.UI.ConfigInstrucaoLoja cfg, string loja, int modo) {
    var cena = EditorSceneManager.NewPreviewScene();
    RenderTexture rt = null; Texture2D tex = null;
    try {
      var camGo = new GameObject("cam_previa_t3"); SceneManager_Mover(camGo, cena);
      var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor;
      cam.backgroundColor = new Color(0.20f, 0.42f, 0.78f); cam.orthographic = true; cam.cullingMask = ~0;
      rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
      var cgo = new GameObject("canvas_previa_t3", typeof(Canvas), typeof(CanvasScaler)); SceneManager_Mover(cgo, cena);
      var cv = cgo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 1f;
      var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
      // painel laranja da parede e o balcão, só para dar o contexto de cor da sala da foto do Eduardo
      Bloco(cv.transform, new Color(0.96f, 0.55f, 0.18f), new Vector2(0.18f, 0.30f), new Vector2(0.82f, 0.62f));
      Bloco(cv.transform, new Color(0.93f, 0.47f, 0.12f), new Vector2(0.25f, 0.0f), new Vector2(0.75f, 0.22f));
      var go = new GameObject("jogo_previa_t3"); SceneManager_Mover(go, cena);
      var ins = go.AddComponent<PipaVerse.UI.InstrucaoLoja>();
      ins.modoForcado = modo;
      ins.Configurar(cv, null, cfg);
      ins.Mostrar(loja, true);
      var cgp = ins.Cartao.GetComponent<CanvasGroup>(); if (cgp != null) cgp.alpha = 1f;   // o fade só anda no Update (Play)
      Canvas.ForceUpdateCanvases();
      cam.Render();
      RenderTexture.active = rt;
      tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
      RenderTexture.active = null;
      string nome = $"instrucao_{loja}_{(modo == 0 ? "teclado" : modo == 1 ? "controle" : "toque")}.png";
      System.IO.File.WriteAllBytes(SAIDA + nome, tex.EncodeToPNG());
      var c = ins.Cartao;
      // medição: todo texto dentro do papel (cartão) — retângulo de cada Text contra o do cartão
      var rc = Ret(c); int fora = 0; string pior = "";
      foreach (var t in c.GetComponentsInChildren<Text>(true)) {
        var r = Ret(t.rectTransform); float pref = t.preferredHeight;
        if (r.xMin < rc.xMin - 0.5f || r.xMax > rc.xMax + 0.5f || r.yMin < rc.yMin - 0.5f || r.yMax > rc.yMax + 0.5f || pref > t.rectTransform.rect.height + 1.5f) { fora++; pior += t.name + " "; }
      }
      return $"{nome}: cartão {c.sizeDelta.x:0}x{c.sizeDelta.y:0} (tela 1280x720), textos fora do papel/cortados={fora} {pior}";
    } finally {
      if (RenderTexture.active == rt) RenderTexture.active = null;
      if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
      if (tex != null) Object.DestroyImmediate(tex);
      EditorSceneManager.ClosePreviewScene(cena);
    }
  }
  static void SceneManager_Mover(GameObject g, UnityEngine.SceneManagement.Scene s) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, s);
  static void Bloco(Transform pai, Color cor, Vector2 min, Vector2 max) {
    var g = new GameObject("bloco", typeof(RectTransform), typeof(Image)); g.transform.SetParent(pai, false);
    var r = (RectTransform)g.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; g.GetComponent<Image>().color = cor; }
  static Rect Ret(RectTransform r) { var w = new Vector3[4]; r.GetWorldCorners(w); return new Rect(w[0].x, w[0].y, w[2].x - w[0].x, w[2].y - w[0].y); }
}
