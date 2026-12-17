// 04/12/2026 (ep. 6, gravação da Cena 4 — dono: "a pipa tá saindo pra fora da tela, nem dá pra ver direito"): ENQUADRADOR por
// geometria exata (v3). Nada de câmera nova nem RenderTexture: corrige a própria Camera.main.
//  • POSIÇÃO e ROTAÇÃO: calculadas e aplicadas no LateUpdate (depois do CameraRig, que roda no Jogo.Update) e DEIXADAS aplicadas até
//    o próximo quadro, para o culling de CPU (MultidaoCidade, OrcamentoVistaCarros, StreamingSetores, ZonasCidade, LodPersonagens…)
//    e tudo o que se desenha (FlorestaReelo, EspelhoPlanar, o quadro do ep6_rec) usarem a câmera corrigida. O rig reescreve posição e
//    rotação a cada quadro sem ler o transform; a base é detectada como na v1 (transform igual ao aplicado = o jogo não reescreveu,
//    base = a anterior).
//  • FOV: aplicado em RenderPipelineManager.beginContextRendering e desfeito em endContextRendering, a cada contexto (o
//    CameraRig.AplicarFov é relativo e loja/camduas guardam o FOV: a lógica nunca vê o nosso). Teto = FOV do jogo + 8°.
//  • Em 1ª pessoa a câmera continua na âncora das mãos: C = CameraRig.AncoraMaosFP − f'·afast (afast do rig limitado pelo
//    MaosPipaPrimeiraPessoa.AfastamentoLivre na mira nova, para o corpo não entrar na imagem). Sem correção = câmera do jogo intacta.
//
// ARG: "liga" (ou sem ARG) | "desliga" | "estado".   Pontos: pipa do jogador (PosicaoVista), pipa rival (Jogo.AlvoPilotoTeste; sem
// ele, a de criança mais perto da do jogador, ≤ 60 m) e o cruzamento das linhas (pontos mais próximos das duas PontosLinha ≤ distCruz).
// Ponto a menos de 4·raio da câmera não é enquadrado.
//
// CONTA (Unity, mão esquerda; câmera em C, yaw ψ em volta de +Y, pitch θ > 0 = olhar para cima, sem rolagem):
//   f = (sinψ cosθ, sinθ, cosψ cosθ), r = (cosψ, 0, −sinψ), u = (−sinψ sinθ, cosθ, −cosψ sinθ)   [= Quaternion.Euler(−θ, ψ, 0)]
//   ponto P (raio w): d = P − C, h = √(dx² + dz²), α = atan2(dx, dz), β = α − ψ
//   x = h sinβ,  y = dy cosθ − h cosβ sinθ,  z = h cosβ cosθ + dy sinθ;   NDC X = x/(z tanH), Y = y/(z tanV), tanH = aspecto·tanV
//   Esfera dentro da janela NDC [X0,X1]×[Y0,Y1] (regra do Cabe): x − w ≥ X0 tanH z, x + w ≤ X1 tanH z, idem y com tanV.
//   Janela segura (viewport): x ∈ [m, 1−m], y ∈ [legenda + folga, 1−m]; m = 0,12, legenda = 0,25, folga = 0,03.
//   YAW com θ fixo (exato): h sinβ = t (h cosβ cosθ + dy sinθ) + s·w ⇔ A sinβ + B cosβ = Cc, A = h, B = −t h cosθ, Cc = t dy sinθ + s w
//        ⇒ β = asin(Cc/R) − atan2(B, A), R = √(A²+B²); esquerda t = X0 tanH, s = +1 → β ≥ β_lo; direita t = X1 tanH, s = −1 → β ≤ β_hi
//        (|Cc| ≥ R: aquele lado não limita). ψ − refA ∈ [c − β_hi, c − β_lo], c = Wrap(α − refA), refA = atan2(Σd̂x, Σd̂z);
//        ψ = refA + clamp(Wrap(ψ_ini − refA), lo, hi)
//   PITCH com ψ fixo (exato): hc = h cosβ, ε' = atan2(dy, hc), ρ' = √(hc² + dy²); y = ρ' sin(ε'−θ), z = ρ' cos(ε'−θ)
//        θ ≥ ε' − atan T1 + asin(w / (ρ' √(1+T1²))),  θ ≤ ε' − atan T0 − asin(w / (ρ' √(1+T0²))),  T = Y·tanV  (hc ≤ 1 mm: pula)
//   4 voltas yaw→pitch + conferência pela projeção exata (tol. 0,01 NDC). Rotação mínima = clamp no intervalo viável.
//   1ª pessoa: 2 passadas (C = âncora − f(ψ,θ)·afast). |Δψ| ≤ 35°; o resto pelo FOV (bisseção 16 passos em [fovJogo, fovJogo + 8°]).
//   SUAVIZAÇÃO: Mathf.SmoothDamp (mola criticamente amortecida, tempoSuave) em Δψ (alvo desenrolado perto do atual), Δθ, ΔFOV.
//   GARANTIA: fora da janela DURA (3% das bordas, nunca na faixa da legenda) resolve a partir do estado suavizado, sem suavizar.
//   Se nem assim couber (teto de FOV/yaw/pitch), o relatório marca FORA e o motivo.
using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const string CHAVE = "ep6_enquadrar_go";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as GameObject;   // vale entre compilações (cada Run é um assembly novo)
    if (ARG == "estado") {
      if (velho == null) return "enquadrador desligado";
      foreach (var c in velho.GetComponents<MonoBehaviour>()) { var f = c.GetType().GetField("relatorio"); if (f != null) return (string)f.GetValue(c); }
      return "sem relatório";
    }
    if (velho != null) { Object.DestroyImmediate(velho); System.AppDomain.CurrentDomain.SetData(CHAVE, null); }   // OnDisable desregistra já
    if (ARG == "desliga") return velho != null ? "enquadrador desligado (câmera volta a ser só a do jogo)" : "já estava desligado";
    if (Object.FindFirstObjectByType<PipaVerse.Jogo>() == null) return "sem Jogo na cena";
    var go = new GameObject("_Ep6Enquadrar"); go.hideFlags = HideFlags.DontSave; go.AddComponent<Ep6Enquadrar>();
    System.AppDomain.CurrentDomain.SetData(CHAVE, go);
    return "enquadrador ligado: margem 12%, legenda 25% (+3%), yaw ≤ 35°, FOV até +8°, tempoSuave 0,35 s; 'estado' para conferir";
  }
}

