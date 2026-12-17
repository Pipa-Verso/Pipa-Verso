using UnityEngine; using UnityEditor;
// T01 (21/10): foto em MODO DE EDIÇÃO da foto no chão do quarto do Prólogo (câmera temporária; sala ligada só durante o render e
// devolvida ao estado anterior; NÃO salva a cena).
public static class Script { public static string Run() {
  GameObject raiz = null; foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g.name == "Interiores" && g.scene.IsValid()) { raiz = g; break; }
  var sala = raiz.transform.Find("Interior_prologo_adulto"); bool ativa = sala.gameObject.activeSelf; bool raizAtiva = raiz.activeSelf;
  raiz.SetActive(true); sala.gameObject.SetActive(true);
  var go = new GameObject("t01_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 60; c.nearClipPlane = 0.02f; c.farClipPlane = 50; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
  var luz = new GameObject("t01_luz_tmp"); luz.hideFlags = HideFlags.HideAndDontSave; var l = luz.AddComponent<Light>(); l.type = LightType.Point; l.range = 6; l.intensity = 3; luz.transform.position = new Vector3(-801.3f, 302.3f, -801.3f);
  var foto = new Vector3(-801.34f, 300.0f, -801.58f);
  var vistas = new (string, Vector3)[] { ("olho_porta", new Vector3(-801.2f, 301.62f, -800.95f)), ("cima", new Vector3(-801.34f, 302.2f, -801.579f)), ("lado", new Vector3(-800.3f, 300.9f, -801.0f)) };
  string s = "";
  foreach (var (n, p) in vistas) {
    go.transform.position = p; go.transform.LookAt(foto, n == "cima" ? Vector3.forward : Vector3.up);
    var rt = RenderTexture.GetTemporary(1280, 800, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1280, 800, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); t.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T01_foto_chao/provas/antes_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); Object.DestroyImmediate(luz); sala.gameObject.SetActive(ativa); raiz.SetActive(raizAtiva);
  return s + " sala devolvida ativa=" + sala.gameObject.activeSelf;
}}
