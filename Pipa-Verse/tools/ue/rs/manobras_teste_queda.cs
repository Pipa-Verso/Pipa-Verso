using UnityEngine; using UnityEngine.Rendering; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text;
// 17/10/2026: fotos das 14 manobras de pipa DE PERTO para o Eduardo. Sem câmera nova: um callback de beginCameraRendering põe a
// Camera.main no ponto da foto só na hora de renderizar (método das fotos das casas novas). Por manobra: 2 fotos de perto (a ~9 m
// da pipa, entre ela e o jogador) e 1 vista do caminho inteiro desenhado em amarelo no céu. Estado só em memória.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static Vector3? camPos; static Vector3 camAlvo;
  static void AntesDeRenderizar(ScriptableRenderContext ctx, Camera c) {
    if (!camPos.HasValue || c != Camera.main) return;
    c.transform.position = camPos.Value; c.transform.rotation = Quaternion.LookRotation(camAlvo - camPos.Value, Vector3.up);
  }
  static PipaVerse.Demo.PassoManobra T(float s, float steer = 0f, bool baixar = false, bool soltar = false, bool recolher = false, float alturaMin = 5f) =>
    new PipaVerse.Demo.PassoManobra { s = s, steer = steer, baixar = baixar, soltar = soltar, recolher = recolher, alturaMin = alturaMin };
  public static string Run() {
    PipaVerse.Demo.PipaManobras.Roteiros["queda_de_bico"] = new List<PipaVerse.Demo.PassoManobra> { T(0.8f, soltar: true), T(1.6f, baixar: true, alturaMin: 20f),
      new PipaVerse.Demo.PassoManobra { giro = 3.14159f, steer = 0.8f, recolher = true }, T(0.6f, recolher: true), T(0.6f) };
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_manobras_queda/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    RenderPipelineManager.beginCameraRendering -= AntesDeRenderizar; RenderPipelineManager.beginCameraRendering += AntesDeRenderizar;
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) {
      yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
      estado.pipaManobras ??= new PipaVerse.Demo.EstadoPipaManobras();
      estado.pipaManobras.colecao = PipaVerse.Demo.PipaManobras.Catalogo.Select(m => m.id).ToList();
      estado.pipaManobras.equipadas = new List<string> { "desbicar", "cabecada", "oito", "rasante" };
      var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var mp = (PipaVerse.ManobraPipa)G(jogo, "manobraPipa");
      Vector3 praca = (Vector3)G(jogo, "praca");
      j.Teleportar(praca + Vector3.up * 0.3f); yield return Esperar(1.5f);
      IEnumerator Soltar() {
        pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f);
        pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); yield return Esperar(2f);
        for (int k = 0; k < 30 && pipa.lineLength < 38f && pipa.state == PipaVerse.EstadoPipa.Voando; k++) {
          PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.5f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f);
        }
        yield return Esperar(4f);
      }
      yield return Soltar();
      var vagas = estado.pipaManobras.equipadas;
      var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.1f));
      int n = 0;
      var q = PipaVerse.Demo.PipaManobras.De("queda_de_bico"); foreach (var m in new[] { q, q, q }) {
        n++;
        if (pipa.state != PipaVerse.EstadoPipa.Voando || pipa.lineLength < 30f) { rel.AppendLine($"   (pipa {pipa.state}: relancei)"); yield return Soltar(); }
        vagas[3] = m.id; yield return null;
        var caminho = new List<Vector3> { pipa.position }; float h0 = pipa.AlturaAcimaDaMao(), hMin = h0;
        M(jogo, "FazerManobra", 3);
        int k = 0; float t = 0f;
        while (mp.Ativa && t < 15f) {
          caminho.Add(pipa.position); hMin = Mathf.Min(hMin, pipa.AlturaAcimaDaMao());
          if (k < 2 && mp.Progresso >= (k + 1) / 3f) {
            var mao = j.PosicaoMao(); var d = (mao - pipa.position).normalized;
            camPos = pipa.position + d * 9f + Vector3.up * 1.2f; camAlvo = pipa.position;
            yield return Foto($"{n:00}_{m.id}_perto{k + 1}"); camPos = null; k++;
          }
          t += Time.deltaTime; yield return null;
        }
        // caminho inteiro no céu (linha amarela) visto de lado, a partir do jogador
        var go = new GameObject("caminho_manobra"); var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = caminho.Count; lr.SetPositions(caminho.ToArray()); lr.widthMultiplier = 0.25f; lr.material = mat; lr.numCapVertices = 4;
        var b = new Bounds(caminho[0], Vector3.zero); foreach (var p in caminho) b.Encapsulate(p);
        var maoV = j.PosicaoMao(); var lado = Vector3.Cross(Vector3.up, (b.center - maoV).normalized).normalized;
        float dist = Mathf.Max(14f, b.size.magnitude * 1.4f);
        camPos = b.center + (maoV - b.center).normalized * dist * 0.8f + lado * dist * 0.4f; camAlvo = b.center;
        yield return Foto($"{n:00}_{m.id}_caminho"); camPos = null; Object.Destroy(go);
        rel.AppendLine($"{m.nome}: {t:F1} s, altura {h0:F1} → mín {hMin:F1} → {pipa.AlturaAcimaDaMao():F1} m, caixa do caminho {b.size.x:F1}×{b.size.y:F1}×{b.size.z:F1} m, estado {pipa.state}");
        yield return Esperar(1.5f);
      }
      pipa.Guardar(); S(jogo, "empinando", false);
      RenderPipelineManager.beginCameraRendering -= AntesDeRenderizar;
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "fotos de perto iniciadas";
  }
}
