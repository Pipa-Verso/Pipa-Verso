// 11/11/2026 (agente 2A-reu-codigo): fotos em MODO DE EDIÇÃO do réu montado (linha + pedra do jogo, ReuPipa/PedraReu) num cabo
// REAL de obstaculos_pipa.bytes: girando, no ar, enroscado por cima do fio e a pedra de perto. Câmera temporária só no editor
// (HideAndDontSave), tudo destruído no fim da mesma chamada; nada é salvo na cena. Saída: tools/reu/fotos/*.png (1920×1080)
// ARG = índice do vão (padrão: o primeiro com chão e lugar livre a 14 m).
using UnityEngine; using UnityEditor; using PipaVerse; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/reu/fotos/";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Directory.CreateDirectory(DIR);
    var cfg = ConfigReu.Carregar(); int mask = Tri.MascaraCenario; var sb = new StringBuilder();
    int pedido = int.TryParse("@ARG@", out var a0) ? a0 : -1;
    var cabos = new List<Vector3[]>();
    using (var r = new BinaryReader(File.OpenRead("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"))) {
      r.ReadBytes(5); int np = r.ReadInt32(); for (int i = 0; i < np; i++) r.ReadBytes(20);
      int nf = r.ReadInt32(); for (int i = 0; i < nf; i++) { int n = r.ReadInt32(); var p = new Vector3[n]; for (int k = 0; k < n; k++) p[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); cabos.Add(p); }
    }
    // vão com chão e jogador a 14 m com linha de visão, e uma semente que acerta
    Vector3 P = default, pes = default, mao = default; int semente = -1, vao = -1;
    for (int ci = pedido >= 0 ? pedido : 0; ci < cabos.Count && semente < 0; ci += pedido >= 0 ? cabos.Count : 7) {
      var c = cabos[ci]; if (c.Length < 9) continue; int mid = c.Length / 2; var p0 = c[mid];
      var eixo = c[mid + 2] - c[mid - 2]; eixo.y = 0; if (eixo.sqrMagnitude < 1e-4f) continue; eixo.Normalize();
      if (!Physics.Raycast(p0 - Vector3.up * 0.15f, Vector3.down, out var hc, 40f, mask, QueryTriggerInteraction.Ignore)) continue;
      float alt = p0.y - hc.point.y; if (alt < 4f || alt > 12f) continue;
      var perp = Vector3.Cross(Vector3.up, eixo);
      foreach (float lado in new[] { 1f, -1f }) {
        var xz = p0 + perp * (lado * 14f);
        if (!Physics.Raycast(new Vector3(xz.x, p0.y + 25f, xz.z), Vector3.down, out var hg, 60f, mask, QueryTriggerInteraction.Ignore)) continue;
        var pp = hg.point; if (Mathf.Abs(pp.y - hc.point.y) > 3f || hg.normal.y < 0.8f) continue;
        if (Physics.CheckCapsule(pp + Vector3.up * 0.4f, pp + Vector3.up * 1.6f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
        var olho = pp + Vector3.up * 1.62f; var dv = p0 - olho; if (Physics.Raycast(olho, dv.normalized, dv.magnitude - 0.4f, mask, QueryTriggerInteraction.Ignore)) continue;
        var fr = p0 - pp; fr.y = 0; fr.Normalize(); var m = pp + Vector3.up * 1.0f + Vector3.Cross(Vector3.up, fr) * 0.25f;
        for (int s = 0; s < 12; s++) {
          var f = new ReuFisica(cfg, 777 + s);
          if (!f.Planejar(m, pp, p0, p0, p0 - Vector3.up * 3.5f, out _)) break;
          f.Comecar(m, pp); float t = 0; while (f.Ativo && t < 20f) { f.Passo(1f / 60f, m, pp); t += 1f / 60f; }
          if (f.Acertou) { semente = 777 + s; break; }
        }
        if (semente >= 0) { P = p0; pes = pp; mao = m; vao = ci; break; }
      }
    }
    if (semente < 0) return "não achei vão com chão/lugar livre e acerto (colisores da cena carregados?)";
    sb.AppendLine($"vão {vao}: nó da pipa {P:F2}, jogador {pes:F2} (14 m), semente {semente}");
    var reu = ReuPipa.Criar(cfg); Esconder(reu.gameObject);
    var camGo = new GameObject("_reu_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.nearClipPlane = 0.01f; cam.farClipPlane = 1500f; cam.clearFlags = CameraClearFlags.Skybox; reu.camara = cam;
    // marcador do nó da pipa (só para a foto: bolinha vermelha de 6 cm no fio)
    var marca = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(marca.GetComponent<Collider>()); Esconder(marca);
    marca.transform.position = P; marca.transform.localScale = Vector3.one * 0.06f; marca.GetComponent<MeshRenderer>().sharedMaterial = MateriaisBase.Lit(new Color(0.9f, 0.1f, 0.1f), 0.3f);
    int fotos = 0;
    try {
      var f = reu.Novo(semente);
      f.Planejar(mao, pes, P, P, P - Vector3.up * 3.5f, out _); f.Comecar(mao, pes);
      var fr = (P - pes); fr.y = 0; fr.Normalize(); var lat = Vector3.Cross(Vector3.up, fr);
      float t = 0; bool fGiro = false, fVoo = false, fEnr = false, fMacro = false, fPux = false; float tVoo = -1;
      while (f.Ativo && t < 20f) {
        f.Passo(1f / 60f, mao, pes); t += 1f / 60f;
        if (!fGiro && f.Fase == FaseReu.Girar && f.TempoNaFase > 1.0f) {
          fGiro = true; var c = mao - Vector3.up * 0.3f; Foto(reu, cam, c + lat * 2.4f + fr * 0.6f + Vector3.up * 0.2f, c, 45f, "reu_1_girando"); fotos++;
        }
        if (f.Fase == FaseReu.Voo && tVoo < 0) tVoo = t;
        if (!fVoo && f.Fase == FaseReu.Voo && t - tVoo > 0.45f) {
          fVoo = true; var meio = (mao + f.Pedra) * 0.5f; Foto(reu, cam, meio + lat * 11f + Vector3.up * 0.5f, meio, 55f, "reu_2_no_ar"); fotos++;
        }
        if (!fEnr && f.Fase == FaseReu.Enroscou && f.TempoNaFase > 0.35f && f.Contato.HasValue) {
          fEnr = true; var c = f.Contato.Value; Foto(reu, cam, c - fr * 2.2f + lat * 1.2f - Vector3.up * 0.6f, c - Vector3.up * 0.4f, 45f, "reu_3_enroscado_no_fio"); fotos++;
          sb.AppendLine($"enrosco a {Vector3.Distance(c, P):F2} m do nó; pedra {f.Pedra.y - c.y:F2} m abaixo do fio; folga pedra×fio {f.MinPedraFio * 1000f:F1} mm");
        }
        if (!fMacro && f.Fase == FaseReu.Enroscou && f.TempoNaFase > 0.38f) {
          fMacro = true; var pd = f.Pedra; var lado = (lat * 0.8f + Vector3.up * 0.25f - fr * 0.3f).normalized;
          Foto(reu, cam, pd + lado * 0.22f, pd, 32f, "reu_4_pedra_de_perto"); fotos++;
        }
        if (!fPux && f.Fase == FaseReu.Puxar && f.PuxandoPipa) {
          fPux = true; marca.transform.position = f.NoPipa; var c = (f.NoPipa + mao) * 0.5f;
          Foto(reu, cam, c + lat * 9f + Vector3.up * 1f, c, 55f, "reu_5_puxando"); fotos++;
        }
      }
      sb.AppendLine($"resultado do arremesso das fotos: {(f.Acertou ? "ACERTOU" : "errou: " + f.MotivoErro)} em {t:F2} s; malha da pedra {PedraReu.Malha().triangles.Length / 3} triângulos, {PedraReu.Malha().vertexCount} vértices; linha {f.N} nós a {cfg.segmento * 100f:F0} cm");
    } finally {
      Object.DestroyImmediate(reu.gameObject); Object.DestroyImmediate(camGo); Object.DestroyImmediate(marca);
    }
    sb.AppendLine($"{fotos} fotos em {DIR}");
    File.WriteAllText(DIR + "fotos.txt", sb.ToString());
    return sb.ToString();
  }
  static void Esconder(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; }
  static void Foto(ReuPipa reu, Camera cam, Vector3 de, Vector3 para, float fov, string nome) {
    cam.transform.position = de; cam.transform.rotation = Quaternion.LookRotation(para - de, Vector3.up); cam.fieldOfView = fov;
    int W = 1920, H = 1080; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt;
    reu.Desenhar(); cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
    File.WriteAllBytes(DIR + nome + ".png", tx.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx);
  }
}
