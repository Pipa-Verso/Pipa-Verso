// P06: compara, a 10 Hz por 90 s, os carros na vista pelos Renderers (como o medidor) com a caixa que o OrcamentoVistaCarros usa.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    string arq = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p06_transito/diag_vista.txt";
    System.IO.File.WriteAllText(arq, "inicio " + System.DateTime.Now + "\n");
    IEnumerator R() {
      var planos = new Plane[6]; float t0 = Time.unscaledTime, prox = 0f; int linhas = 0;
      while (Time.unscaledTime - t0 < 90f && linhas < 60) {
        yield return new WaitForEndOfFrame();
        if (Time.unscaledTime < prox) continue; prox = Time.unscaledTime + 0.1f;
        var cam = Camera.main; if (cam == null) continue; GeometryUtility.CalculateFrustumPlanes(cam, planos); var olho = cam.transform.position; float far2 = cam.farClipPlane * cam.farClipPlane;
        var itens = new List<(GameObject g, string tipo)>();
        foreach (var m in Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None)) if (m.gameObject.activeInHierarchy) itens.Add((m.gameObject, "T"));
        foreach (var c in Object.FindObjectsByType<PipaVerse.CarroEstacionado>(FindObjectsSortMode.None)) if (c.visual != null && c.visual.activeInHierarchy) itens.Add((c.visual, "E:" + c.name));
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
          foreach (var t in PipaVerse.TrafegoCidade.CarrosParadosDe(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i)))
            if (t != null && t.gameObject.activeInHierarchy && t.GetComponent<PipaVerse.CarroEstacionado>() == null) itens.Add((t.gameObject, "C"));
        var s = new System.Text.StringBuilder(); int n = 0;
        foreach (var it in itens) {
          Renderer quem = null;
          foreach (var r in it.g.GetComponentsInChildren<Renderer>()) { if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
            if ((r.bounds.center - olho).sqrMagnitude < far2 && GeometryUtility.TestPlanesAABB(planos, r.bounds)) { quem = r; break; } }
          if (quem == null) continue; n++;
          bool caixa = true; var m = it.g.GetComponent<PipaVerse.Motorista>();
          if (m != null) { float hl = m.MeioComprimento + 0.3f; var b = new Bounds(m.pos + Vector3.up * 1.3f, new Vector3(2f * hl, 2.8f, 2f * hl)); caixa = (b.center - olho).sqrMagnitude < far2 && GeometryUtility.TestPlanesAABB(planos, b); }
          s.Append($" {it.tipo}:{it.g.name}[{quem.name} d={Vector3.Distance(quem.bounds.center, olho):F0} ext={quem.bounds.extents.magnitude:F1} caixa={caixa}]");
        }
        int orc = PipaVerse.OrcamentoVistaCarros.NaVista;
        if (n > orc) { System.IO.File.AppendAllText(arq, $"t={Time.unscaledTime - t0:F1} medido={n} orc={orc}:{s}\n"); linhas++; }
      }
      System.IO.File.AppendAllText(arq, "fim\n");
    }
    j.StartCoroutine(R()); return "diag 90 s";
  }
}
