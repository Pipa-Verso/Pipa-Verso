# 12/11/2026: acrescenta ao tools/ue/rs/teste_perseguicao_play.cs as medidas das animações novas (estado tocado, deslize da
# pata/pé apoiado, folga pipa × malha). Rodar uma vez sobre o original (backup em tools/perseguicao/antes_anim/).
p = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/teste_perseguicao_play.cs"
s = open(p, encoding="utf-8").read()
def rep(a, b):
    global s
    assert s.count(a) == 1, a[:70]
    s = s.replace(a, b)

rep('''// Nada é gravado no save pelo teste''', '''// 12/11/2026 (animações APROVADAS do perseguicao_APROVADA_2026-11-12.blend): mede também, quadro a quadro, o estado tocado
//   (Galope8 / GalopePipa / correr com a pipa), o deslize da pata/pé APOIADO no chão (velocidade no mundo do osso do dedo enquanto
//   ele está no ponto mais baixo; ~0 = não escorrega) × a velocidade do corpo, e a folga pipa × MALHA do corpo/cão (com sinal).
// Nada é gravado no save pelo teste''')

rep('''  // ------------------------------------------------------------------ medida: malha da pipa × corpo''', '''  // ------------------------------------------------------------------ 12/11/2026: medidas das animações novas
  /// <summary>Deslize dos ossos de apoio (dedos) no mundo: quadros em que o osso está até 6 mm acima do mais baixo que já esteve.</summary>
  class Deslize {
    readonly Transform[] ossos; readonly float[] hMin; readonly Vector3[] ant; readonly bool[] apoiado;
    public float soma, max, vCorpo; public int n, quadros;
    public Deslize(Transform[] o) { ossos = o; hMin = new float[o.Length]; ant = new Vector3[o.Length]; apoiado = new bool[o.Length]; for (int i = 0; i < o.Length; i++) hMin[i] = 9f; }
    public void Passo(float vc) {
      float dt = Time.deltaTime; if (dt <= 0f) return; quadros++; vCorpo += vc;
      for (int i = 0; i < ossos.Length; i++) {
        var t = ossos[i]; if (t == null) continue; var p = t.position;
        float chao = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : p.y - 0.05f;
        float alt = p.y - chao; hMin[i] = Mathf.Min(hMin[i], alt);
        bool ap = alt < hMin[i] + 0.006f;
        if (ap && apoiado[i]) { var d = p - ant[i]; d.y = 0f; float v = d.magnitude / dt; soma += v; n++; max = Mathf.Max(max, v); }
        apoiado[i] = ap; ant[i] = p;
      }
    }
    public string Texto() => n == 0 ? "sem apoio medido" : $"pata/pé apoiado anda {soma / n:F2} m/s em média (máx {max:F2}) com o corpo a {vCorpo / Mathf.Max(1, quadros):F2} m/s ({n} amostras)";
  }
  static Transform[] OssosPatas(Component c) {
    var l = new System.Collections.Generic.List<Transform>();
    foreach (var t in c.GetComponentsInChildren<Transform>()) if (t.name == "DEF-front_toe.L" || t.name == "DEF-front_toe.R" || t.name == "DEF-toe.L" || t.name == "DEF-toe.R") l.Add(t);
    return l.ToArray();
  }
  static string EstadoCao(Component c) {
    var an = c.GetComponentInChildren<Animator>(); if (an == null) return "-";
    foreach (var n in new[] { "GalopePipa", "Galope8", "Correr", "Trote", "Andar", "Parado", "Rabo" }) if (an.GetCurrentAnimatorStateInfo(0).IsName(n)) return n + $" x{an.speed:F2}";
    return "?";
  }
  /// <summary>Menor distância com sinal (m) da malha da pipa à malha (assada) dos SkinnedMeshRenderers de <paramref name="corpo"/> (negativo = dentro).</summary>
  static float FolgaMalha(Pipa k, Component corpo) {
    var m = PerseguicaoPipas.Malha(k); if (m == null || corpo == null) return 99f;
    var kw = new System.Collections.Generic.List<Vector3>();
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) { var me = mf.sharedMesh; if (me == null || !me.isReadable) continue; var v = me.vertices; int passo = Mathf.Max(1, v.Length / 1500); for (int i = 0; i < v.Length; i += passo) kw.Add(mf.transform.TransformPoint(v[i])); }
    if (kw.Count == 0) return 99f;
    var bb = new Bounds(kw[0], Vector3.zero); foreach (var p in kw) bb.Encapsulate(p); bb.Expand(0.12f);
    const float C = 0.03f; var grade = new System.Collections.Generic.Dictionary<Vector3Int, System.Collections.Generic.List<(Vector3, Vector3)>>();
    var me2 = new Mesh();
    foreach (var s in corpo.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!s.enabled || !s.gameObject.activeInHierarchy || s.sharedMesh == null) continue;
      s.BakeMesh(me2, false); var mw = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one); var vs = me2.vertices; var ns = me2.normals;
      for (int i = 0; i < vs.Length; i++) { var p = mw.MultiplyPoint3x4(vs[i]); if (!bb.Contains(p)) continue; var c = Vector3Int.FloorToInt(p / C); if (!grade.TryGetValue(c, out var l)) grade[c] = l = new System.Collections.Generic.List<(Vector3, Vector3)>(); l.Add((p, mw.MultiplyVector(ns[i]))); }
    }
    Object.Destroy(me2);
    float menor = 0.06f;
    foreach (var p in kw) {
      var c = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; Vector3 bv = default, bn = default; bool achou = false;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (var (v, n) in l) { float e = (v - p).sqrMagnitude; if (e < d2) { d2 = e; bv = v; bn = n; achou = true; } }
      if (!achou) continue; float d = Mathf.Sqrt(d2); menor = Mathf.Min(menor, Vector3.Dot(p - bv, bn) >= 0 ? d : -d);
    }
    return menor;
  }

  // ------------------------------------------------------------------ medida: malha da pipa × corpo''')

