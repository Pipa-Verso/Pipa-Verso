using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text; using System.Linq;
// t07_prova3 (rodada3 13/11 01:40): a prova2 parou a MEDIDA em 'There is no MeshFilter attached to "Cauda"' (um LODGroup de pipa/rabiola
// com renderer sem MeshFilter: GetComponent()?. não pega o 'null falso' da Unity). Agora TryGetComponent; o nome do prédio vem da malha com '__'.
// t07_prova2 (rodada2 12/11 23:50: a prova 1 das 22:00 não deixou registro — a medida de 56 prédios rodava dentro do Run e passou do
// tempo do run_script; agora o Run só começa a corrotina, o registro nasce na hora, cada parte tem try/catch, fecha diálogo a cada quadro
// (aborta se não fechar), esconde o cartão "Clique para jogar" e termina com o jogador em chão seco x=372 z=300).
// t07_prova (12/11/2026, Eduardo no vídeo Prédios.mp4: "As janelas aqui estão bugadas, ó."). Roda DENTRO de um Play já aberto com a
// cidade carregada (não entra/sai do Play, não grava nada, não mexe no save). ARG = rótulo das fotos ("antes" ou "depois").
// 1) Mede o LOD1 de TODOS os prédios gerados do Centro (Predio_Q* e T31_*): quantos usam a malha antiga simplificada (__q20) e quantos a
//    nova (__j), triângulos, e quantos vértices do LOD1 estão FORA do lugar (não existem no LOD0 = foram esmagados pelo simplificador).
// 2) Fotos: 3 prédios (os maiores) — (a) a distância em que o próprio jogo já mostra o LOD1 (lodBias e FOV reais) e (b) a 40 m com o
//    LOD1 forçado (ForceLOD, só durante a foto) para ver as janelas do LOD1 de perto. Câmera do jogo (Jogo.ConferirOlhar), sem câmera temporária.
// Saída: tools/agentes_12-11/t07_janelas_predios/fotos/t07_<rótulo>_*.png e registro_<rótulo>.txt (linha FIM = acabou). ~40 s.
public static class Script {
  const string ARG = "depois";
  const string F = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t07_janelas_predios/fotos/";
  const int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static Vector3Int Q(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 1000), Mathf.RoundToInt(v.y * 1000), Mathf.RoundToInt(v.z * 1000));
  static long Tri(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    System.IO.Directory.CreateDirectory(F); var reg = F + $"registro_{ARG}.txt"; if (System.IO.File.Exists(reg)) System.IO.File.Delete(reg);
    var sb = new StringBuilder(); void Salvar() => System.IO.File.WriteAllText(reg, sb.ToString());
    bool FecharDialogos() { bool ab = false; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { if (d.Ativo) d.Cancelar(); if (d.Ativo) ab = true; } return ab; }
    var campoStart = typeof(PipaVerse.UI.HudUI).GetField("start", BindingFlags.Instance | BindingFlags.NonPublic);
    void SemCartao(PipaVerse.UI.HudUI h) { var st = h ? campoStart?.GetValue(h) as Component : null; if (st) st.gameObject.SetActive(false); }
    if (FecharDialogos()) { sb.AppendLine("ABORTADO: diálogo continua aberto"); Salvar(); return "ABORTADO: diálogo aberto"; }
    sb.AppendLine($"t07 prova2 '{ARG}' {System.DateTime.Now:dd/MM HH:mm:ss}; lodBias {QualitySettings.lodBias}; FOV {Camera.main?.fieldOfView}");
    sb.AppendLine("INÍCIO (medida e fotos na corrotina)"); Salvar();
    var predios = new List<(LODGroup g, string nome, float tam)>();
    // ---- 2) fotos
    var posAntes = j.Posicao; var yawAntes = j.transform.eulerAngles.y; float horaAntes = PipaVerse.CicloDiaNoite.Hora;
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); bool hudAntes = hud && hud.EsconderInicio;
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Olhar(Vector3 alvo, float seg) { for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { if (FecharDialogos()) { sb.AppendLine("ABORTADO: diálogo reabriu"); Salvar(); yield break; } olhar.Invoke(jogo, new object[] { alvo, false, 3.5f }); if (hud) hud.EsconderInicio = true; SemCartao(hud); yield return null; } }
    // lugar com chão e vista livre para o prédio a ~d m (tenta a frente e giros de 30°)
    bool Lugar(LODGroup g, Bounds b, float d, out Vector3 p) {
      var c = b.center; var fr = g.transform.forward; fr.y = 0; fr.Normalize();
      foreach (var ang in new[] { 0f, 30f, -30f, 60f, -60f, 180f, 150f, -150f, 90f, -90f }) {
        var dir = Quaternion.Euler(0, ang, 0) * fr; var q = c + dir * (d + Mathf.Max(b.extents.x, b.extents.z));
        if (!Physics.Raycast(new Vector3(q.x, c.y + 300f, q.z), Vector3.down, out var h, 600f, MASK, QueryTriggerInteraction.Ignore)) continue;
        q = h.point + Vector3.up * 0.05f;
        if (Physics.CheckCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.55f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        var olho = q + Vector3.up * 1.6f; var alvo = new Vector3(c.x, Mathf.Max(b.min.y + 4f, olho.y), c.z);
        if (Physics.Raycast(olho, (alvo - olho).normalized, out var hv, (alvo - olho).magnitude, MASK, QueryTriggerInteraction.Ignore) && !hv.collider.transform.IsChildOf(g.transform)
            && (hv.point - alvo).magnitude > Mathf.Max(b.extents.x, b.extents.z) + 2f) continue;
        p = q; return true; }
      p = default; return false; }
    IEnumerator Rot() {
      try {
    // ---- 1) medida de todos
            int nQ20 = 0, nJ = 0, nOutro = 0; long tri0 = 0, tri1 = 0; long vTot = 0, vFora = 0;
        foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
          var lods = g.GetLODs(); if (lods.Length < 2) continue;
          var r1 = lods[lods.Length - 1].renderers.Where(r => r != null && r.TryGetComponent<MeshFilter>(out var f_) && f_.sharedMesh != null).ToArray();
          var nomes = r1.Select(r => r.GetComponent<MeshFilter>().sharedMesh.name).ToArray();
          var ch = nomes.FirstOrDefault(n => (n.StartsWith("Predio_Q") || n.StartsWith("T31_")) && n.Contains("__")); if (ch == null) continue;
          var nomeP = ch.Substring(0, ch.IndexOf("__") > 0 ? ch.IndexOf("__") : ch.Length);
          var r0 = lods[0].renderers.Where(r => r != null && r.TryGetComponent<MeshFilter>(out var f_) && f_.sharedMesh != null).ToArray();
          foreach (var r in r1) { var m = r.GetComponent<MeshFilter>().sharedMesh; tri1 += Tri(m);
            if (m.name.EndsWith("__q20")) nQ20++; else if (m.name.EndsWith("__j")) nJ++; else nOutro++;
            var nome0 = r.name.EndsWith("_LOD1") ? r.name.Substring(0, r.name.Length - 5) : r.name;
            var o = r0.FirstOrDefault(x => x.name == nome0 && (x.transform.position - r.transform.position).magnitude < 0.01f); if (o == null) continue;
            var om = o.GetComponent<MeshFilter>().sharedMesh;         var conj = new HashSet<Vector3Int>(om.vertices.Select(Q)); foreach (var v in m.vertices) { vTot++; if (!conj.Contains(Q(v))) vFora++; } }
          foreach (var r in r0) tri0 += Tri(r.GetComponent<MeshFilter>().sharedMesh);
          predios.Add((g, nomeP, g.size)); }
        sb.AppendLine($"prédios gerados (Predio_Q*/T31_*) com LOD: {predios.Count}; peças do LOD1: {nQ20} antigas (__q20), {nJ} novas (__j), {nOutro} originais");
        sb.AppendLine($"triângulos: LOD0 {tri0 / 1000}k, LOD1 {tri1 / 1000}k; vértices do LOD1 fora do lugar (esmagados): {vFora}/{vTot} ({(vTot > 0 ? 100.0 * vFora / vTot : 0):F1}%)");
      } catch (System.Exception ex) { sb.AppendLine("ERRO na medida: " + ex.Message); }
      Salvar(); yield return null;
      PipaVerse.CicloDiaNoite.DefinirHora(11f);
      var cam = Camera.main; float tanM = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
      int k = 0;
      foreach (var (g, nome, tam) in predios.OrderByDescending(x => x.tam).Take(3)) {
        k++; var lods = g.GetLODs(); var b = new Bounds(g.transform.TransformPoint(g.localReferencePoint), Vector3.zero);
        foreach (var l in lods) foreach (var r in l.renderers) if (r) b.Encapsulate(r.bounds);
        float tamMundo = g.size * Mathf.Max(g.transform.lossyScale.x, Mathf.Max(g.transform.lossyScale.y, g.transform.lossyScale.z));
        // distância em que o jogo já está no LOD1: altura relativa = tam·lodBias/(2·d·tan(fov/2)) < limite do LOD0
        float dLod1 = tamMundo * QualitySettings.lodBias / (2f * tanM * lods[0].screenRelativeTransitionHeight) * 1.15f;
        foreach (var (dist, forcar, sufixo) in new[] { (dLod1, false, "longe_LOD_do_jogo"), (40f, true, "perto_LOD1_forcado") }) {
          if (!Lugar(g, b, dist, out var p)) { sb.AppendLine($"{nome}: sem lugar livre a {dist:F0} m"); continue; }
          j.Teleportar(p); yield return new WaitForSecondsRealtime(1.5f);       // streaming/LOD assentar
          if (forcar) g.ForceLOD(lods.Length - 1);
          yield return Olhar(new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, 0.45f), b.center.z), 1.2f);
          var foto = $"t07_{ARG}_{k}_{nome}_{sufixo}"; yield return Foto(foto);
          float rel = tamMundo * QualitySettings.lodBias / (2f * Vector3.Distance(cam.transform.position, g.transform.TransformPoint(g.localReferencePoint)) * tanM);
          sb.AppendLine($"{nome}: foto {F}{foto}.png  (dist {Vector3.Distance(p, b.center):F0} m, altura relativa {rel:F3}, LOD {(forcar ? "1 forçado" : rel >= lods[0].screenRelativeTransitionHeight ? "0" : "1")}, malhas LOD1: {string.Join(",", lods[lods.Length - 1].renderers.Where(r => r).Select(r => r.GetComponent<MeshFilter>().sharedMesh.name.Split(new[] { "__" }, System.StringSplitOptions.None).Last()).Distinct())})");
          if (forcar) g.ForceLOD(-1);
          Salvar(); } }
      fim.Invoke(jogo, null); var seco = new Vector3(372f, 0.3f, 300f); if (Physics.Raycast(seco + Vector3.up * 3f, Vector3.down, out var hs, 10f, MASK, QueryTriggerInteraction.Ignore)) seco.y = hs.point.y + 0.05f; j.Teleportar(seco); j.Virar(yawAntes); PipaVerse.CicloDiaNoite.DefinirHora(horaAntes);
      if (hud) hud.EsconderInicio = hudAntes;
      sb.AppendLine($"FIM (hora devolvida, jogador em chão seco {j.Posicao:F1})"); Salvar(); }
    jogo.StartCoroutine(Rot());
    return $"t07 prova2 '{ARG}' rodando (~60 s); registro {reg} (linha FIM)";
  }
}