[DefaultExecutionOrder(32000)]
public class Ep6Enquadrar : MonoBehaviour {
  // ---- parâmetros (conta no cabeçalho)
  public float margem = 0.12f;        // fração da tela livre em cima, à esquerda e à direita
  public float legenda = 0.25f;       // faixa inferior da legenda (fração da altura)
  public float folgaLegenda = 0.03f;  // folga acima da faixa da legenda
  public float margemDura = 0.03f;    // janela de garantia
  public float raioPipa = 1.2f;       // m: esfera em volta do centro da pipa (corpo + começo da rabiola)
  public float raioCruz = 0.5f;       // m: esfera em volta do cruzamento das linhas
  public float distCruz = 2.0f;       // m: linhas mais perto que isto = cruzamento entra no quadro
  public float distRivalMax = 150f;   // m da câmera: rival mais longe (cortada indo embora) deixa de ser enquadrada
  public float pertoRaios = 4f;       // ponto a menos de pertoRaios·raio da câmera não é enquadrado
  public float yawMaxGraus = 35f;     // giro máximo sobre a mira do jogo; o resto vem do FOV
  public float fovExtraMax = 8f;      // graus a mais sobre o FOV do jogo (teto)
  public float tempoSuave = 0.35f;    // s (SmoothDamp)
  public string relatorio = "iniciando";

  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  PipaVerse.Jogo jogo; PipaVerse.CameraRig rig; PipaVerse.Pipa pj; readonly List<PipaVerse.Pipa> outras = new List<PipaVerse.Pipa>(); Camera cam;
  float proxLista;
  float dYaw, dPitch, dFov, vYaw, vPitch, vFov;
  Quaternion rotBase, rotAplicada; Vector3 posBase, posAplicada; bool aplicado;   // pose do jogo e a nossa (deixada até o próximo quadro)
  float fovCtx; bool fovAplicado;                                                  // FOV: só durante cada contexto
  bool cabeu = true; string motivo = ""; bool garantiaUltima;
  readonly List<Vector4> pts = new List<Vector4>(4);   // xyz = ponto, w = raio (m)
  readonly Vector3[] la = new Vector3[33], lb = new Vector3[33];
  Vector3 C; float aspecto, fovBase, fovMax; bool fp; Vector3 ancora; float afast; PipaVerse.Pipa rvAtual;

