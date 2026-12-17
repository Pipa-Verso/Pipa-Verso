// o12i: fotos FORA do Play com câmera temporária (HideAndDontSave, destruída no fim; nada gravado na cena).
// depois = depois | antes.  "antes": as casas novas a até 70 m do ponto ficam sem desenhar (forceRenderingOff, não salvo) e as
// Praca_Casa1 antigas são recolocadas TEMPORARIAMENTE (DontSave) nas poses do levantamento.json, só para a foto (cor padrão do .glb).
// Ponto: a casa antiga do grupo Praca com mais vizinhas a 30 m. Vistas: rua (1,7 m), alto (35 m), altura do jogador na diagonal.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12i/";
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = "depois"; var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool sujaAntes = cena.isDirty;
    var L = JArray.Parse(System.IO.File.ReadAllText(PASTA + "levantamento.json")).Cast<JObject>().Where(o => (string)o["modelo"] == "Praca_Casa1").ToList();
    Vector3 P(JObject o, string k) => new Vector3((float)o[k][0], (float)o[k][1], (float)o[k][2]);
    var praca = L.Where(o => (string)o["grupo"] == "Praca").ToList();
    var alvo = praca.OrderByDescending(o => praca.Count(q => (P(q, "centro") - P(o, "centro")).magnitude < 30f)).First();
    var c = P(alvo, "centro"); var fw = new Vector3((float)alvo["frente"][0], 0, (float)alvo["frente"][1]); var lat = Vector3.Cross(Vector3.up, fw);
    float D = (float)alvo["fundo"]; var fach = c + fw * (D / 2f);
    var vistas = new (string n, Vector3 pos, Vector3 olha)[] {
      ("rua", fach + fw * 11f + Vector3.up * 1.7f, c + Vector3.up * 3.5f),
      ("alto", c + fw * 30f - lat * 20f + Vector3.up * 35f, c),
      ("jogador", fach + fw * 7f + lat * 16f + Vector3.up * 1.7f, c - lat * 6f + Vector3.up * 3f) };
    var temps = new List<GameObject>(); var desligados = new List<Renderer>();
    try {
      if (modo == "antes") {
        var pai = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Vila_O12I");
        foreach (var r in pai.GetComponentsInChildren<Renderer>()) if ((r.bounds.center - c).magnitude < 70f) { r.forceRenderingOff = true; desligados.Add(r); }
        var glb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/CasasNovas/Praca_Casa1.glb");
        foreach (var o in L) { if ((P(o, "centro") - c).magnitude > 70f) continue;
          var go = (GameObject)Object.Instantiate(glb); go.hideFlags = HideFlags.HideAndDontSave;
          go.transform.SetPositionAndRotation(P(o, "pos"), Quaternion.Euler(0, (float)o["rotY"], 0)); go.transform.localScale = P(o, "escala"); temps.Add(go); }
      }
      var camGo = new GameObject("o12i_cam_temp") { hideFlags = HideFlags.HideAndDontSave }; temps.Add(camGo);
      var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.2f; cam.farClipPlane = 1500;
      var rt = new RenderTexture(1600, 900, 24) { hideFlags = HideFlags.HideAndDontSave }; cam.targetTexture = rt;
      var saidas = new List<string>();
      foreach (var v in vistas) {
        cam.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(v.olha - v.pos));
        cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = prev;
        var arq = EVID + "o12i_" + modo + "_" + v.n + ".png"; System.IO.File.WriteAllBytes(arq, tex.EncodeToPNG()); Object.DestroyImmediate(tex); saidas.Add(arq); }
      cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
      return $"{modo}: casa {alvo["nome"]} centro {c} frente {fw}; temporárias {temps.Count - 1}, desligadas {desligados.Count}; fotos: {string.Join(", ", saidas)}; cena suja antes={sujaAntes} depois={cena.isDirty}";
    } finally { foreach (var g in temps) if (g) Object.DestroyImmediate(g); foreach (var r in desligados) if (r) r.forceRenderingOff = false; }
  } }
