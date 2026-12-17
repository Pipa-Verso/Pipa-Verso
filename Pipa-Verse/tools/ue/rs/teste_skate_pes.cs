// 19/10/2026 (Eduardo: "o avatar tá flutuando no shape quando tá só andando no skate"): mede na MALHA, andando de skate no plano
// (parado em cima, remando, curva para cada lado), a folga entre a sola de cada pé (vértices da malha do avatar perto do osso do pé,
// abaixo do tornozelo) e o relevo de cima do shape logo embaixo (malha do shape do quadro rasterizada em 5 mm). Folga > 2 mm = flutuando;
// < 0 = dentro. A cada 3 quadros; resumo por fase + pior quadro (clipe e quadro). Fotos de perto dos pés em cada fase.
// Saída: tools/ue/fotos_skate_pes/. O save não muda (só posição em memória).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    string P = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_skate_pes/"; System.IO.Directory.CreateDirectory(P);
    foreach (var f in System.IO.Directory.GetFiles(P)) System.IO.File.Delete(f);
    var rel = new StringBuilder(); var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var pista = GameObject.Find("Pontos/pista_skate_vila").transform;
    var T = typeof(PipaVerse.Skate);
    object Get(string n) => T.GetField(n, F).GetValue(sk);
    Transform Osso(string n) { foreach (var t in j.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }
    var pes = new Dictionary<string, (Transform pe, Transform ponta)> { { "esq", (Osso("LeftFoot"), Osso("LeftToeBase")) }, { "dir", (Osso("RightFoot"), Osso("RightToeBase")) } };
    var corpo = new List<SkinnedMeshRenderer>(); foreach (var r in j.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled && r.gameObject.activeInHierarchy && r.GetComponentInParent<PipaVerse.Skateboard>() == null) corpo.Add(r);
    var tmp = new Mesh(); var vs = new List<Vector3>();
    // de qual pé é cada vértice: pelos PESOS da pele (perna/pé/dedos de cada lado ≥ 50%), não pela distância (com os pés colados a
    // distância punha o calcanhar de um pé no outro)
    int Lado(string n) { bool ok = n.Contains("Foot") || n.Contains("Toe") || (n.Contains("Leg") && !n.Contains("UpLeg")); if (!ok) return -1; return n.Contains("Left") ? 0 : n.Contains("Right") ? 1 : -1; }
    var ladoV = new Dictionary<SkinnedMeshRenderer, int[]>(); int comPeso = 0;
    foreach (var r in corpo) { var mm = r.sharedMesh; if (mm == null) continue; var bw = mm.boneWeights; var bs = r.bones; var l = new int[mm.vertexCount]; for (int i = 0; i < l.Length; i++) l[i] = -1;
      if (bw != null && bw.Length == l.Length && bs != null) { comPeso++; var lb = new int[bs.Length]; for (int i = 0; i < bs.Length; i++) lb[i] = bs[i] != null ? Lado(bs[i].name) : -1;
        for (int i = 0; i < l.Length; i++) { var w = bw[i]; float[] sd = new float[2];
          void A(int bi, float ww) { if (bi >= 0 && bi < lb.Length && lb[bi] >= 0) sd[lb[bi]] += ww; } A(w.boneIndex0, w.weight0); A(w.boneIndex1, w.weight1); A(w.boneIndex2, w.weight2); A(w.boneIndex3, w.weight3);
          l[i] = sd[0] >= 0.5f ? 0 : sd[1] >= 0.5f ? 1 : -1; } }
      ladoV[r] = l; }
    List<Vector3> Malha(SkinnedMeshRenderer r) { r.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var o = new List<Vector3>(vs.Count); foreach (var v in vs) o.Add(M.MultiplyPoint3x4(v)); return o; }
    // folga de cada pé: sola (malha do avatar perto do pé) × lixa logo embaixo
    // relevo de cima do shape NESTE quadro (malha assada, já inclinada), rasterizado em grade de 5 mm no espaço do skate
    var tmpD = new Mesh(); var pontoMalha = new Vector3[2];
    string Ossos() { var o = new[] { "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot" }; var sbo = new StringBuilder(); for (int i = 0; i < 6; i++) { var t = Osso(o[i]); sbo.Append($"{o[i]} mexeu {(t != null ? (t.position - sk.OssosDepoisDoAjuste[i]).magnitude * 1000 : -1):0.0} mm; "); } return sbo.ToString(); }
    Dictionary<string, float> Medir() {
      var res = new Dictionary<string, float>(); var bt = meu.transform;
      Vector3 L(Vector3 w) { var r = w - bt.position; return new Vector3(Vector3.Dot(r, bt.right), Vector3.Dot(r, bt.up), Vector3.Dot(r, bt.forward)); }
      var sr = meu.GetComponentInChildren<SkinnedMeshRenderer>(); sr.BakeMesh(tmpD, false); var dv = new List<Vector3>(); tmpD.GetVertices(dv);
      var M = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one); var loc = new Vector3[dv.Count];
      float z0 = 9f, z1 = -9f; for (int k = 0; k < dv.Count; k++) { loc[k] = L(M.MultiplyPoint3x4(dv[k])); z0 = Mathf.Min(z0, loc[k].z); z1 = Mathf.Max(z1, loc[k].z); }
      const float PS = 0.005f, X0 = -0.14f; int nx = 57, nz = Mathf.CeilToInt((z1 - z0) / PS) + 1; var g = new float[nx * nz]; for (int k = 0; k < g.Length; k++) g[k] = float.NaN;
      for (int sm = 0; sm < tmpD.subMeshCount; sm++) { var tri = tmpD.GetTriangles(sm);
        for (int t = 0; t < tri.Length; t += 3) { Vector3 A = loc[tri[t]], B = loc[tri[t + 1]], C = loc[tri[t + 2]];
          float den = (B.z - C.z) * (A.x - C.x) + (C.x - B.x) * (A.z - C.z); if (Mathf.Abs(den) < 1e-10f) continue;
          int xa = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.x, Mathf.Min(B.x, C.x)) - X0) / PS)), xb = Mathf.Min(nx - 1, Mathf.FloorToInt((Mathf.Max(A.x, Mathf.Max(B.x, C.x)) - X0) / PS));
          int za = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(A.z, Mathf.Min(B.z, C.z)) - z0) / PS)), zb = Mathf.Min(nz - 1, Mathf.FloorToInt((Mathf.Max(A.z, Mathf.Max(B.z, C.z)) - z0) / PS));
          for (int w = za; w <= zb; w++) for (int u = xa; u <= xb; u++) { float x = X0 + u * PS, z = z0 + w * PS;
            float l1 = ((B.z - C.z) * (x - C.x) + (C.x - B.x) * (z - C.z)) / den, l2 = ((C.z - A.z) * (x - C.x) + (A.x - C.x) * (z - C.z)) / den, l3 = 1f - l1 - l2;
            if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue; float y = l1 * A.y + l2 * B.y + l3 * C.y; int k = w * nx + u; if (float.IsNaN(g[k]) || y > g[k]) g[k] = y; } } }
      float H(float x, float z) { int u = Mathf.RoundToInt((x - X0) / PS), w = Mathf.RoundToInt((z - z0) / PS); if (u < 0 || w < 0 || u >= nx || w >= nz) return float.NaN; return g[w * nx + u]; }
      var todos = new List<Vector3>(); var ladoT = new List<int>(); foreach (var r in corpo) { var o = Malha(r); todos.AddRange(o); ladoV.TryGetValue(r, out var l); for (int i = 0; i < o.Count; i++) ladoT.Add(l != null && i < l.Length ? l[i] : -1); }
      foreach (var kv in pes) {
        var pe = kv.Value.pe; var pt = kv.Value.ponta; if (pe == null || pt == null) continue;
        var meioPe = (pe.position + pt.position) * 0.5f; float m = float.MaxValue; Vector3 pm = Vector3.zero;
        var outroPe = kv.Key == "esq" ? pes["dir"] : pes["esq"]; var meioOutro = (outroPe.pe.position + outroPe.ponta.position) * 0.5f;
        int lk = kv.Key == "esq" ? 0 : 1;
        for (int vi = 0; vi < todos.Count; vi++) { var v = todos[vi];
          float d2 = (v - meioPe).sqrMagnitude; if (d2 > 0.16f * 0.16f) continue;
          if (comPeso > 0 ? ladoT[vi] != lk : (v - meioOutro).sqrMagnitude < d2) continue;   // vértice deste pé (pelos pesos)
          var q = L(v); if (q.y > L(pe.position).y + 0.08f) continue;
          float h = H(q.x, q.z); if (float.IsNaN(h)) continue; if (q.y - h < m) { m = q.y - h; pm = v; }
        }
        res[kv.Key] = m == float.MaxValue ? float.NaN : m; pontoMalha[kv.Key == "esq" ? 0 : 1] = pm;
      }
      return res;
    }
    void Camera(Vector3 alvo, Vector3 de) { var d = alvo - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.1f); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    var fDist = rig.GetType().GetField("distancia"); float dist0 = (float)fDist.GetValue(rig);
    IEnumerator Fase(string nome, float dur, float? frente, float? ladoT, bool? correr) {
      PipaVerse.Skate.FrenteTeste = frente; PipaVerse.Skate.LadoTeste = ladoT; PipaVerse.Skate.CorrerTeste = correr;
      float t0 = Time.time; int k = 0, fotos = 0; var acc = new Dictionary<string, List<float>> { { "esq", new List<float>() }, { "dir", new List<float>() } };
      string pior = ""; float piorV = 0f; var jogoF = new List<float>(); var apoio = new List<float>(); var outro = new List<float>(); float piorOu = -1f; string piorOuTxt = "";
      while (Time.time - t0 < dur) {
        if (nome.StartsWith("curva")) T.GetField("v", F).SetValue(sk, 3f);
        yield return new WaitForEndOfFrame(); k++;
        var m = Medir(); if (!float.IsNaN(sk.FolgaPe)) jogoF.Add(sk.FolgaPe);
        { float ap = float.MaxValue; foreach (var kv in m) if (!float.IsNaN(kv.Value) && kv.Value < 0.03f) ap = Mathf.Min(ap, kv.Value); if (ap < float.MaxValue) apoio.Add(ap); float ou = -1f; int nperto = 0; foreach (var kv in m) if (!float.IsNaN(kv.Value) && kv.Value < 0.02f) { nperto++; ou = Mathf.Max(ou, kv.Value); } if (nperto == 2) { outro.Add(ou); if (ou > piorOu) { piorOu = ou; piorOuTxt = $"malha esq {m["esq"] * 1000:0.0} dir {m["dir"] * 1000:0.0} | jogo esq {sk.FolgaPes[0] * 1000:0.0} dir {sk.FolgaPes[1] * 1000:0.0} ajuste rodou neste quadro: {sk.QuadroAjuste == Time.frameCount} | ponto jogo×malha dir {(sk.PontoPe[1] - pontoMalha[1]).magnitude * 1000:0.0} mm esq {(sk.PontoPe[0] - pontoMalha[0]).magnitude * 1000:0.0} mm | depois do ajuste: {Ossos()}| anim={Get("anim")} clipe={j.PoseClipe} incl={sk.Inclinacao:0.0}"; } } }
        foreach (var kv in m) { if (float.IsNaN(kv.Value)) continue; acc[kv.Key].Add(kv.Value);
          if (Mathf.Abs(kv.Value) > Mathf.Abs(piorV)) { piorV = kv.Value; pior = $"{kv.Key} {kv.Value * 1000:0.0} mm (jogo: esq {sk.FolgaPes[0] * 1000:0.0} dir {sk.FolgaPes[1] * 1000:0.0}) anim={Get("anim")} incl={sk.Inclinacao:0.0} clipe={j.PoseClipe} q={(float)Get("tAnim") * 30f:0.0} v={sk.Velocidade:0.0}"; } }
        if (fotos < 2 && Time.time - t0 > 0.6f + fotos * 0.8f) { var b = meu.transform.position; Camera(b, b - meu.transform.right * 1.2f); var enq = rig.GetType().GetMethod("Enquadrar");
          for (int e = 0; e < 25; e++) { enq.Invoke(rig, new object[] { sk.BaixoManobra, sk.CimaManobra }); yield return null; }
          yield return Foto($"{nome}_{fotos}"); fotos++; }
      }
      foreach (var kv in acc) {
        var l = kv.Value; if (l.Count == 0) { rel.AppendLine($"{nome} pé {kv.Key}: sem medida"); continue; }
        l.Sort(); int flut = 0, dentro = 0; foreach (var x in l) { if (x > 0.002f) flut++; if (x < 0f) dentro++; }
        rel.AppendLine($"{nome} pé {kv.Key}: folga {l[0] * 1000:0.0} / {l[l.Count / 2] * 1000:0.0} / {l[l.Count - 1] * 1000:0.0} mm (mín/mediana/máx) | flutuando >2 mm em {flut}/{l.Count} | dentro em {dentro}/{l.Count}");
      }
      apoio.Sort(); if (apoio.Count > 0) { int fora = 0; foreach (var x in apoio) if (x < 0f || x > 0.002f) fora++;
        rel.AppendLine($"{nome} PÉ APOIADO (malha × malha): {apoio[0] * 1000:0.0} / {apoio[apoio.Count / 2] * 1000:0.0} / {apoio[apoio.Count - 1] * 1000:0.0} mm | fora de 0–2 mm em {fora}/{apoio.Count}"); }
      outro.Sort(); if (outro.Count > 0) { int fo = 0; foreach (var x in outro) if (x > 0.002f) fo++; rel.AppendLine($"{nome} OUTRO PÉ (os dois a < 2 cm): {outro[0] * 1000:0.0} / {outro[outro.Count / 2] * 1000:0.0} / {outro[outro.Count - 1] * 1000:0.0} mm | acima de 2 mm em {fo}/{outro.Count}"); }
      jogoF.Sort(); if (jogoF.Count > 0) rel.AppendLine($"{nome} folga medida pelo jogo (pé apoiado): {jogoF[0] * 1000:0.0} / {jogoF[jogoF.Count / 2] * 1000:0.0} / {jogoF[jogoF.Count - 1] * 1000:0.0} mm");
      if (piorOu > 0f) rel.AppendLine($"{nome} pior OUTRO PÉ: {piorOuTxt}");
      rel.AppendLine($"{nome} pior quadro: {pior}");
    }
    IEnumerator Montar() {
      PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.LadoTeste = null; PipaVerse.Skate.CorrerTeste = null; typeof(PipaVerse.Jogo).GetField("vida", F).SetValue(jogo, PipaVerse.Jogo.VIDA_MAX);
      if (sk.Ativo) sk.Desmontar(); yield return null;
      var frente = pista.right; var p = pista.TransformPoint(new Vector3(-6f, 0f, -2f));
      meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.5f);
      sk.AlternarMontar(true); yield return new WaitForSeconds(0.8f);
    }
    IEnumerator Deslizar() {
      PipaVerse.Skate.FrenteTeste = 0f; PipaVerse.Skate.LadoTeste = 0f; PipaVerse.Skate.CorrerTeste = false; float t0 = Time.time;
      while (Time.time - t0 < 2f && Get("anim").ToString() != "Andar") { T.GetField("v", F).SetValue(sk, 3f); yield return null; }
      yield return new WaitForSeconds(0.2f);
    }
    IEnumerator Tudo() {
      yield return new WaitForSeconds(1f); fDist.SetValue(rig, 2.0f);
      yield return Montar();
      rel.AppendLine($"malhas do avatar: {corpo.Count} (com pesos: {comPeso}) | ossos dos pés: {(pes["esq"].pe != null)}/{(pes["dir"].pe != null)}");
      yield return Fase("parado", 2f, 0f, 0f, false);
      yield return Fase("remando", 1.2f, 1f, 0f, true);
      yield return Fase("andando", 0.8f, 0f, 0f, false);
      // curvas de verdade: rema, deixa terminar a remada (volta ao "andar") e só então inclina
      yield return Montar(); yield return Fase("remando2", 0.7f, 1f, 0f, true); yield return Deslizar();
      yield return Fase("curva_esq", 1.2f, 0f, -1f, false);
      yield return Montar(); yield return Fase("remando3", 0.7f, 1f, 0f, true); yield return Deslizar();
      yield return Fase("curva_dir", 1.2f, 0f, 1f, false);
      PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.LadoTeste = null; PipaVerse.Skate.CorrerTeste = null;
      if (sk.Ativo) sk.Desmontar(); fDist.SetValue(rig, dist0);
      System.IO.File.WriteAllText(P + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
    }
    j.StartCoroutine(Tudo()); return "teste iniciado";
  }
}
