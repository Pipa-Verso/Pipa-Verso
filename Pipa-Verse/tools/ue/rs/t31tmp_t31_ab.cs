// T31 (22/11/2026): o poste APARECE na tela? Prova pelos pixels, no Play (sem câmera extra, sem RenderTexture). SÓ LÊ (no fim tudo volta).
// ARG = "<rotulo>;<arquivo de postes>" — arquivo com uma linha por poste "nome x z". Para cada poste: o jogador vai para 9 m ao sul dele,
// câmera do jogo em 1ª pessoa olhando o meio do poste (4 m de altura); foto A; os renderizadores do poste ficam forceRenderingOff por 2
// quadros; foto B; volta. Na caixa do poste projetada na tela conta os pixels que mudaram (o poste desenhado) e, fora dela, os que mudaram
// (a sombra dele no chão). Também conta os colisores sólidos no lugar do poste (cápsula de 0,6 m até 6 m de altura).
// Saída: tools/pedidos_2026-11-22/t31_postes/ab_<rotulo>.tsv (+ andamento_t31_ab.txt).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const BindingFlags T = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t31_postes/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (j == null || jog == null) return "sem Jogo";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var pa = "ab;lista_arena.txt".Split(';'); string rot = pa[0];
    var lista = System.IO.File.ReadAllLines(DIR + pa[1]).Where(l => l.Trim().Length > 0 && !l.StartsWith("#")).Select(l => l.Split(' ')).Select(a => (n: a[0], x: float.Parse(a[1], ci), z: float.Parse(a[2], ci))).ToList();
    string arq = DIR + "ab_" + rot + ".tsv", and = DIR + "andamento_t31_ab.txt";
    System.IO.File.WriteAllText(arq, "nome\tx\tz\tachado\trends\tfro\tpixels_poste\tpixels_fora\tcolisores\tsombra_lig\tveredito\n");
    System.IO.File.WriteAllText(and, "inicio " + System.DateTime.Now + "\n");
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", T);
    void FecharMenu() { var mn = typeof(PipaVerse.Jogo).GetField("menu", T)?.GetValue(j) as PipaVerse.Demo.MenuInicial; if (mn != null && mn.Aberto) (typeof(PipaVerse.Demo.MenuInicial).GetField("aoVoltar", T)?.GetValue(mn) as System.Action)?.Invoke(); }
    void EsconderCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", T)?.GetValue(hud) as Component : null; if (st != null) st.gameObject.SetActive(false); }
    float Chao(float x, float z) { float b = float.NaN; foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)) { var c = h.collider; if (c.transform.parent != null && c.transform.parent.name.StartsWith("FlorestaColisores")) continue; if (c.bounds.size.y > 1.5f && Mathf.Max(c.bounds.size.x, c.bounds.size.z) < 4f) continue; if (float.IsNaN(b) || h.point.y > b) b = h.point.y; } return float.IsNaN(b) ? 0f : b; }
    IEnumerator Co() {
      var dono = new object(); Vector3 ult = new Vector3(1e6f, 0, 0);
      foreach (var p in lista) {
        var alvo = new Vector3(p.x, 0, p.z); var pe = new Vector3(p.x, 0, p.z - 9f);
        bool longe = (pe - ult).magnitude > 40f;
        jog.Teleportar(new Vector3(pe.x, Chao(pe.x, pe.z) + 0.05f, pe.z));
        float y0 = Chao(p.x, p.z); var olha = new Vector3(p.x, y0 + 4f, p.z);
        for (float t = 0; t < (longe ? 22f : 2.5f); t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, alvo, 60f, 2f); PipaVerse.CicloDiaNoite.DefinirHora(12f); FecharMenu(); mi.Invoke(j, new object[] { olha, false, 0f }); yield return null; }
        if (longe) { jog.Teleportar(new Vector3(pe.x, Chao(pe.x, pe.z) + 0.05f, pe.z)); for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { FecharMenu(); mi.Invoke(j, new object[] { olha, false, 0f }); yield return null; } }
        ult = pe;
        // o poste: objeto com este nome mais perto do ponto (até 3 m)
        Transform tr = null; float best = 3f;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == p.n) { float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(p.x, p.z)); if (d < best) { best = d; tr = t; } }
        var rends = tr != null ? tr.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToList() : new List<MeshRenderer>();
        int fro = rends.Count(r => r.forceRenderingOff);
        bool sombraLig = rends.Any(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
        int cols = Physics.OverlapCapsule(new Vector3(p.x, y0 + 0.6f, p.z), new Vector3(p.x, y0 + 6f, p.z), 0.3f, ~0, QueryTriggerInteraction.Ignore).Count(c => c.bounds.size.y > 2f && !(c.transform.parent != null && c.transform.parent.name.StartsWith("FlorestaColisores")));
        EsconderCartao(); mi.Invoke(j, new object[] { olha, false, 0f });
        yield return new WaitForEndOfFrame(); var A = ScreenCapture.CaptureScreenshotAsTexture();
        var eram = rends.Select(r => r.forceRenderingOff).ToList();
        foreach (var r in rends) r.forceRenderingOff = true;
        yield return null; EsconderCartao(); mi.Invoke(j, new object[] { olha, false, 0f }); yield return null;
        yield return new WaitForEndOfFrame(); var B = ScreenCapture.CaptureScreenshotAsTexture();
        for (int i = 0; i < rends.Count; i++) rends[i].forceRenderingOff = eram[i];
        // caixa do poste na tela
        var cam = Camera.main; Rect cx = new Rect(0, 0, 0, 0);
        if (cam != null && rends.Count > 0) {
          var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
          float x0 = 1e9f, x1 = -1e9f, ya = 1e9f, yb = -1e9f;
          for (int k = 0; k < 8; k++) { var w = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var s = cam.WorldToScreenPoint(w); if (s.z < 0) continue; x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); ya = Mathf.Min(ya, s.y); yb = Mathf.Max(yb, s.y); }
          float sx = A.width / (float)Screen.width, sy = A.height / (float)Screen.height;
          cx = Rect.MinMaxRect(Mathf.Clamp(x0 * sx, 0, A.width), Mathf.Clamp(ya * sy, 0, A.height), Mathf.Clamp(x1 * sx, 0, A.width), Mathf.Clamp(yb * sy, 0, A.height));
        }
        var pa1 = A.GetPixels32(); var pb1 = B.GetPixels32(); int W = A.width; int dentro = 0, fora = 0;
        for (int i = 0; i < pa1.Length; i++) {
          int d = Mathf.Abs(pa1[i].r - pb1[i].r) + Mathf.Abs(pa1[i].g - pb1[i].g) + Mathf.Abs(pa1[i].b - pb1[i].b); if (d < 24) continue;
          int x = i % W, y = i / W; if (cx.Contains(new Vector2(x, y))) dentro++; else fora++; }
        Object.Destroy(A); Object.Destroy(B);
        string ver = tr == null ? "SEM_OBJETO" : rends.Count == 0 ? "SEM_RENDER" : dentro < 30 && fora > 30 ? "SOMBRA_SEM_POSTE" : dentro < 30 ? "INVISIVEL" : "VISIVEL";
        if (cols == 0 && ver == "VISIVEL") ver = "VISIVEL_SEM_COLISOR";
        System.IO.File.AppendAllText(arq, $"{p.n}\t{p.x.ToString(ci)}\t{p.z.ToString(ci)}\t{(tr != null ? best.ToString("F2", ci) : "-")}\t{rends.Count}\t{fro}\t{dentro}\t{fora}\t{cols}\t{sombraLig}\t{ver}\n");
        System.IO.File.AppendAllText(and, p.n + " " + ver + "\n");
      }
      typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);
      System.IO.File.AppendAllText(and, "fim\n");
    }
    j.StartCoroutine(Co()); return $"indo {lista.Count} postes";
  }
}
