// T11_icones_mapa (21/10/2026, 3ª entrega; base: t11_mapa_real.cs da 2ª): foto em MODO DE EDIÇÃO do mapa REAL — o próprio GpsMapa.Configurar/Abrir/Atualizar
// (mesmo HUD 1280x720 do HudUI, nomes dos bairros, lista, botões), com os POIs do manifesto + marcadores de runtime
// (lojas/pista dos Pontos, minha casa, minha bike, marcadores de missão do marcadores.json). Câmeras e objetos temporários,
// apagados no fim; NÃO grava a cena. ARG = prefixo dos arquivos.
using UnityEngine; using UnityEditor; using UnityEngine.UI;
using System.Collections.Generic; using System.Reflection;
using Newtonsoft.Json.Linq;
using PipaVerse; using PipaVerse.UI;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T11_icones_mapa/provas3/";
  static void Salvar(Camera c, int w, int h, string f) {
    var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
    c.targetTexture = rt; c.Render();
    var antes = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG());
    RenderTexture.active = antes; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  static Vector3 PontoDe(JArray a) { float x = (float)a[0], z = (float)a[a.Count - 1]; return new Vector3(x, a.Count >= 3 ? (float)a[1] : 0f, z); }
  public static string Run() {
    string pre = "depois3"; string saida = "";
    GameObject raiz = null; FotoAerea foto = null; RenderTexture cap = null;
    var BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    try {
      var jogo = Object.FindFirstObjectByType<Jogo>();
      var m = JObject.Parse(jogo.manifesto.text); var pontos = (JObject)m["pontos"];
      var pois = new List<GpsMapa.Poi>();
      foreach (JObject p in (JArray)pontos["pois"]) { var a = (JArray)p["pos"]; pois.Add(new GpsMapa.Poi { id = (string)p["id"], nome = (string)p["name"], tipo = (string)p["tipo"], pos = new Vector3(-(float)a[0], (float)a[1], (float)a[2]) }); }
      var sprites = new Dictionary<string, Sprite>();
      foreach (var t in jogo.icones) if (t != null) sprites[t.name] = UIUtil.SpriteDe(t);
      raiz = new GameObject("t11_tmp_mapa"); raiz.hideFlags = HideFlags.DontSave;
      // ---- foto aérea: a MESMA classe do jogo; captura feita aqui (no Play ela usa a câmera dela por 2 quadros)
      foto = new FotoAerea(-1030, 235, -330, 615, 4096, raiz.transform);
      var cam = (Camera)typeof(FotoAerea).GetField("cam", BF).GetValue(foto);
      cap = new RenderTexture(foto.largura, foto.altura, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 }; cap.Create();
      cam.targetTexture = cap; cam.Render(); cam.targetTexture = null;
      Graphics.Blit(cap, foto.textura); foto.pronta = true;
      // tira os ganchos estáticos que o construtor pôs
      var tipoEv = typeof(System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera>);
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= (System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera>)System.Delegate.CreateDelegate(tipoEv, foto, typeof(FotoAerea).GetMethod("AntesDeRenderizar", BF));
      UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= (System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera>)System.Delegate.CreateDelegate(tipoEv, foto, typeof(FotoAerea).GetMethod("DepoisDeRenderizar", BF));
      // ---- HUD igual ao HudUI (1280x720, match 0,5), em ScreenSpaceCamera para poder renderizar fora do Play
      var gu = new GameObject("t11_cam_ui"); gu.transform.SetParent(raiz.transform, false); gu.transform.position = new Vector3(0, -6000, 0);
      var cu = gu.AddComponent<Camera>(); cu.orthographic = true; cu.cullingMask = 1 << 5; cu.clearFlags = CameraClearFlags.SolidColor; cu.backgroundColor = new Color(0.16f, 0.2f, 0.12f); cu.enabled = false;
      var gcan = new GameObject("t11_hud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); gcan.transform.SetParent(raiz.transform, false); gcan.layer = 5;
      var can = gcan.GetComponent<Canvas>(); can.renderMode = RenderMode.ScreenSpaceCamera; can.worldCamera = cu; can.planeDistance = 10;
      var sc = gcan.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
      var gps = raiz.AddComponent<GpsMapa>();
      gps.Configurar(can, foto, pois, (x, z) => 0f, sprites);
      // ---- marcadores de runtime, como no Play
      int nLojas = 0; var pts = GameObject.Find("Pontos");
      if (pts != null) foreach (Transform t in pts.transform) {
        string id = t.name; bool bikes = id.StartsWith("loja_bikes_"), sk = id.StartsWith("loja_skate_"), pista = id.StartsWith("pista_skate_");
        if (!bikes && !sk && !pista) continue;
        gps.Marcador(id, bikes ? "Reelo Bikes" : sk ? "Reelo Skate" : "Pista de skate", pista ? "lazer" : "loja", t.position, bikes ? "loja_bikes" : sk ? "loja_skate" : "pista_skate"); nLojas++;
      }
      var casa = new Vector3(-39.69f, 0.3f, 55.4f);
      gps.Marcador("minha_casa", "Minha casa", "ponto", casa, "minha_casa");
      gps.Marcador("minha_bike", "Minha bike", "pessoa", casa + new Vector3(2, 0, 3), "minha_bike");
      var ph = new Dictionary<string, Vector3>();
      foreach (var kv in JObject.Parse(Resources.Load<TextAsset>("Historia/pontos").text)) if (kv.Value is JArray pa) ph[kv.Key] = PontoDe(pa);
      int nMis = 0;
      foreach (JObject mk in (JArray)JObject.Parse(Resources.Load<TextAsset>("Historia/marcadores").text)["marcadores"]) {
        var req = mk["requer"].ToString(); string tipo = (string)mk["tipo"];
        if (!(req.Contains("cap02") || tipo == "secundaria")) continue;   // um save no Cap. 3: 3.1–3.3 + secundárias
        var onde = mk["pos"] ?? mk["ponto"]; Vector3 pos;
        if (onde is JArray oa) pos = PontoDe(oa); else if (onde != null && ph.TryGetValue((string)onde, out var pp)) pos = pp; else continue;
        gps.MarcadorMissao((string)mk["id"], (string)mk["titulo"], tipo, pos, (string)mk["letra"]); nMis++;
      }
      saida += $"pois={pois.Count} lojas/pista={nLojas} missoes={nMis}\n";
      int W = 2560, H = 1440;
      var jog = ph.ContainsKey("calcada_digo") ? ph["calcada_digo"] : casa;
      System.Action<Vector3, float> desenhar = (pl, yaw) => { Canvas.ForceUpdateCanvases(); gps.Atualizar(new GpsMapa.Estado { player = pl, yaw = yaw }); Canvas.ForceUpdateCanvases(); };
      // 1) mapa grande inteiro
      gps.Abrir(true); desenhar(jog, 0f); desenhar(jog, 0f);
      Salvar(cu, W, H, PASTA + pre + "_mapa_grande.png"); saida += pre + "_mapa_grande.png\n";
      saida += Medir(raiz, gps, foto, "zoom1");
      // 2) zoom nos bairros apontados (Vila, Centro, Laje Nova, Arena)
      var bairros = new (string, Vector3)[] { ("vila", new Vector3(-2f, 0, -18f)), ("centro", new Vector3(371f, 0, 400f)), ("laje", new Vector3(-10f, 0, 330f)), ("arena", new Vector3(371f, 0, -20f)) };
      foreach (var (n, c) in bairros) {
        gps.ZoomNoCentro(1f / 10f); gps.ZoomNoCentro(2.5f); gps.CentrarEm(c); desenhar(jog, 0f);
        Salvar(cu, W, H, PASTA + pre + "_zoom_" + n + ".png"); saida += pre + "_zoom_" + n + ".png zoom=" + gps.Zoom + " " + Medir(raiz, gps, foto, "zoom_" + n);
      }
      gps.ZoomNoCentro(1f / 10f);
      // 3) minimapa com o jogador no meio de cada bairro (norte para cima)
      gps.Abrir(false);
      foreach (var (n, c) in bairros) {
        // jogador no meio dos lugares do bairro (média dos POIs a até 90 m do centro do bairro)
        var soma = Vector3.zero; int k = 0;
        foreach (var q in pois) if (new Vector2(q.pos.x - c.x, q.pos.z - c.z).magnitude < 90f) { soma += q.pos; k++; }
        var pl = k > 0 ? soma / k : c;
        desenhar(pl, 0f); desenhar(pl, 0f);
        Salvar(cu, W, H, PASTA + pre + "_mini_" + n + ".png"); saida += pre + "_mini_" + n + ".png " + MedirMini(raiz) + "\n";
      }
    } catch (System.Exception e) { saida += "ERRO " + e; }
    finally {
      if (raiz != null) Object.DestroyImmediate(raiz);
      if (foto != null && foto.textura != null) { foto.textura.Release(); Object.DestroyImmediate(foto.textura); }
      if (cap != null) { cap.Release(); Object.DestroyImmediate(cap); }
    }
    return saida;
  }
  // medição no mapa grande: ícones de lugar visíveis, círculos (aro/fundo) ligados, ícones prontos (IconesMapaCor) x fallback,
  // menor distância entre centros, pares a < 26 px (encostando), ícones sobre o nome de um bairro, maior desvio do lugar real
  static string Medir(GameObject raiz, GpsMapa gps, FotoAerea foto, string rot) {
    var marcas = raiz.transform.Find("t11_hud/mapa/painel/wrap/moldura/foto/marcas");
    var fotoRt = (RectTransform)raiz.transform.Find("t11_hud/mapa/painel/wrap/moldura/foto");
    if (marcas == null) return "sem marcas\n";
    var pois = (List<GpsMapa.Poi>)typeof(GpsMapa).GetField("pois", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gps);
    var r = fotoRt.rect; float kx = r.width / foto.largura, ky = r.height / foto.altura;
    var vis = new List<RectTransform>(); int circ = 0, pronto = 0, fallback = 0; float desvio = 0f;
    for (int i = 0; i < marcas.childCount; i++) {
      var t = marcas.GetChild(i);
      if (!t.gameObject.activeSelf) continue;
      var ic = t.GetChild(1).GetComponent<Image>();
      bool ico = ic.enabled, letra = t.GetChild(3).GetComponent<Text>().text.Length > 0;
      bool aro = t.GetComponent<Image>().enabled, fundo = t.GetChild(0).GetComponent<Image>().enabled;
      if (!(ico || letra) || t.GetChild(2).gameObject.activeSelf) continue;   // só ícones de lugar
      vis.Add((RectTransform)t); if (aro || fundo) circ++;
      if (ico) { if (ic.sprite != null && ic.sprite.texture.name.Contains("__")) pronto++; else fallback++; }
      if (i < pois.Count) { var px = foto.ParaPixel(pois[i].pos); var real = new Vector2(px.x * kx - r.width / 2f, r.height / 2f - px.y * ky); desvio = Mathf.Max(desvio, Vector2.Distance(real, ((RectTransform)t).anchoredPosition)); }
    }
    int sob = 0; float menor = 999;
    for (int i = 0; i < vis.Count; i++) for (int j = i + 1; j < vis.Count; j++) { float d = Vector2.Distance(vis[i].anchoredPosition, vis[j].anchoredPosition); if (d < menor) menor = d; if (d < 26f) sob++; }
    int sobSeta = 0;
    foreach (Transform t in marcas) if (t.gameObject.activeSelf && t.GetChild(2).gameObject.activeSelf) foreach (var v in vis) { var d = v.anchoredPosition - ((RectTransform)t).anchoredPosition; if (Mathf.Abs(d.x) < 20.5f && Mathf.Abs(d.y) < 20.5f) sobSeta++; }
    int sobNome = 0; string quais = "";
    foreach (Transform b in fotoRt) {
      if (!b.name.StartsWith("bairro_")) continue;
      var tx = b.GetComponent<Text>(); var c = ((RectTransform)b).anchoredPosition; float hx = tx.preferredWidth / 2f, hy = 8f;
      foreach (var v in vis) { var d = v.anchoredPosition - c; if (Mathf.Abs(d.x) < hx + 11f && Mathf.Abs(d.y) < hy + 11f) { sobNome++; quais += b.name + " "; } }
    }
    return $"[{rot}] icones_lugar={vis.Count} com_circulo={circ} prontos(IconesMapaCor)={pronto} sem_pronto={fallback} menor_dist={menor:F1}px pares<26px={sob} icone_sobre_nome={sobNome} {quais}icone_sob_seta_jogador={sobSeta} desvio_max={desvio:F1}px\n";
  }
  // minimapa: ícones de lugar visíveis, círculos, prontos, menor distância, fora do aro (raio > 74 px)
  static string MedirMini(GameObject raiz) {
    var marcas = raiz.transform.Find("t11_hud/minimapa/giro/marcas");
    if (marcas == null) return "sem marcas";
    var vis = new List<RectTransform>(); int circ = 0, pronto = 0, fora = 0, sobSetaM = 0;
    foreach (Transform t in marcas) {
      if (!t.gameObject.activeSelf) continue;
      var ic = t.GetChild(1).GetComponent<Image>();
      bool ico = ic.enabled, letra = t.GetChild(3).GetComponent<Text>().text.Length > 0;
      if (!(ico || letra) || t.GetChild(2).gameObject.activeSelf) continue;
      vis.Add((RectTransform)t);
      if (t.GetComponent<Image>().enabled || t.GetChild(0).GetComponent<Image>().enabled) circ++;
      if (ico && ic.sprite != null && ic.sprite.texture.name.Contains("__")) pronto++;
      if (((RectTransform)t).anchoredPosition.magnitude > 74.01f) fora++;
      { var q = ((RectTransform)t).anchoredPosition; if (Mathf.Abs(q.x) < 15.4f && Mathf.Abs(q.y) < 15.4f) sobSetaM++; }
    }
    float menor = 999; for (int i = 0; i < vis.Count; i++) for (int j = i + 1; j < vis.Count; j++) menor = Mathf.Min(menor, Vector2.Distance(vis[i].anchoredPosition, vis[j].anchoredPosition));
    return $"[mini] icones={vis.Count} com_circulo={circ} prontos={pronto} menor_dist={menor:F1}px fora_do_aro={fora} sob_seta_jogador={sobSetaM}";
  }
}
