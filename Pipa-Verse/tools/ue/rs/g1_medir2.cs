// G1 (20/10/2026): medição A/B INTERCALADA (com x sem vegetação, 25 pares por vista, mediana das diferenças) — tira a deriva do editor.
// Render 1920x1080 MSAA 4x + leitura que espera a GPU. Não salva nada.
using UnityEngine; using UnityEditor; using System.IO; using System.Globalization; using System.Linq; using System.Collections.Generic;
public static class Script {
  static float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0;
  static double T(Camera cam, RenderTexture rt, Texture2D tx) { var sw = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); tx.Apply(); RenderTexture.active = null; return sw.Elapsed.TotalMilliseconds; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var ci = CultureInfo.InvariantCulture; var G = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/";
    var comp = Object.FindAnyObjectByType<PipaVerse.VegetacaoChao>();
    var vistas = new[] { "02_topo_oeste", "03_rua_baixa_sul", "04_perto_casas", "05_area_vazia_oeste", "07_rua_leste", "12_miolo_perto" };
    var go = new GameObject("_g1_cam_med2"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; var tx = new Texture2D(4, 4, TextureFormat.RGBA32, false);
    var sb = new System.Text.StringBuilder(); sb.AppendLine("vista\tinstancias\ttriangulos\tlotes\tms_sem_mediana\tdelta_veg_mediana_ms\tdelta_p25\tdelta_p75");
    foreach (var l in File.ReadAllLines(G + "dados/fotos.txt").Where(l => vistas.Any(v => l.StartsWith(v)))) {
      var a = l.Split(';'); float F(int i) => float.Parse(a[i], ci);
      var eye = new Vector3(F(1), 0, F(2)); eye.y = Chao(eye.x, eye.z) + F(3); var alvo = new Vector3(F(4), 0, F(5)); alvo.y = Chao(alvo.x, alvo.z) + F(6);
      go.transform.position = eye; go.transform.rotation = Quaternion.LookRotation(alvo - eye, Vector3.up); cam.fieldOfView = F(7); cam.nearClipPlane = 0.05f; cam.farClipPlane = 2500;
      for (int k = 0; k < 3; k++) T(cam, rt, tx);
      var d = new List<double>(); var s0 = new List<double>(); int ni = 0, nt = 0, nl = 0;
      for (int k = 0; k < 25; k++) {
        double com = T(cam, rt, tx); ni = PipaVerse.VegetacaoChao.UltInstancias; nt = PipaVerse.VegetacaoChao.UltTriangulos; nl = PipaVerse.VegetacaoChao.UltLotes;
        comp.enabled = false; T(cam, rt, tx); double sem = T(cam, rt, tx); comp.enabled = true; T(cam, rt, tx);
        d.Add(com - sem); s0.Add(sem);
      }
      d.Sort(); s0.Sort();
      sb.AppendLine($"{a[0]}\t{ni}\t{nt}\t{nl}\t{s0[12]:F2}\t{d[12]:F2}\t{d[6]:F2}\t{d[18]:F2}");
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go);
    File.WriteAllText(G + "dados/medicao_ab.tsv", sb.ToString()); return "ok";
  }
}