  void OnEnable() { RenderPipelineManager.beginContextRendering += Antes; RenderPipelineManager.endContextRendering += Depois; }
  void OnDisable() {
    RenderPipelineManager.beginContextRendering -= Antes; RenderPipelineManager.endContextRendering -= Depois;
    Devolver();
    if (aplicado && cam != null && Quaternion.Angle(cam.transform.rotation, rotAplicada) < 1e-3f && (cam.transform.position - posAplicada).sqrMagnitude < 1e-8f)
      cam.transform.SetPositionAndRotation(posBase, rotBase);
    aplicado = false;
  }

  void Update() {   // manutenção; a câmera não é tocada aqui
    // 04/12: FindFirst custa ~2,7 ms — só quando o Jogo sumiu (Unity null) ou a cada 1 s (troca de cena)
    var j = jogo;
    if (j == null || Time.time >= proxLista) j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (j == null) { Destroy(gameObject); return; }
    if (j != jogo) { jogo = j; rig = null; pj = null; cam = null; outras.Clear(); proxLista = 0f; aplicado = false; }
    if (rig == null) rig = typeof(PipaVerse.Jogo).GetField("rig", F)?.GetValue(jogo) as PipaVerse.CameraRig;
    if (pj == null) { var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); pj = m != null ? m.pipaJogador : null; }
    if (cam == null) cam = rig != null && rig.camera != null ? rig.camera : Camera.main;
    if (Time.time >= proxLista) {
      proxLista = Time.time + 1f; outras.Clear();
      foreach (var mi in Object.FindObjectsByType<PipaVerse.Demo.Missao>(FindObjectsSortMode.None)) {
        var lista = mi.GetType().GetField("praca_", F)?.GetValue(mi) as System.Collections.IEnumerable; if (lista == null) continue;
        foreach (var e in lista) { var k = e?.GetType().GetField("kite", F)?.GetValue(e) as PipaVerse.Pipa; if (k != null && k != pj) outras.Add(k); }
      }
    }
  }

  void LateUpdate() {
    if (cam == null || pj == null) return;
    var t = cam.transform;
    // base = o que o JOGO pôs neste quadro; transform igual ao que aplicamos = ninguém reescreveu, a base é a anterior
    if (!(aplicado && Quaternion.Angle(t.rotation, rotAplicada) < 1e-3f && (t.position - posAplicada).sqrMagnitude < 1e-8f)) { rotBase = t.rotation; posBase = t.position; }
    fovBase = cam.fieldOfView;   // puro: o nosso FOV só existe dentro de cada contexto de desenho
    Calcular(out var rotQ, out var posQ);
    if (dYaw == 0f && dPitch == 0f && dFov <= 0f) {   // sem correção: câmera do jogo intacta
      if (aplicado) t.SetPositionAndRotation(posBase, rotBase);
      aplicado = false; relatorio = $"q{Time.frameCount} sem correção; pontos {pts.Count}{(cabeu ? "" : " FORA: " + motivo)}"; return;
    }
    t.SetPositionAndRotation(posQ, rotQ); rotAplicada = t.rotation; posAplicada = t.position; aplicado = true;
    Relatar();
  }

  void Antes(ScriptableRenderContext ctx, List<Camera> cams) {
    if (fovAplicado) Devolver();
    if (cam == null || cams == null || !cams.Contains(cam) || dFov <= 0f) return;
    fovCtx = cam.fieldOfView; cam.fieldOfView = fovCtx + dFov; fovAplicado = true;
  }

  void Depois(ScriptableRenderContext ctx, List<Camera> cams) { Devolver(); }

  void Devolver() { if (fovAplicado && cam != null) cam.fieldOfView = fovCtx; fovAplicado = false; }

  PipaVerse.Pipa Rival(Vector3 ref_) {
    var a = PipaVerse.Jogo.AlvoPilotoTeste;
    if (a != null && a != pj && a.state == PipaVerse.EstadoPipa.Voando && (a.position - posBase).magnitude < distRivalMax) return a;   // 04/12: só rival voando (perdida/cortada caindo puxava a câmera para o chão)
    PipaVerse.Pipa best = null; float bd = 60f * 60f;
    foreach (var k in outras) { if (k == null || k.state != PipaVerse.EstadoPipa.Voando) continue; float d2 = (k.position - ref_).sqrMagnitude; if (d2 < bd) { bd = d2; best = k; } }
    return best;
  }

  static float Wrap(float a) { while (a > Mathf.PI) a -= 2f * Mathf.PI; while (a < -Mathf.PI) a += 2f * Mathf.PI; return a; }
  static Vector3 Frente(float psi, float th) { float ct = Mathf.Cos(th); return new Vector3(Mathf.Sin(psi) * ct, Mathf.Sin(th), Mathf.Cos(psi) * ct); }
  static void PtSeg(Vector3 p, Vector3 a, Vector3 b, out Vector3 q) { var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude)); q = a + ab * t; }

  bool Cruzamento(PipaVerse.Pipa a, PipaVerse.Pipa b, out Vector3 meio) {
    meio = Vector3.zero; int na = a.PontosLinha(la), nb = b.PontosLinha(lb); if (na < 2 || nb < 2) return false;
    float best = float.MaxValue;
    for (int i = 0; i + 1 < na; i++) for (int k = 0; k < nb; k++) { PtSeg(lb[k], la[i], la[i + 1], out var q); float d = (q - lb[k]).sqrMagnitude; if (d < best) { best = d; meio = (q + lb[k]) * 0.5f; } }
    for (int i = 0; i + 1 < nb; i++) for (int k = 0; k < na; k++) { PtSeg(la[k], lb[i], lb[i + 1], out var q); float d = (q - la[k]).sqrMagnitude; if (d < best) { best = d; meio = (q + la[k]) * 0.5f; } }
    return best <= distCruz * distCruz;
  }

  bool Usar(Vector4 p) => ((Vector3)p - C).magnitude >= pertoRaios * p.w;

  // β com x ∓ w = t·z (s = +1: x − w = t z; s = −1: x + w = t z); false = sem solução (aquele lado não limita)
  static bool Beta(float t, float s, float w, float h, float dy, float th, out float beta) {
    float A = h, B = -t * h * Mathf.Cos(th), Cc = t * dy * Mathf.Sin(th) + s * w, R = Mathf.Sqrt(A * A + B * B);
    beta = 0f; if (R < 1e-6f || Mathf.Abs(Cc) >= R) return false;
    beta = Mathf.Asin(Cc / R) - Mathf.Atan2(B, A); return true;
  }

  // Projeção exata; true = todos dentro de jan = (X0, X1, Y0, Y1) NDC, com o raio
  bool Cabe(float psi, float th, float fov, Vector4 jan, float tol) {
    float tV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), tH = tV * aspecto;
    float sp = Mathf.Sin(psi), cp = Mathf.Cos(psi), st = Mathf.Sin(th), ct = Mathf.Cos(th);
    var f = new Vector3(sp * ct, st, cp * ct); var r = new Vector3(cp, 0f, -sp); var u = new Vector3(-sp * st, ct, -cp * st);
    foreach (var p in pts) {
      if (!Usar(p)) continue;
      var d = (Vector3)p - C; float z = Vector3.Dot(d, f); if (z <= 0.1f) return false;
      float X = Vector3.Dot(d, r) / (z * tH), Y = Vector3.Dot(d, u) / (z * tV), rx = p.w / (z * tH), ry = p.w / (z * tV);
      if (X - rx < jan.x - tol || X + rx > jan.y + tol || Y - ry < jan.z - tol || Y + ry > jan.w + tol) return false;
    }
    return true;
  }

  // Rotação mínima a partir de (psiS, thS) com o C atual; yawFixo = só pitch
  bool Resolver(float psiS, float thS, float fov, Vector4 jan, bool yawFixo, out float psi, out float th) {
    float tV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), tH = tV * aspecto, T0 = jan.z * tV, T1 = jan.w * tV;
    psi = psiS; th = thS;
    float sx = 0f, sz = 0f; foreach (var p in pts) { if (!Usar(p)) continue; var d = (Vector3)p - C; float m = Mathf.Max(d.magnitude, 1e-3f); sx += d.x / m; sz += d.z / m; }
    float refA = (sx * sx + sz * sz) > 1e-8f ? Mathf.Atan2(sx, sz) : psiS;
    for (int it = 0; it < 4; it++) {
      if (!yawFixo) {
        float lo = float.NegativeInfinity, hi = float.PositiveInfinity;   // ψ − refA, desenrolado
        foreach (var p in pts) {
          if (!Usar(p)) continue;
          var d = (Vector3)p - C; float h = Mathf.Sqrt(d.x * d.x + d.z * d.z); if (h < 1e-3f) continue;
          float c = Wrap(Mathf.Atan2(d.x, d.z) - refA);
          if (Beta(jan.x * tH, +1f, p.w, h, d.y, th, out var bLo)) hi = Mathf.Min(hi, c - bLo);
          if (Beta(jan.y * tH, -1f, p.w, h, d.y, th, out var bHi)) lo = Mathf.Max(lo, c - bHi);
        }
        float atual = Wrap(psiS - refA);
        float rel = lo <= hi ? Mathf.Clamp(atual, lo, hi) : 0.5f * (lo + hi);
        if (float.IsInfinity(rel) || float.IsNaN(rel)) rel = atual;
        psi = refA + rel;
      }
      float plo = -1.4f, phi = 1.45f;   // limites do CameraRig em 1ª pessoa
      foreach (var p in pts) {
        if (!Usar(p)) continue;
        var d = (Vector3)p - C; float h = Mathf.Sqrt(d.x * d.x + d.z * d.z);
        float hc = h * Mathf.Cos(Mathf.Atan2(d.x, d.z) - psi), eps = Mathf.Atan2(d.y, hc);
        if (hc <= 1e-3f) continue;   // atrás/de lado: o yaw resolve primeiro
        float rp = Mathf.Max(Mathf.Sqrt(hc * hc + d.y * d.y), 1e-3f);
        plo = Mathf.Max(plo, eps - Mathf.Atan(T1) + Mathf.Asin(Mathf.Min(1f, p.w / (rp * Mathf.Sqrt(1f + T1 * T1)))));
        phi = Mathf.Min(phi, eps - Mathf.Atan(T0) - Mathf.Asin(Mathf.Min(1f, p.w / (rp * Mathf.Sqrt(1f + T0 * T0)))));
      }
      th = plo <= phi ? Mathf.Clamp(thS, plo, phi) : 0.5f * (plo + phi);
    }
    return Cabe(psi, th, fov, jan, 0.01f);
  }

  float ResolverComFov(float psiS, float thS, float fov0, Vector4 jan, bool yawFixo, out float psi, out float th) {
    if (Resolver(psiS, thS, fov0, jan, yawFixo, out psi, out th)) return fov0;
    float hiF = Mathf.Max(fov0, fovMax);
    if (!Resolver(psiS, thS, hiF, jan, yawFixo, out var ps2, out var th2)) { psi = ps2; th = th2; return hiF; }
    float loF = fov0; psi = ps2; th = th2;
    for (int i = 0; i < 16; i++) { float mF = 0.5f * (loF + hiF); if (Resolver(psiS, thS, mF, jan, yawFixo, out var a, out var b)) { hiF = mF; psi = a; th = b; } else loF = mF; }
    return hiF;
  }

  Vector3 CPara(float psi, float th) => fp ? ancora - Frente(psi, th) * afast : posBase;

  // 2 passadas na 1ª pessoa (C depende da mira); giro ≤ yawMax sobre psi0, o resto pelo FOV
  float Planejar(float psi0, float psiS, float thS, float fov0, Vector4 jan, out float psi, out float th) {
    float yawMax = yawMaxGraus * Mathf.Deg2Rad, fov = fov0; psi = psiS; th = thS;
    for (int passo = 0; passo < (fp ? 2 : 1); passo++) {
      C = passo == 0 ? CPara(psiS, thS) : CPara(psi, th);
      fov = ResolverComFov(psiS, thS, fov0, jan, false, out psi, out th);
      float dy = Wrap(psi - psi0);
      if (Mathf.Abs(dy) > yawMax) { float psF = psi0 + Mathf.Sign(dy) * yawMax; fov = ResolverComFov(psF, th, fov0, jan, true, out psi, out th); }
    }
    return fov;
  }

  static bool AncoraFP(out Vector3 a) { var v = PipaVerse.CameraRig.AncoraMaosFP; a = v ?? Vector3.zero; return v.HasValue; }

  void Calcular(out Quaternion rotQ, out Vector3 posQ) {
    garantiaUltima = false; cabeu = true; motivo = ""; aspecto = cam.aspect; fovMax = fovBase + fovExtraMax;
    fp = rig != null && rig.primeiraPessoa && AncoraFP(out ancora); afast = fp ? rig.AfastamentoAtualFP : 0f;
    C = posBase;
    pts.Clear(); rvAtual = null;
    if (pj.InWorld) {
      var pp = pj.Active ? pj.PosicaoVista : pj.position; pts.Add(new Vector4(pp.x, pp.y, pp.z, raioPipa));
      rvAtual = Rival(pp);
      if (rvAtual != null) { pts.Add(new Vector4(rvAtual.position.x, rvAtual.position.y, rvAtual.position.z, raioPipa));
        if (pj.Active && rvAtual.Active && Cruzamento(pj, rvAtual, out var mc)) pts.Add(new Vector4(mc.x, mc.y, mc.z, raioCruz)); }
    }
    bool algum = false; foreach (var p in pts) if (Usar(p)) algum = true;

    var f0 = rotBase * Vector3.forward; float psi0 = Mathf.Atan2(f0.x, f0.z), th0 = Mathf.Asin(Mathf.Clamp(f0.y, -1f, 1f));
    var jan = new Vector4(2f * margem - 1f, 1f - 2f * margem, 2f * (legenda + folgaLegenda) - 1f, 1f - 2f * margem);
    var janDura = new Vector4(2f * margemDura - 1f, 1f - 2f * margemDura, 2f * legenda - 1f, 1f - 2f * margemDura);

    float alvoYaw = 0f, alvoPitch = 0f, alvoFov = 0f;
    if (algum) {
      float fovN = Planejar(psi0, psi0, th0, fovBase, jan, out var ps, out var th);
      alvoYaw = Wrap(ps - psi0); alvoPitch = th - th0; alvoFov = fovN - fovBase;
    }
    alvoYaw = dYaw + Wrap(alvoYaw - dYaw);   // alvo desenrolado perto do atual
    float dt = Time.deltaTime;
    if (dt > 0f) {
      dYaw = Mathf.SmoothDamp(dYaw, alvoYaw, ref vYaw, tempoSuave, Mathf.Infinity, dt);
      dPitch = Mathf.SmoothDamp(dPitch, alvoPitch, ref vPitch, tempoSuave, Mathf.Infinity, dt);
      dFov = Mathf.SmoothDamp(dFov, alvoFov, ref vFov, tempoSuave, Mathf.Infinity, dt);
    }
    float yawMax = yawMaxGraus * Mathf.Deg2Rad;
    dYaw = Mathf.Clamp(Wrap(dYaw), -yawMax, yawMax); dFov = Mathf.Clamp(dFov, 0f, fovExtraMax);
    if (Mathf.Abs(dYaw) < 1e-5f) dYaw = 0f;
    if (Mathf.Abs(dPitch) < 1e-5f) dPitch = 0f;
    if (dFov < 1e-4f) dFov = 0f;
    if (algum) {
      C = CPara(psi0 + dYaw, th0 + dPitch);
      if (!Cabe(psi0 + dYaw, th0 + dPitch, fovBase + dFov, janDura, 0f)) {   // a suavização atrasou demais: garante
        float fovG = Planejar(psi0, psi0 + dYaw, th0 + dPitch, fovBase + dFov, janDura, out var pg, out var tg);
        dYaw = Mathf.Clamp(Wrap(pg - psi0), -yawMax, yawMax); dPitch = tg - th0; dFov = Mathf.Clamp(fovG - fovBase, 0f, fovExtraMax); garantiaUltima = true;
      }
    }
    float psiF = psi0 + dYaw, thF = Mathf.Clamp(th0 + dPitch, -1.4f, 1.45f);
    rotQ = Quaternion.Euler(-thF * Mathf.Rad2Deg, psiF * Mathf.Rad2Deg, 0f); posQ = posBase;
    if (fp) {
      float a = afast; var m = PipaVerse.MaosPipaPrimeiraPessoa.Ativa;
      if (m != null && rig.afastamentoMaxFP > 0f) {   // o corpo (pescoço, ombros, mochila) não pode entrar na imagem com a mira nova
        float tv = Mathf.Tan((fovBase + dFov) * 0.5f * Mathf.Deg2Rad);
        a = Mathf.Min(a, m.AfastamentoLivre(ancora, rotQ * Vector3.forward, rotQ * Vector3.up, rotQ * Vector3.right, tv, tv * aspecto, cam.nearClipPlane, rig.afastamentoMaxFP));
      }
      posQ = ancora - (rotQ * Vector3.forward) * Mathf.Max(0f, a);
    }
    C = posQ;   // conferência final com a posição que será aplicada
    if (algum && !Cabe(psiF, thF, fovBase + dFov, janDura, 0f)) {
      cabeu = false;
      motivo = dFov >= fovExtraMax - 1e-3f ? $"FOV no teto (+{fovExtraMax:0}°)" : Mathf.Abs(dYaw) >= yawMax - 1e-4f ? $"yaw no limite ({yawMaxGraus:0}°)"
             : (thF <= -1.4f + 1e-4f || thF >= 1.45f - 1e-4f) ? "pitch no limite do rig" : "pontos não cabem juntos";
    }
  }

  void Relatar() {
    if (Time.frameCount % 6 != 0 && cabeu) return;
    var s = new System.Text.StringBuilder();
    s.Append($"q{Time.frameCount} pontos {pts.Count} rival {(rvAtual != null ? rvAtual.state.ToString() : "nenhuma")} 1ªp {fp} | Δyaw {dYaw * Mathf.Rad2Deg:0.0}° Δpitch {dPitch * Mathf.Rad2Deg:0.0}° fov {fovBase:0.0}+{dFov:0.0}°{(garantiaUltima ? " GARANTIA" : "")}{(cabeu ? "" : " FORA: " + motivo)} |");
    float tV = Mathf.Tan((fovBase + dFov) * 0.5f * Mathf.Deg2Rad), tH = tV * aspecto; var tr = cam.transform;
    foreach (var p in pts) {
      var d = (Vector3)p - tr.position; float z = Vector3.Dot(d, tr.forward);
      if (z > 0f) s.Append($" ({0.5f + 0.5f * Vector3.Dot(d, tr.right) / (z * tH):0.00},{0.5f + 0.5f * Vector3.Dot(d, tr.up) / (z * tV):0.00},z{z:0})");
      else s.Append(" (atrás)");
    }
    relatorio = s.ToString();
  }
}
