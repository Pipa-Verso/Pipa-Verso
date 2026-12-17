using System; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
// T06 (21/10): SIMULAÇÃO FÍSICA em modo de edição, numa cena de pré-visualização separada (não mexe na ReeloCity nem no Play).
// Monta um corpo de 16 partes com as MASSAS REAIS do CorpoAtivo (Defs × massaTotal), juntas com limite e músculo fraco,
// chão sólido, e aplica cada caso de impulso do jogo de dois jeitos: ANTES (código antigo, reproduzido literalmente) e DEPOIS
// (chamando o código NOVO do jogo, PipaVerse.GTA4.ImpulsoRealista, por reflexão). Mede: maior velocidade de parte logo após
// o impulso, velocidade do centro de massa, deslocamento horizontal do centro de massa em 3 s e a altura máxima que ele sobe.
public static class Script {
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).FirstOrDefault(t => t != null);
  // posição (m) de cada parte, adulto 1,75 m em pé, olhando +Z, na ordem de ParteCorpo
  static readonly Vector3[] Pos = {
    new Vector3(0,0.95f,0), new Vector3(0,1.12f,0), new Vector3(0,1.33f,0), new Vector3(0,1.62f,0.02f),
    new Vector3(-0.1f,0.72f,0), new Vector3(-0.1f,0.32f,0), new Vector3(-0.1f,0.05f,0.06f),
    new Vector3(0.1f,0.72f,0), new Vector3(0.1f,0.32f,0), new Vector3(0.1f,0.05f,0.06f),
    new Vector3(-0.2f,1.30f,0), new Vector3(-0.22f,1.04f,0), new Vector3(-0.23f,0.82f,0),
    new Vector3(0.2f,1.30f,0), new Vector3(0.22f,1.04f,0), new Vector3(0.23f,0.82f,0) };
  static readonly int[] Pai = { -1,0,1,2, 0,4,5, 0,7,8, 2,10,11, 2,13,14 };
  static readonly Vector3[] Tam = {
    new Vector3(0.32f,0.18f,0.2f), new Vector3(0.28f,0.18f,0.18f), new Vector3(0.36f,0.24f,0.22f), new Vector3(0.18f,0.22f,0.2f),
    new Vector3(0.14f,0.4f,0.14f), new Vector3(0.1f,0.4f,0.1f), new Vector3(0.1f,0.08f,0.24f),
    new Vector3(0.14f,0.4f,0.14f), new Vector3(0.1f,0.4f,0.1f), new Vector3(0.1f,0.08f,0.24f),
    new Vector3(0.09f,0.26f,0.09f), new Vector3(0.08f,0.24f,0.08f), new Vector3(0.07f,0.16f,0.04f),
    new Vector3(0.09f,0.26f,0.09f), new Vector3(0.08f,0.24f,0.08f), new Vector3(0.07f,0.16f,0.04f) };
  static float baseDesl, ultimoDesl; static float[] massas; static MethodInfo mAplicar, mCampo, mLimitar;
  static Scene cena; static PhysicsScene fis;

  static Rigidbody[] Montar(out GameObject raiz) {
    raiz = new GameObject("corpo_t06"); SceneManager.MoveGameObjectToScene(raiz, cena);
    var rbs = new Rigidbody[16];
    for (int i = 0; i < 16; i++) {
      var go = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
      go.transform.SetParent(raiz.transform, false); go.transform.position = Pos[i]; go.transform.localScale = Tam[i];
      var rb = go.AddComponent<Rigidbody>(); rb.mass = massas[i]; rb.linearDamping = 0.05f; rb.angularDamping = 0.5f;
      rb.maxDepenetrationVelocity = 3f; rb.solverIterations = 20; rb.solverVelocityIterations = 8; rbs[i] = rb;
    }
    for (int i = 1; i < 16; i++) {
      var j = rbs[i].gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = rbs[Pai[i]];
      j.autoConfigureConnectedAnchor = true; j.anchor = Vector3.zero;
      j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
      j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
      j.lowAngularXLimit = new SoftJointLimit { limit = -45f }; j.highAngularXLimit = new SoftJointLimit { limit = 45f };
      j.angularYLimit = new SoftJointLimit { limit = 30f }; j.angularZLimit = new SoftJointLimit { limit = 30f };
      j.rotationDriveMode = RotationDriveMode.Slerp; j.slerpDrive = new JointDrive { positionSpring = 4000f, positionDamper = 150f, maximumForce = 1e6f };
      j.enableCollision = false;
    }
    return rbs;
  }
  static Vector3 CM(Rigidbody[] r) { Vector3 c = Vector3.zero; float m = 0; foreach (var b in r) { c += b.worldCenterOfMass * b.mass; m += b.mass; } return c / m; }
  static Vector3 VCM(Rigidbody[] r) { Vector3 c = Vector3.zero; float m = 0; foreach (var b in r) { c += b.linearVelocity * b.mass; m += b.mass; } return c / m; }

  // roda: aplica 'impulso' (ação) no começo, depois 3 s de física (e o carro, se houver)
  static string Rodar(string nome, Action<Rigidbody[]> impulso, float vCarro = 0f) {
    var rbs = Montar(out var raiz);
    GameObject carro = null; Rigidbody rc = null;
    for (int k = 0; k < 10; k++) fis.Simulate(0.02f);      // assenta no chão
    foreach (var b in rbs) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
    var c0 = CM(rbs);
    if (vCarro > 0f) {   // caixa do carro (1,8 × 1,1 × 4,3 m), cinemática, para-choque encostando no corpo, andando em +Z
      carro = GameObject.CreatePrimitive(PrimitiveType.Cube); SceneManager.MoveGameObjectToScene(carro, cena);
      UnityEngine.Object.DestroyImmediate(carro.GetComponent<MeshRenderer>());
      carro.transform.localScale = new Vector3(1.8f, 1.1f, 4.3f); carro.transform.position = new Vector3(0, 0.75f, -2.15f - 0.12f);
      rc = carro.AddComponent<Rigidbody>(); rc.isKinematic = true;
    }
    impulso(rbs);
    float pico = 0f; int pPico = 0; float vcmH0 = 0f;
    float picoPasso = 0f, subida = 0f, vCar = vCarro, vcmMax = 0f;
    for (int k = 0; k < 150; k++) {
      if (rc != null) { if (k * 0.02f > 0.25f) vCar = Mathf.Max(0f, vCar - 7f * 0.02f); rc.MovePosition(rc.position + Vector3.forward * vCar * 0.02f); }   // freia 0,7 g depois de 0,25 s
      fis.Simulate(0.02f);
      if (k == 0) { for (int i = 0; i < 16; i++) { float sp = rbs[i].linearVelocity.magnitude; if (sp > pico) { pico = sp; pPico = i; } } var v0 = VCM(rbs); vcmH0 = new Vector2(v0.x, v0.z).magnitude; }
      if (k < 25) foreach (var b in rbs) picoPasso = Mathf.Max(picoPasso, b.linearVelocity.magnitude);
      var v = VCM(rbs); vcmMax = Mathf.Max(vcmMax, new Vector2(v.x, v.z).magnitude);
      subida = Mathf.Max(subida, CM(rbs).y - c0.y);
    }
    var c1 = CM(rbs); float desl = new Vector2(c1.x - c0.x, c1.z - c0.z).magnitude; ultimoDesl = desl;
    UnityEngine.Object.DestroyImmediate(raiz); if (carro != null) UnityEngine.Object.DestroyImmediate(carro);
    return $"  {nome,-44} | parte mais rápida no 1º passo: {pico,5:F1} m/s ({(Nomes[pPico])}) | pico 0,5 s: {picoPasso,5:F1} | centro de massa no 1º passo: {vcmH0,4:F2} m/s (máx {vcmMax,5:F2}) | sobe {subida,4:F2} m | deslocou em 3 s: {desl,5:F2} m (a mais que a base: {desl - baseDesl,5:F2} m)\n";
  }
  static readonly string[] Nomes = { "quadril","lombar","peito","cabeça","coxaE","canelaE","péE","coxaD","canelaD","péD","braçoE","antebrE","mãoE","braçoD","antebrD","mãoD" };

  static void Novo(Rigidbody[] r, Vector3 J, float dvMax, int parte = -1, float frac = 0f) {
    var pr = mAplicar.GetParameters(); var args = new object[pr.Length];
    args[0] = r; args[1] = J; args[2] = Vector3.up; args[3] = dvMax; args[4] = parte; args[5] = frac;
    for (int i = 6; i < pr.Length; i++) args[i] = pr[i].DefaultValue;
    mAplicar.Invoke(null, args);
  }
  // campo do atropelamento rápido (fatores do jogo) + teto de partes 1,2 × carro (antigo) [+ teto do centro (novo)]
  static void Atropelo(Rigidbody[] r, float v, bool novo, object at) {
    float F(string n) => (float)at.GetType().GetField(n).GetValue(at);
    var k = new float[16];
    for (int i = 1; i < 16; i++) k[i] = (i >= 4 && i <= 9) ? F("fatorPernas") : i == 1 ? F("fatorLombar") : i == 2 ? F("fatorPeito") : F("fatorCabecaBracos");
    float subida = v >= F("vCapo") ? v * F("subidaCapo") * 0.75f : v >= F("vDerrubar") ? v * 0.03f : 0f;
    mCampo.Invoke(null, new object[] { r, k, F("fatorQuadril"), Vector3.forward, v, Vector3.up, subida });
    float limV = 1.2f * Mathf.Max(v, 1f);
    foreach (var b in r) { if (b.linearVelocity.sqrMagnitude > limV * limV) b.linearVelocity = b.linearVelocity.normalized * limV; b.angularVelocity = Vector3.ClampMagnitude(b.angularVelocity, Mathf.Max(6f, limV * 1.5f)); }
    if (novo) mLimitar.Invoke(null, new object[] { r, Vector3.up, Mathf.Max(v, 1f) });
  }

  static List<string> Chamadas(MethodInfo mi) {
    var r = new List<string>(); var il = mi.GetMethodBody()?.GetILAsByteArray(); if (il == null) return r;
    for (int i = 0; i < il.Length - 4; i++) {
      byte op = il[i]; if (op != 0x28 && op != 0x6F && op != 0x73) continue;
      int tok = BitConverter.ToInt32(il, i + 1);
      try { var m = mi.Module.ResolveMethod(tok); if (m != null) r.Add(m.DeclaringType.Name + "." + m.Name); } catch { }
    }
    return r.Distinct().ToList();
  }
  public static string Run() {
    var sb = new StringBuilder();
    { // prova de que o código CARREGADO no editor é o novo (IL compilado)
      var caT = T("PipaVerse.GTA4.CorpoAtivo"); var bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
      foreach (var nome in new[] { "Empurrar", "Derrubar", "ReceberImpacto", "AtropelarAgora" })
        foreach (var mi in caT.GetMethods(bf).Where(m => m.Name == nome)) {
          var ch = Chamadas(mi);
          sb.Append($"[IL] CorpoAtivo.{nome}({mi.GetParameters().Length} args): ImpulsoRealista = {string.Join(", ", ch.Where(c => c.StartsWith("ImpulsoRealista")))} | AddForce direto = {ch.Count(c => c.StartsWith("Rigidbody.AddForce"))}\n");
        }
      var esbT = T("PipaVerse.GTA4.EsbarraoJogador"); var todas = esbT.GetMethods(bf | BindingFlags.Static).SelectMany(Chamadas).ToList();
      sb.Append($"[IL] EsbarraoJogador: Empurrar={todas.Contains("CorpoAtivo.Empurrar")} Atingir={todas.Contains("ReacaoNpc.Atingir")} Anunciar={todas.Contains("EventosUrbanos.Anunciar")} CerebroNpc.Tentar={todas.Contains("CerebroNpc.Tentar")} | VelocidadeDe existe={esbT.GetMethod("VelocidadeDe", bf | BindingFlags.Static) != null}\n");
      var tsc = T("PipaVerse.GTA4.TSairDoCaminho"); var ini = tsc.GetMethod("Iniciar"); var ctor = tsc.GetConstructors()[0];
      sb.Append($"[IL] TSairDoCaminho({string.Join(", ", ctor.GetParameters().Select(q => q.Name))}).Iniciar chama: {string.Join(", ", Chamadas(ini).Where(c => c.StartsWith("ContextoNpc")))}\n");
      var fPasso = esbT.GetField("PASSO_LADO", BindingFlags.Static | BindingFlags.NonPublic); sb.Append($"[const] EsbarraoJogador.PASSO_LADO = {fPasso?.GetRawConstantValue()} m (um passo, andando ×1,3 da velocidade base)\n");
      var pgT = T("PipaVerse.GTA4.PGatilhos"); sb.Append($"[campo] PGatilhos.esbarraoFator existe={pgT?.GetField("esbarraoFator") != null}\n");
    }
    var ca = T("PipaVerse.GTA4.CorpoAtivo"); var ir = T("PipaVerse.GTA4.ImpulsoRealista");
    if (ir == null) return "ImpulsoRealista não compilado";
    mAplicar = ir.GetMethod("Aplicar"); mCampo = ir.GetMethod("CampoAtropelamento"); mLimitar = ir.GetMethod("LimitarCentro");
    var defs = (Array)ca.GetField("Defs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    var fM = defs.GetType().GetElementType().GetField("massa");
    var pq = T("PipaVerse.GTA4.ParametrosQueda").GetProperty("Padrao", BindingFlags.Static | BindingFlags.Public).GetValue(null);
    float M = (float)pq.GetType().GetField("massaTotal").GetValue(pq);
    var g = pq.GetType().GetField("gatilhos").GetValue(pq); var at = pq.GetType().GetField("atropelamento").GetValue(pq);
    var fx = g.GetType().GetField("impulsoEmpurrao").GetValue(g); float empMax = (float)fx.GetType().GetField("max").GetValue(fx);
    var fg = g.GetType().GetField("impulsoGolpe").GetValue(g); float golMax = (float)fg.GetType().GetField("max").GetValue(fg);
    float lDer = (float)g.GetType().GetField("limiarDerrubar").GetValue(g);
    float vEsb = (float)at.GetType().GetField("vEsbarrao").GetValue(at);
    massas = new float[16]; for (int i = 0; i < 16; i++) massas[i] = M * (float)fM.GetValue(defs.GetValue(i));
    float D(string n) => (float)ir.GetField(n).GetValue(null);
    sb.Append($"massas reais (kg): {string.Join(" ", massas.Select((m, i) => Nomes[i] + "=" + m.ToString("F2")))} | total {massas.Sum():F1}\n");
    sb.Append($"parâmetros do jogo: impulsoEmpurrao.max={empMax} N·s impulsoGolpe.max={golMax} limiarDerrubar={lDer} vEsbarrao={vEsb} | novo: DvEmpurraoMax={D("DvEmpurraoMax")} DvGolpeMax={D("DvGolpeMax")} DvNocauteMax={D("DvNocauteMax")} DvLocalMax={D("DvLocalMax")}\n");

    cena = EditorSceneManager.NewPreviewScene(); fis = cena.GetPhysicsScene();
    var chao = GameObject.CreatePrimitive(PrimitiveType.Cube); SceneManager.MoveGameObjectToScene(chao, cena);
    chao.transform.localScale = new Vector3(200, 1, 200); chao.transform.position = new Vector3(0, -0.5f, 0);
    var pm = new PhysicsMaterial("asfalto") { dynamicFriction = 0.7f, staticFriction = 0.8f }; chao.GetComponent<Collider>().sharedMaterial = pm;

    try {
      var J = Vector3.forward;
      sb.Append("\n0) BASE: corpo de teste parado, SEM impulso (o boneco de teste não tem o equilíbrio do jogo e desaba sozinho — esse deslocamento é descontado na coluna 'a mais')\n");
      baseDesl = 0f; sb.Append(Rodar("BASE sem impulso", r => { })); baseDesl = ultimoDesl;
      float jKO = Mathf.Max(lDer, golMax * 2.5f);
      sb.Append("\n1) EMPURRÃO DA LUTA (teep/circular/joelhada, NPC empurra) — impulsoEmpurrao.max\n");
      sb.Append(Rodar("ANTES 60% peito + 40% quadril, " + empMax + " N·s", r => { r[2].AddForce(J * empMax * 0.6f, ForceMode.Impulse); r[0].AddForce(J * empMax * 0.4f, ForceMode.Impulse); }));
      sb.Append(Rodar("DEPOIS corpo inteiro, " + empMax + " N·s", r => Novo(r, J * empMax, D("DvEmpurraoMax"))));
      sb.Append("\n2) SOCO COMUM no rosto — impulsoGolpe.max\n");
      sb.Append(Rodar("ANTES tudo na cabeça, " + golMax + " N·s", r => r[3].AddForceAtPosition(J * golMax, r[3].worldCenterOfMass, ForceMode.Impulse)));
      sb.Append(Rodar("DEPOIS corpo inteiro + extra na cabeça", r => Novo(r, J * golMax, D("DvGolpeMax"), 3, D("FracaoLocal"))));
      sb.Append("\n3) GANCHO/UPPERCUT (MELEE_KNOCK_DOWN) no rosto — max(limiarDerrubar, golpe×2,5) + nocaute (Derrubar 0,6×M no peito)\n");
      sb.Append(Rodar("ANTES " + jKO + " N·s na cabeça + 15% quadril + 42 no peito", r => { r[3].AddForceAtPosition(J * jKO, r[3].worldCenterOfMass, ForceMode.Impulse); r[0].AddForce(J * jKO * 0.15f, ForceMode.Impulse); r[2].AddForce(J * M * 0.6f, ForceMode.Impulse); }));
      sb.Append(Rodar("DEPOIS corpo inteiro (teto 1,5 m/s) + nocaute", r => { Novo(r, J * jKO, D("DvNocauteMax"), 3, D("FracaoLocal"));
        float falta = Mathf.Clamp(D("DvNocauteMax") - Vector3.Dot(VCM(r), J), 0f, 0.6f); if (falta > 0f) Novo(r, J * M * falta, D("DvNocauteMax")); }));
      sb.Append("\n4) ATROPELAMENTO LENTO (v < vEsbarrao): carro a 1,4 m/s, pessoa parada\n");
      float vl = 1.4f;
      sb.Append(Rodar("ANTES Empurrar(70×v×1,2) 60/40", r => { float j = M * vl * 1.2f; r[2].AddForce(J * j * 0.6f, ForceMode.Impulse); r[0].AddForce(J * j * 0.4f, ForceMode.Impulse); }, vl));
      sb.Append(Rodar("DEPOIS Empurrar(70×v) corpo inteiro", r => Novo(r, J * M * vl, D("DvEmpurraoMax")), vl));
      foreach (var kmh in new[] { 20f, 30f, 50f }) {
        float v = kmh / 3.6f;
        // Searle (reconstrução forense, pedestre lançado): distância máxima d = v²(1+μ²)/(2μg), μ = 0,7
        float searle = v * v * (1 + 0.49f) / (2 * 0.7f * 9.81f);
        sb.Append($"\n5) ATROPELAMENTO de frente a {kmh} km/h ({v:F1} m/s), carro freia 0,7 g após 0,25 s — referência real (Searle, μ 0,7): até {searle:F1} m\n");
        sb.Append(Rodar("ANTES campo + teto 1,2×carro por parte", r => Atropelo(r, v, false, at), v));
        sb.Append(Rodar("DEPOIS + centro de massa ≤ velocidade do carro", r => Atropelo(r, v, true, at), v));
      }
      sb.Append("\n6) ESBARRÃO do jogador correndo (EsbarraoJogador): impulso físico = 0 (só TSairDoCaminho)\n");
      sb.Append(Rodar("DEPOIS sem impulso", r => { }));
    } finally { EditorSceneManager.ClosePreviewScene(cena); UnityEngine.Object.DestroyImmediate(pm); }
    var txt = sb.ToString();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T06_npcs_lancados/sim_t06.txt", txt);
    return txt;
  }
}
