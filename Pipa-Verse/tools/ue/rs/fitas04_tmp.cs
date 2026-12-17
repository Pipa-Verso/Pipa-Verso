// 04/12/2026 (Eduardo: "faz as fotos de novo"): foto da pipa quadrada do jogo com a rabiola de FITAS, FORA do Play (câmera temporária
// só em modo de edição, camada 31, nada gravado na cena). frente;D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/fitas/fotos/cor_6.png;800;1200;111111;D91C1F;D91C1F;FFFFFF = vista;arquivo;largura;altura  (vista: frente|costas|ceu|ref)
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(x => x != null);
  static object Chamar(MethodInfo m, Dictionary<string, object> args) => m.Invoke(null, m.GetParameters().Select(p => args.ContainsKey(p.Name) ? args[p.Name] : p.DefaultValue).ToArray());
  public static string Run() {
    if (Application.isPlaying) return "no Play: não";
    var a = "frente;D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/fitas/fotos/cor_6.png;800;1200;111111;D91C1F;D91C1F;FFFFFF".Split(';'); string vista = a[0], arq = a[1]; int W = int.Parse(a[2]), H = int.Parse(a[3]);
    Color cima = new Color(0.86f, 0.10f, 0.12f), baixo = new Color(0.98f, 0.97f, 0.94f);
    if (a.Length > 5) { ColorUtility.TryParseHtmlString("#" + a[4], out cima); ColorUtility.TryParseHtmlString("#" + a[5], out baixo); }
    Color f1 = cima, f2 = baixo;
    if (a.Length > 7) { ColorUtility.TryParseHtmlString("#" + a[6], out f1); ColorUtility.TryParseHtmlString("#" + a[7], out f2); }
    var main = Camera.main; if (main == null) return "sem Camera.main";
    const int CAM = 31;
    var raiz = new GameObject("fitas04_foto") { hideFlags = HideFlags.HideAndDontSave };
    var baseP = main.transform.position + Vector3.up * 2.5f;
    raiz.transform.position = baseP + Vector3.forward * 3f;
    var tPR = T("PipaVerse.PipaRealista");
    var mC = tPR.GetMethods().First(m => m.Name == "Construir" && m.GetParameters().Length >= 10);
    var pipa = (GameObject)Chamar(mC, new Dictionary<string, object> { { "cima", cima }, { "baixo", baixo }, { "comRabiola", false } });
    pipa.hideFlags = HideFlags.HideAndDontSave;
    pipa.transform.SetParent(raiz.transform, false);
    pipa.transform.localScale = Vector3.one * 1.3f;   // Pipa.ESCALA aproximada (1,3 m entre as pontas)
    foreach (var lg in pipa.GetComponentsInChildren<LODGroup>(true)) lg.ForceLOD(0);
    // ponta de baixo da vela: menor Y dos renderers do LOD0
    var rs = pipa.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    // rabiola de fitas: caminho curvo saindo da ponta de baixo (no espaço da raiz)
    var tRF = T("PipaVerse.RabiolaFitas");
    if (tRF.GetField("malhaPadrao", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null) == null) tRF.GetField("tentouPadrao", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, false);   // cache velho de antes do Read/Write
    float comp = 3.0f;
    var rfObj = (Component)tRF.GetMethod("Criar", new[] { typeof(Transform), typeof(Color), typeof(float) }).Invoke(null, new object[] { raiz.transform, f1, comp + 0.5f });
    if (rfObj == null) return "RabiolaFitas.Criar nulo";
    tRF.GetMethod("Cores").Invoke(rfObj, new object[] { f1, f2 });
    var ponta = raiz.transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y + 0.01f, b.center.z));
    var pts = new List<Vector3>(); int n = 31;
    bool ceu = vista == "ceu";
    for (int i = 0; i < n; i++) {
      float s = i / (float)(n - 1);
      var p = ceu ? ponta + new Vector3(Mathf.Sin(s * 3.3f) * 0.18f * s - s * 0.9f, -s * comp * 0.85f, -s * 0.6f)
                  : ponta + new Vector3(Mathf.Sin(s * 4.2f) * 0.16f * s, -s * comp, Mathf.Sin(s * 2.1f) * 0.05f);
      pts.Add(p);
    }
    var fixar = tRF.GetMethod("Fixar");
    var dirEnum = Enum.Parse(tRF.GetNestedType("DirecaoFitas"), "Ar");
    Vector3 vento = ceu ? new Vector3(-3.5f, 0f, -1.5f) : new Vector3(-1.2f, 0f, -0.6f);
    fixar.Invoke(rfObj, new object[] { pts, dirEnum, 1f, vento });
    foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = CAM; t.gameObject.hideFlags = HideFlags.HideAndDontSave; }
    if (ceu) raiz.transform.rotation = Quaternion.Euler(-12f, 0f, 8f);
    // caixa total
    var tudo = raiz.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
    var bb = tudo[0].bounds; foreach (var r in tudo) bb.Encapsulate(r.bounds);
    var go = new GameObject("fitas04_cam") { hideFlags = HideFlags.HideAndDontSave }; var c = go.AddComponent<Camera>();
    c.cullingMask = 1 << CAM; c.fieldOfView = 30f; c.nearClipPlane = 0.05f; c.farClipPlane = 50f; c.allowHDR = false;
    if (ceu) { c.clearFlags = CameraClearFlags.Skybox; }
    else { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.94f, 0.95f, 0.96f); }
    float aspect = W / (float)H; float halfH = Mathf.Max(bb.extents.y, bb.extents.x / aspect) * 1.08f;
    float dist = halfH / Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);
    Vector3 dir = vista == "costas" ? Vector3.forward : Vector3.back;   // a frente da pipa é +Z: "frente" olha de +Z para trás
    if (vista == "frente" || vista == "ref" || vista == "ceu") dir = Vector3.forward;
    else dir = Vector3.back;
    go.transform.position = bb.center + dir * (dist + bb.extents.z);
    if (ceu) go.transform.position = bb.center + new Vector3(0.6f, -1.6f, 1f).normalized * (dist + 0.5f);
    go.transform.LookAt(bb.center);
    // luz de preenchimento só da camada da foto, vindo de trás/acima da câmera (as costas ficavam no escuro)
    var lgo = new GameObject("fitas04_luz") { hideFlags = HideFlags.HideAndDontSave }; var lz = lgo.AddComponent<Light>();
    lz.type = LightType.Directional; lz.cullingMask = 1 << CAM; lz.intensity = 1.1f; lz.color = new Color(1f, 0.98f, 0.95f); lz.shadows = LightShadows.None;
    lgo.transform.rotation = Quaternion.LookRotation((bb.center - go.transform.position).normalized + Vector3.down * 0.5f + go.transform.right * 0.3f);
    // redesenha as fitas paradas já com a câmera do jogo perto (LOD 0)
    var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 8;
    c.targetTexture = rt; c.Render(); c.Render();
    RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(arq, tex.EncodeToPNG());
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
    string info = $"ok {arq} caixa={bb.size.ToString("F2")} dist={dist:F2} distMain={Vector3.Distance(main.transform.position, bb.center):F1} rend={tudo.Length}";
    UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(lgo); UnityEngine.Object.DestroyImmediate(raiz);
    return info;
  }
}
