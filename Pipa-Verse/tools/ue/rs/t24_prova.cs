// t24 (12/11/2026) PROVA (fase B, dentro do Play já aberto com a cidade): EM PLAY — para cada prédio do plano do t24, põe o jogador na calçada em frente (diagonal de 35°, a 10 m da
// fachada), a câmera do jogo olha a base do prédio (Jogo.ConferirOlhar, a mesma câmera, nenhuma nova) e tira print da tela em
// tools/agentes_12-11/t24_chao_predio/fotos/<ARG>_<glb>.png. ARG = antes | depois. Registro em fotos/<ARG>_log.txt.
using UnityEngine; using System.Collections; using System.Linq; using System.IO; using System.Text;
public static class Script {
  const string ARG = "depois";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem Jogo";
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var nomes = File.ReadAllLines(DIR + "plano.txt").Where(l => l.Contains("|") && !l.StartsWith("#")).Select(l => l.Split('|')[0]).ToList();
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    var log = new StringBuilder();
    IEnumerator R() {
      foreach (var n in nomes) {
        var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_" + n);
        if (!go) { log.AppendLine(n + ": não achei"); continue; }
        var rs = go.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled).ToArray(); if (rs.Length == 0) { log.AppendLine(n + ": sem render"); continue; }
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var dir = Quaternion.Euler(0, 35, 0) * go.transform.forward; dir.y = 0; dir.Normalize();
        float meio = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z))));
        var p = b.center + dir * (meio + 10f); p.y = b.min.y + 20f;
        if (Physics.Raycast(p, Vector3.down, out var h, 60f)) p.y = h.point.y + 0.05f; else p.y = b.min.y;
        jog.Teleportar(p);
        var olha = new Vector3(b.center.x, b.min.y + 2.5f, b.center.z);
        for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { olha, false, 0f }); yield return null; }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(DIR + "fotos/" + ARG + "_" + n + ".png");
        var am = new System.Collections.Generic.List<float>();
        for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; var o = new Vector3(b.center.x + Mathf.Cos(a) * (b.extents.x + 1.2f), b.min.y + 30, b.center.z + Mathf.Sin(a) * (b.extents.z + 1.2f));
          foreach (var hh in Physics.RaycastAll(o, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) { if (hh.collider.transform.IsChildOf(go.transform)) continue; am.Add(hh.point.y); break; } }
        am.Sort(); float calc = am.Count > 0 ? am[am.Count / 2] : float.NaN;
        int chatas = rs.Count(r => r.bounds.size.y < 1.3f && r.bounds.size.x * r.bounds.size.z > 0.5f * b.size.x * b.size.z);
        log.AppendLine($"{n}: base do prédio {b.min.y:F3} | calçada em volta (mediana) {calc:F3} | prédio-calçada {(b.min.y - calc) * 1000:F0} mm | placas largas restantes {chatas}");
        log.AppendLine($"{n}: jogador {p.ToString("F2")} olha {olha.ToString("F2")} base {b.min.y:F3}");
        yield return new WaitForSecondsRealtime(0.5f);
      }
      File.WriteAllText(DIR + "fotos/" + ARG + "_log.txt", log.ToString() + "FIM\n");
    }
    j.StartCoroutine(R()); return "prova t24 " + ARG + ": " + nomes.Count + " prédios (~3 s cada)";
  }
}