rep('''    float folgaMin = 99f, chaoMin = 99f; bool gps = false;
    var g = j.GpsAtual;
    for (float t = 0f; t < 6f; t += 0.25f) {
      yield return new WaitForSeconds(0.25f);
      if (ger.FaseAtual != PerseguicaoPipas.Fase.NaMao) break;
      folgaMin = Mathf.Min(folgaMin, FolgaCorpo(pipa, an)); chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa));
      if (g != null && g.RotuloDoAlvo.Contains("sua pipa")) gps = true;
    }
    Log($"  fugindo: fase do corpo {lad.FaseAtual}; folga MÍNIMA pipa × corpo {folgaMin * 1000f:F0} mm (≥ 0 = não entra); pipa × chão {chaoMin * 1000f:F0} mm; GPS seguindo: {gps} ({g?.RotuloDoAlvo})");''', '''    float folgaMin = 99f, chaoMin = 99f, folgaMalha = 99f; bool gps = false; int qPipa = 0, qTot = 0;
    var g = j.GpsAtual;
    var desl = an != null ? new Deslize(new[] { an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) }) : null;
    Vector3 pAnt = lad.transform.position; float tProx = 0f;
    for (float t = 0f; t < 6f; t += Time.deltaTime) {
      yield return null;
      if (ger.FaseAtual != PerseguicaoPipas.Fase.NaMao) break;
      var dv = lad.transform.position - pAnt; dv.y = 0f; pAnt = lad.transform.position; float vc = Time.deltaTime > 0f ? dv.magnitude / Time.deltaTime : 0f;
      qTot++; if (lad.CorrendoComPipa) { qPipa++; desl?.Passo(vc); }
      if (Time.time >= tProx) { tProx = Time.time + 0.1f; folgaMin = Mathf.Min(folgaMin, FolgaCorpo(pipa, an)); chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa)); if (lad.CorrendoComPipa) folgaMalha = Mathf.Min(folgaMalha, FolgaMalha(pipa, an)); }
      if (g != null && g.RotuloDoAlvo.Contains("sua pipa")) gps = true;
    }
    Log($"  fugindo: fase do corpo {lad.FaseAtual}; folga MÍNIMA pipa × corpo {folgaMin * 1000f:F0} mm (≥ 0 = não entra); pipa × chão {chaoMin * 1000f:F0} mm; GPS seguindo: {gps} ({g?.RotuloDoAlvo})");
    Log($"  12/11 corrida com a pipa (morador_correr_pipa): {qPipa}/{qTot} quadros; passo medido no avatar {lad.PassoCorridaPipa:F2} m; folga pipa × MALHA do corpo {folgaMalha * 1000f:F1} mm (≥ 0); {desl?.Texto()}");''')

rep('''    float chaoMin = 99f; bool gps = false; float fugiu = 0f; var p0 = ca.transform.position;
    for (float t = 0f; t < 5f; t += 0.25f) {
      yield return new WaitForSeconds(0.25f); if (ger.FaseAtual != PerseguicaoPipas.Fase.NaBoca) break;
      chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa)); if (g != null && g.RotuloDoAlvo.Contains("Cachorro")) gps = true; fugiu = XZ(ca.transform.position, p0);
    }
    Log($"  fugiu {fugiu:F1} m em 5 s; pipa × chão mín {chaoMin * 1000f:F0} mm; boca {(ca.Boca != null ? ca.Boca.name : "-")}; GPS: {gps} ({g?.RotuloDoAlvo})");''', '''    float chaoMin = 99f, folgaBoca = 99f; bool gps = false; float fugiu = 0f; var p0 = ca.transform.position; var desl = new Deslize(OssosPatas(ca)); string est = ""; float tProx = 0f;
    for (float t = 0f; t < 5f; t += Time.deltaTime) {
      yield return null; if (ger.FaseAtual != PerseguicaoPipas.Fase.NaBoca) break;
      float vc = ca.Agente.velocity.magnitude; var e = EstadoCao(ca); if (e.StartsWith("Galope")) desl.Passo(vc); if (!est.Contains(e.Split(' ')[0])) est += e + " ";
      if (Time.time >= tProx) { tProx = Time.time + 0.1f; chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa)); folgaBoca = Mathf.Min(folgaBoca, FolgaMalha(pipa, ca)); }
      if (g != null && g.RotuloDoAlvo.Contains("Cachorro")) gps = true; fugiu = XZ(ca.transform.position, p0);
    }
    Log($"  fugiu {fugiu:F1} m em 5 s; pipa × chão mín {chaoMin * 1000f:F0} mm; boca {(ca.Boca != null ? ca.Boca.name : "-")}; GPS: {gps} ({g?.RotuloDoAlvo})");
    Log($"  12/11 cão {ca.name} com a pipa: estados {est}; {desl.Texto()}; folga pipa × MALHA do cão {folgaBoca * 1000f:F1} mm (≥ 0; a vareta encosta nos dentes ≈ 0)");''')

rep('''    float distIniMax = 0f, menorQualquer = 99f;
    while (Time.time - t0 < 32f) {
      yield return null;''', '''    float distIniMax = 0f, menorQualquer = 99f; var deslC = new Deslize(OssosPatas(cao)); string estC = "";
    while (Time.time - t0 < 32f) {
      yield return null;
      if (ca != null && ca.ModoAtual == CaoAtras.Modo.PerseguirJogador) { var e = EstadoCao(cao); if (e.StartsWith("Galope")) deslC.Passo(ca.Agente.velocity.magnitude); if (!estC.Contains(e.Split(' ')[0])) estC += e + " "; }''')

rep('''    Log($"  cão: maior distância do início enquanto perseguia {distIniMax:F1} m; desistências {CaesAtrasDoJogador.Desistencias - d0}");''', '''    Log($"  cão: maior distância do início enquanto perseguia {distIniMax:F1} m; desistências {CaesAtrasDoJogador.Desistencias - d0}");
    Log($"  12/11 galope do {cao.name}: estados {estC}; {deslC.Texto()}");''')
open(p, "w", encoding="utf-8").write(s)
print("ok")
