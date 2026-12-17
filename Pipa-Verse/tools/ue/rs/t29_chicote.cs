using System; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
using UnityEngine; using UnityEngine.Playables; using UnityEngine.Animations; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
// T06 (21/10, 3ª rodada): SIMULAÇÃO COM O CorpoAtivo DO JOGO, em modo de edição (sem Play).
// Um corpo humano de verdade (o avatar de um morador da cena, clonado; se não houver, o HumanM_Model adulto) recebe o componente
// REAL PipaVerse.GTA4.CorpoAtivo, monta o esqueleto físico com o Montar() do jogo e os eventos chamam os métodos REAIS do jogo:
// Atropelar(vCarro, ponto, carro) com um carro de verdade do jogo (CarroDeTeste: caixa 1,8 × 1,44 × 4,3 m + capô do
// CapoTemporario), Empurrar(J, variante), ReceberImpacto(ponto, J, parte, Tiro, variante) e Derrubar(). A cada passo fixo
// (0,02 s) roda o FixedUpdate REAL do CorpoAtivo (comportamentos, músculos, LimitarVelocidades, teto do arremesso) e o passo da
// física numa cena de pré-visualização (a ReeloCity não é simulada nem gravada). O chão é sólido nas duas cenas (o raio do jogo
// procura o chão na física principal: um chão-espelho temporário no mesmo lugar, apagado no fim desta mesma chamada).
// O tempo do jogo (Time.time) não anda em modo de edição: os carimbos de tempo do CorpoAtivo/capô são recuados 0,02 s por passo
// (equivale a Time.time avançar 0,02 s). O carro freia como o trânsito do jogo depois de atropelar (TrafegoCidade: freiaAte →
// AEmerg 7,5 m/s², linhas 1068/1568), exceto no caso "carro não freia" (o corpo vai junto, nunca mais rápido que o carro).
// ARG: "ANTES" ou "DEPOIS" (rótulo do arquivo de saída).
public static class Script {
  const string ROTULO = "@ARG@";
  const int SEMENTES = @SEM@;
  const bool DEPURAR = @DEP@;
  const string PARAMS = "@PAR@";   // ajustes do ImpulsoRealista só nesta chamada ("Nome=valor;..."), devolvidos no fim
  static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).FirstOrDefault(t => t != null);
  const BindingFlags BI = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  static Scene cena; static PhysicsScene fis; static Type tCA, tCarro, tCapo; static GameObject modeloFonte; static string nomeModelo;
  static readonly Vector3 BASE = new Vector3(15000f, 0f, 15000f);   // y = 0 (o jogo usa Plano() com y = 0 nos alvos do passo); longe da cidade
  static float g_dt = 0.02f;

  static object F(object o, string n) { var f = o.GetType().GetField(n, BI); return f?.GetValue(o); }
  static void SetF(object o, string n, object v) { var f = o.GetType().GetField(n, BI); if (f != null) f.SetValue(o, v); }
  static object Call(object o, string n, params object[] a) {
    var ms = o.GetType().GetMethods(BI).Where(m => m.Name == n && m.GetParameters().Length == a.Length).ToArray();
    if (ms.Length == 0) throw new Exception("sem método " + n + "/" + a.Length);
    return ms[0].Invoke(o, a);
  }

  // Em modo de edição Time.time = 0 e não anda. Os carimbos de tempo do CorpoAtivo (valores "Time.time + x") e o fim do capô
  // são recuados dt a cada passo: é o mesmo que Time.time avançar dt. fimSolto (0 = desligado) tem a mesma regra do jogo
  // (linha "agora > fimSolto && fimSolto > 0": cabeça/braços voltam à rigidez) feita aqui no passo em que ele venceria.
  static readonly string[] Carimbos = { "fimEstado", "fimBracos", "fimFlinch", "tInicioQueda", "ultimoImpacto", "fimDorColuna", "tAlcance", "fimAlcance", "tPernaCede", "tApoio", "fimLimiteVel", "tUltimoTropeco", "tFimPasso", "fim" };
  static void AvancarTempo(object o, float dt) {
    if (o == null) return;
    foreach (var n in Carimbos) { var f = o.GetType().GetField(n, BI); if (f != null && f.FieldType == typeof(float)) f.SetValue(o, (float)f.GetValue(o) - dt); }
    var fs = o.GetType().GetField("fimSolto", BI);
    if (fs != null) {
      float v = (float)fs.GetValue(o);
      if (v > 0f) {
        if (v - dt <= 0f) {   // venceu: a mesma coisa que o jogo faz
          fs.SetValue(o, 0f);
          var partes = (Array)F(o, "partes");
          for (int i = 1; i < partes.Length; i++) if (i == 3 || i >= 10) SetF(partes.GetValue(i), "multAlvo", 1f);
        } else fs.SetValue(o, v - dt);
      }
    }
  }

  static Rigidbody[] Rbs(Component ca) {
    var partes = (Array)F(ca, "partes"); var r = new Rigidbody[partes.Length];
    for (int i = 0; i < partes.Length; i++) r[i] = (Rigidbody)F(partes.GetValue(i), "rb");
    return r;
  }
  static Vector3 CM(Rigidbody[] r) { Vector3 c = Vector3.zero; float m = 0; foreach (var b in r) { c += b.worldCenterOfMass * b.mass; m += b.mass; } return c / m; }
  static Vector3 VCM(Rigidbody[] r) { Vector3 c = Vector3.zero; float m = 0; foreach (var b in r) { c += b.linearVelocity * b.mass; m += b.mass; } return c / m; }
  static float H(Vector3 v) => new Vector2(v.x, v.z).magnitude;

  class Corpo { public GameObject raiz; public Component ca; public Rigidbody[] rbs; public float massa; public Transform sombra; public Transform[] ossos; public Vector3[] lp; public Quaternion[] lr; }

  // pose parada (idle) do clipe HumanM@Idle01 no Animator do corpo — o jogo tem o Animator tocando o idle; em modo de edição o
  // Animator não roda, então a pose é avaliada uma vez (PlayableGraph.Evaluate) e reposta antes de cada "LateUpdate".
  static string poseIdle = "pose padrão do modelo";
  static void PoseIdle(GameObject go) {
    var an = go.GetComponentInChildren<Animator>();
    var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Animacoes/AssetStore/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    if (an == null || clip == null) return;
    var g = PlayableGraph.Create("t06_idle");
    try {
      var saida = AnimationPlayableOutput.Create(g, "s", an); var cp = AnimationClipPlayable.Create(g, clip); cp.SetTime(0.5); saida.SetSourcePlayable(cp);
      g.Evaluate(0f); poseIdle = "idle " + clip.name + " (0,5 s)";
    } catch (Exception e) { poseIdle = "pose padrão (idle falhou: " + e.Message + ")"; }
    finally { g.Destroy(); }
  }
  static void GuardarPose(Corpo c) {
    var an = c.raiz.GetComponentInChildren<Animator>(); c.ossos = an.GetComponentsInChildren<Transform>(true).Where(t => t != c.raiz.transform).ToArray();
    c.lp = c.ossos.Select(t => t.localPosition).ToArray(); c.lr = c.ossos.Select(t => t.localRotation).ToArray();
  }
  // o que o LateUpdate do jogo faz com a física (sem a escrita visual): o Animator repõe a pose idle, a raiz segue o corpo caído,
  // a pose animada é capturada, o peso da mistura e o tempo do estado andam, e o corpo dorme quando volta à animação
  static void LateUpdateDoJogo(Corpo c, float dt) {
    for (int i = 0; i < c.ossos.Length; i++) { c.ossos[i].localPosition = c.lp[i]; c.ossos[i].localRotation = c.lr[i]; }
    var partes = (Array)F(c.ca, "partes"); if (partes == null) return;
    for (int i = 0; i < partes.Length; i++) { var p = partes.GetValue(i); SetF(p, "animPosAnt", F(p, "animPos")); }
    if (!(bool)F(c.ca, "acordado")) { Call(c.ca, "Capturar"); return; }
    if ((bool)tCA.GetProperty("NoChao").GetValue(c.ca)) Call(c.ca, "SeguirRaiz");
    for (int i = 0; i < c.ossos.Length; i++) { c.ossos[i].localPosition = c.lp[i]; c.ossos[i].localRotation = c.lr[i]; }
    Call(c.ca, "Capturar");
    SetF(c.ca, "dtAnim", dt);
    float peso = (float)F(c.ca, "peso"), alvo = (float)F(c.ca, "pesoAlvo"), vel = (float)F(c.ca, "velPeso");
    SetF(c.ca, "peso", Mathf.MoveTowards(peso, alvo, dt * vel));
    SetF(c.ca, "tEstado", (float)F(c.ca, "tEstado") + dt);
    if (tCA.GetProperty("Estado").GetValue(c.ca).ToString() == "Animado" && (float)F(c.ca, "peso") <= 0.001f && (bool)F(c.ca, "cinematico")) {
      float td = (float)F(c.ca, "tDormir") + dt; SetF(c.ca, "tDormir", td); if (td > (float)F(c.ca, "dormirApos")) Call(c.ca, "Dormir");
    }
  }

  static Corpo Criar(Vector3 pos, Quaternion rot, List<GameObject> lixo) {
    var go = UnityEngine.Object.Instantiate(modeloFonte); go.name = "T06_pessoa";
    SceneManager.MoveGameObjectToScene(go, cena); lixo.Add(go);
    go.SetActive(true);
    go.transform.SetPositionAndRotation(pos, rot);
    PoseIdle(go);
    var mDe = tCA.GetMethod("De", BindingFlags.Static | BindingFlags.Public);
    var ca = (Component)mDe.Invoke(null, new object[] { go, true });
    if (ca == null) throw new Exception("CorpoAtivo.De devolveu null (sem Animator humanoide)");
    SetF(ca, "protegerPorMusculos", false);    // só a 2ª camada visual (músculos do Humanoid); a física é a mesma
    bool ok = (bool)tCA.GetMethod("Montar").Invoke(ca, null);
    if (!ok) throw new Exception("Montar() falhou");
    var sombra = (Transform)F(ca, "sombra");
    SceneManager.MoveGameObjectToScene(sombra.gameObject, cena); lixo.Add(sombra.gameObject);
    var rbs = Rbs(ca);
    // colisões com o próprio dono (o jogo faz isso no Montar; refeito depois da troca de cena)
    var cols = (Collider[])tCA.GetMethod("Colisores").Invoke(ca, null);
    foreach (var c in go.GetComponentsInChildren<Collider>(true)) if (!c.transform.IsChildOf(sombra)) foreach (var p in cols) if (p != null) Physics.IgnoreCollision(p, c, true);
    Physics.SyncTransforms();
    var cr = new Corpo { raiz = go, ca = ca, rbs = rbs, massa = rbs.Sum(b => b.mass), sombra = sombra };
    GuardarPose(cr);
    return cr;
  }

  static void Limpar(Corpo c) {
    if (c == null || c.ca == null) return;
    try { Call(c.ca, "DesregistrarContatos"); } catch { }
    try { Call(c.ca, "DestruirGrafoLevantar"); } catch { }
  }

  // carro do jogo (CarroDeTeste = IVelocidadeVeiculo), cinemático, para-choque encostado na pessoa, andando em +Z
  static Component Carro(float zFrente, float v, List<GameObject> lixo) {
    var go = new GameObject("T06_carro"); SceneManager.MoveGameObjectToScene(go, cena); lixo.Add(go);
    go.transform.SetPositionAndRotation(new Vector3(BASE.x, BASE.y, zFrente - 2.15f), Quaternion.identity);
    var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.72f, 0f); bc.size = new Vector3(1.8f, 1.44f, 4.3f);
    var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None;
    var car = go.AddComponent(tCarro);
    tCarro.GetField("velocidade").SetValue(car, Vector3.forward * v); tCarro.GetField("percursoMax").SetValue(car, 60f);
    Call(car, "Awake");
    return car;
  }

  class Res { public string linha; public float desl, vcmMax, parteMax, parteMax05, vcm1, subida, tFim, carroAnda, folgaMin; public bool caiu; public string estadoFim; }

  // roda o caso: 'evento' dispara no 1º passo; depois N passos de FixedUpdate real + física
  static Res Rodar(string nome, Func<Corpo, Component, Vector3> evento, float vCarro, bool carroFreia, float aEmerg, List<string> erros) {
    var lixo = new List<GameObject>(); Corpo c = null; var r = new Res();
    try {
      // pessoa atravessando a rua (olha para +X); carro vindo em +Z bate de lado — o caso mais comum na rua
      c = Criar(BASE, Quaternion.LookRotation(Vector3.right), lixo);
      var c0 = CM(c.rbs);
      Component car = null; Rigidbody rc = null; float vCar = vCarro; float zCarro0 = 0f;
      if (vCarro > 0f) {
        float zMin = float.MaxValue; foreach (var col in (Collider[])tCA.GetMethod("Colisores").Invoke(c.ca, null)) zMin = Mathf.Min(zMin, col.bounds.min.z);
        car = Carro(zMin - 0.01f, vCarro, lixo); rc = car.GetComponent<Rigidbody>(); zCarro0 = rc.position.z;
      }
      Vector3 dirEv = evento(c, car);
      var dirH = new Vector3(dirEv.x, 0f, dirEv.z).normalized;
      Component capo = car != null ? car.GetComponentInChildren(tCapo, true) : null;
      string estouro = null, chic = ""; bool caiu = false; float parteMax = 0f, parte05 = 0f, vcmMax = 0f, subida = 0f, folgaMin = float.MaxValue; int passos = 200;
      float fimT = passos * g_dt; string est = "";
      for (int k = 0; k < passos; k++) {
        AvancarTempo(c.ca, g_dt); if (capo == null && car != null) capo = car.GetComponentInChildren(tCapo, true); if (capo != null) AvancarTempo(capo, g_dt);
        if (car != null) {
          if (carroFreia && k > 0) vCar = Mathf.Max(0f, vCar - aEmerg * g_dt);
          tCarro.GetField("velocidade").SetValue(car, Vector3.forward * vCar);
          Call(car, "FixedUpdate");
        }
        Call(c.ca, "FixedUpdate");
        fis.Simulate(g_dt);
        LateUpdateDoJogo(c, g_dt);                                          // 1 quadro por passo fixo (50 q/s)
        if (capo != null && ((Behaviour)capo).isActiveAndEnabled) Call(capo, "Update");
        var estado = tCA.GetProperty("Estado").GetValue(c.ca).ToString();
        if (estado == "Caido" && !caiu && DEPURAR) {
          var pts = (Array)F(c.ca, "partes"); var pe1 = c.rbs[6].position; var pe2 = c.rbs[9].position; var bse = (pe1 + pe2) * 0.5f; var cmx = CM(c.rbs);
          var peito = c.rbs[2].transform.rotation * Vector3.up;
          var anq = (Vector3)F(pts.GetValue(0), "animPos");
          estouro = (estouro ?? "") + $" | QUEDA no passo {k} ({k * g_dt:F2} s): CoM−base {H(cmx - bse):F2} m, peito inclinado {Vector3.Angle(peito, Vector3.up):F0}°, cima {(Vector3)F(c.ca, "cimaMundo")}, quadril físico {c.rbs[0].position - BASE} animado {anq - BASE}, passos {F(c.ca, "passos")}, maxSteps {F(F(c.ca, "cb"), "maxSteps")}, abort {F(F(c.ca, "cb"), "balanceAbortThreshold")}";
        }
        if (estado == "Caido") caiu = true;
        var vcmK = VCM(c.rbs); for (int bi = 0; bi < c.rbs.Length; bi++) { var b = c.rbs[bi]; float s = b.linearVelocity.magnitude; if (s > parteMax) { var ptsD = (Array)F(c.ca, "partes"); chic = $"parte {F(ptsD.GetValue(bi), "id")} ({b.mass:F1} kg) {s:F1} m/s no passo {k} ({k * g_dt:F2} s) estado {estado} cinem={b.isKinematic} rel.CoM={(b.linearVelocity - vcmK).magnitude:F1} ang={b.angularVelocity.magnitude:F1} rad/s"; } parteMax = Mathf.Max(parteMax, s); if (k < 25) parte05 = Mathf.Max(parte05, s);
          if (s > 20f && estouro == null) estouro = $"passo {k} ({k * g_dt:F2} s) parte {bi} a {s:F0} m/s, estado {estado}, suporte {(float)F(c.ca, "suporte"):F2}, cinemático {b.isKinematic}"; }
        var v = VCM(c.rbs); vcmMax = Mathf.Max(vcmMax, H(v));
        if (k == 0) r.vcm1 = H(v);
        subida = Mathf.Max(subida, CM(c.rbs).y - c0.y);
        est = estado;
        if (estado == "Levantando") { fimT = (k + 1) * g_dt; break; }   // deitou no lugar final e começou a levantar
      }
      if (rc != null) {   // no fim: onde o carro parou × a parte do corpo mais para trás (positivo = o carro parou antes do corpo)
        float zFr = rc.position.z + 2.15f; float minZ = float.MaxValue;
        foreach (var b in c.rbs) foreach (var col in b.GetComponentsInChildren<Collider>()) minZ = Mathf.Min(minZ, col.bounds.min.z);
        folgaMin = minZ - zFr; r.carroAnda = rc.position.z - zCarro0;
      }
      var c1 = CM(c.rbs);
      var d = c1 - c0; d.y = 0f;
      r.desl = vCarro > 0f ? Vector3.Dot(d, Vector3.forward) : d.magnitude; r.vcmMax = vcmMax; r.parteMax = parteMax; r.parteMax05 = parte05; r.subida = subida; r.caiu = caiu; r.tFim = fimT; r.estadoFim = est;
      r.folgaMin = folgaMin;
      r.linha = $"  {nome,-46} | massa {c.massa,4:F1} kg | caiu: {(caiu ? "SIM" : "não")} ({est} em {fimT:F2} s) | centro de massa: 1º passo {r.vcm1,5:F2} m/s, máx {vcmMax,5:F2} m/s | parte mais rápida: {parteMax,5:F2} m/s (0,5 s: {parte05,5:F2}) | sobe {subida,4:F2} m | DESLOCAMENTO do centro de massa: {r.desl,5:F2} m" + (rc != null ? $" | carro andou {r.carroAnda:F2} m e parou {folgaMin*100f:F0} cm antes do corpo" : "") + "\n" + "      MAIS RAPIDA: " + chic + "
" + (estouro != null ? "      ESTOURO: " + estouro + "\n" : "");
    } catch (Exception e) { erros.Add(nome + ": " + (e.InnerException ?? e).GetType().Name + " " + (e.InnerException ?? e).Message); r.linha = "  " + nome + " | ERRO: " + (e.InnerException ?? e).Message + "\n"; }
    finally { Limpar(c); for (int i = lixo.Count - 1; i >= 0; i--) if (lixo[i] != null) UnityEngine.Object.DestroyImmediate(lixo[i]); }
    return r;
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "play/compilando: não roda";
    var sb = new StringBuilder(); var erros = new List<string>();
    tCA = T("PipaVerse.GTA4.CorpoAtivo"); tCarro = T("PipaVerse.GTA4.CarroDeTeste"); tCapo = T("PipaVerse.GTA4.CapoTemporario");
    var tTiro = T("PipaVerse.GTA4.TarefaNM"); var tVar = T("PipaVerse.GTA4.VarianteNM");
    g_dt = Time.fixedDeltaTime;
    sb.Append($"[{ROTULO}] {DateTime.Now:dd/MM HH:mm:ss} · Time.time={Time.time:F1} s (carimbos recuados por passo) · passo fixo {g_dt} s\n");
    sb.Append($"código carregado: ImpulsoRealista={(T("PipaVerse.GTA4.ImpulsoRealista") != null)} · LimitarArremesso={(T("PipaVerse.GTA4.ImpulsoRealista")?.GetMethod("LimitarArremesso") != null)} · janelaAtropelo={(tCA.GetField("janelaAtropelo", BI) != null)}\n");
    // corpo: avatar de um morador da cena (o mesmo dos NPCs do jogo), senão o HumanM_Model (adulto)
    var tMor = T("PipaVerse.Morador");
    foreach (var m in UnityEngine.Object.FindObjectsByType(tMor, FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)) {
      var mc = (Component)m; var an = mc.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.isHuman && a.avatar != null && a.GetBoneTransform(HumanBodyBones.Hips) != null && a.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0);
      if (an != null) { modeloFonte = mc.gameObject; nomeModelo = "morador da cena '" + mc.name + "' (avatar " + an.avatar.name + ")"; break; }
    }
    if (modeloFonte == null) { modeloFonte = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Animacoes/AssetStore/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx"); nomeModelo = "HumanM_Model.fbx (adulto, humanoide)"; }
    sb.Append("corpo: " + nomeModelo + "\n");
    var pq = T("PipaVerse.GTA4.ParametrosQueda").GetProperty("Padrao", BindingFlags.Static | BindingFlags.Public).GetValue(null);
    var des = F(pq, "desempenho"); float distAntes = (float)F(des, "distanciaFisica");
    var g = F(pq, "gatilhos"); var at = F(pq, "atropelamento");
    float Fx(object o, string n) => (float)F(o, n);
    float empMax = Fx(F(g, "impulsoEmpurrao"), "max"), golMax = Fx(F(g, "impulsoGolpe"), "max"), lDer = Fx(g, "limiarDerrubar");
    float aEmerg = (float)T("PipaVerse.TrafegoCidade").GetField("AEmerg").GetValue(null);
    sb.Append($"parâmetros do jogo: impulsoEmpurrao.max={empMax} N·s · impulsoGolpe.max={golMax} N·s · limiarDerrubar={lDer} · vEsbarrao={Fx(at, "vEsbarrao")} · vDerrubar={Fx(at, "vDerrubar")} · vCapo={Fx(at, "vCapo")} · freio de emergência do trânsito AEmerg={aEmerg} m/s²\n");
    // matriz de camadas (o Montar liga ignores globais): guardada e devolvida no fim
    var mat = new bool[32, 32]; for (int a = 0; a < 32; a++) for (int b = 0; b < 32; b++) mat[a, b] = Physics.GetIgnoreLayerCollision(a, b);
    SetF(des, "distanciaFisica", 1e6f);   // Admitir: o corpo de teste está longe da câmera da cena (só nesta chamada)
    var tIR = T("PipaVerse.GTA4.ImpulsoRealista"); var guardados = new List<(FieldInfo, object)>();
    if (tIR != null && PARAMS.Length > 0 && !PARAMS.StartsWith("@"))
      foreach (var kv in PARAMS.Split(';')) { var pz = kv.Split('='); if (pz.Length != 2) continue; var fi = tIR.GetField(pz[0].Trim(), BindingFlags.Static | BindingFlags.Public); if (fi == null || fi.IsLiteral) { sb.Append("parâmetro não ajustável: " + pz[0] + "\n"); continue; } guardados.Add((fi, fi.GetValue(null))); fi.SetValue(null, float.Parse(pz[1], System.Globalization.CultureInfo.InvariantCulture)); }
    if (tIR != null) sb.Append("ImpulsoRealista: " + string.Join(" ", tIR.GetFields(BindingFlags.Static | BindingFlags.Public).Where(f => f.FieldType == typeof(float)).Select(f => f.Name + "=" + f.GetValue(null))) + "\n");
    cena = EditorSceneManager.NewPreviewScene(); fis = cena.GetPhysicsScene();
    var espelho = new GameObject("T06_chao_espelho_temporario");   // na cena principal só para os raios do jogo (apagado no fim)
    var pm = new PhysicsMaterial("asfalto_t06") { dynamicFriction = 0.7f, staticFriction = 0.8f };
    try {
      var chao = GameObject.CreatePrimitive(PrimitiveType.Cube); SceneManager.MoveGameObjectToScene(chao, cena); UnityEngine.Object.DestroyImmediate(chao.GetComponent<MeshRenderer>());
      chao.transform.localScale = new Vector3(400, 1, 400); chao.transform.position = BASE + new Vector3(0, -0.5f, 0); chao.GetComponent<Collider>().sharedMaterial = pm;
      var be = espelho.AddComponent<BoxCollider>(); espelho.transform.position = BASE + new Vector3(0, -0.5f, 0); be.size = new Vector3(400, 1, 400); be.sharedMaterial = pm;
      Physics.SyncTransforms();
      sb.Append($"lugar do teste {BASE}: colisores da cidade num raio de 300 m = {Physics.OverlapBox(BASE + Vector3.up * 50f, new Vector3(300f, 60f, 300f)).Count(x => x != be)}\n");

      var J = new Func<Corpo, Vector3>(cc => -cc.raiz.transform.forward);   // golpe de frente, empurra para trás
      object Var(string n) => Enum.Parse(tVar, n); object Tiro() => Enum.Parse(tTiro, "Tiro");
      Vector3 Cabeca(Corpo cc) => ((Transform)F(((Array)F(cc.ca, "partes")).GetValue(3), "osso")).position + cc.raiz.transform.forward * 0.1f;
      var linhas = new List<(string, Res)>();
      // cada caso roda com SEMENTES sementes do sorteio do jogo (UnityEngine.Random: tempos/impulsos sorteados) — mostra cada uma,
      // a média e o pior (maior deslocamento), para comparar ANTES × DEPOIS sem depender de um sorteio só
      void Caso(string titulo, string nome, Func<Corpo, Component, Vector3> ev, float vc = 0f, bool freia = true) {
        sb.Append(titulo == null ? "" : "\n" + titulo + "\n");
        var ds = new List<float>(); int quedas = 0; float vcmPior = 0f, partePior = 0f; var t0 = DateTime.Now;
        for (int sm = 1; sm <= SEMENTES; sm++) {
          UnityEngine.Random.InitState(1000 + sm);
          var r = Rodar(nome + " [semente " + sm + "]", ev, vc, freia, aEmerg, erros); linhas.Add((titulo, r)); sb.Append(r.linha);
          ds.Add(r.desl); if (r.caiu) quedas++; vcmPior = Mathf.Max(vcmPior, r.vcmMax); partePior = Mathf.Max(partePior, r.parteMax);
        }
        sb.Append($"  >> RESUMO {nome}: deslocamento médio {ds.Average():F2} m · pior {ds.Max():F2} m · menor {ds.Min():F2} m · caiu em {quedas}/{SEMENTES} · centro de massa pior {vcmPior:F2} m/s · parte pior {partePior:F2} m/s · {(DateTime.Now - t0).TotalSeconds:F0} s\n");
      }

      Caso("0) BASE: o corpo do jogo parado, sem nada (o equilíbrio do jogo segura em pé)", "base sem impulso", (cc, car) => Vector3.forward);
      Caso("1) EMPURRÃO DA LUTA (teep/circular/joelhada: GatilhosCorpo.Golpe → Empurrar MELEE) — impulsoEmpurrao.max", $"Empurrar({empMax} N·s, MELEE)", (cc, car) => { tCA.GetMethod("Empurrar").Invoke(cc.ca, new object[] { J(cc) * empMax, Var("MELEE") }); return J(cc); });
      Caso("2) EMPURRÃO SEM DANO (shove da IA de luta: PonteLuta.Empurrao → evento Empurrado → Empurrar DEFAULT)", $"Empurrar({empMax} N·s, DEFAULT)", (cc, car) => { tCA.GetMethod("Empurrar").Invoke(cc.ca, new object[] { J(cc) * empMax, Var("DEFAULT") }); return J(cc); });
      Caso("3) SOCO (jab/direto: ReceberImpacto MELEE no rosto) — impulsoGolpe.max", $"ReceberImpacto({golMax} N·s, cabeça, MELEE)", (cc, car) => { var m = tCA.GetMethods().First(x => x.Name == "ReceberImpacto" && x.GetParameters().Length == 5); m.Invoke(cc.ca, new object[] { Cabeca(cc), J(cc) * golMax, "cabeca", Tiro(), Var("MELEE") }); return J(cc); });
      float jKO = Mathf.Max(lDer, golMax * 2.5f);
      Caso("4) GANCHO/UPPERCUT (MELEE_KNOCK_DOWN no rosto) + nocaute (Derrubar)", $"ReceberImpacto({jKO} N·s, KNOCK_DOWN) + Derrubar()", (cc, car) => { var m = tCA.GetMethods().First(x => x.Name == "ReceberImpacto" && x.GetParameters().Length == 5); m.Invoke(cc.ca, new object[] { Cabeca(cc), J(cc) * jKO, "cabeca", Tiro(), Var("MELEE_KNOCK_DOWN") }); tCA.GetMethod("Derrubar").Invoke(cc.ca, null); return J(cc); });
      Func<Corpo, Component, Vector3> Atrop(float v) => (cc, car) => { var p = ((Transform)F(((Array)F(cc.ca, "partes")).GetValue(0), "osso")).position; tCA.GetMethod("Atropelar").Invoke(cc.ca, new object[] { Vector3.forward * v, p, car.gameObject }); return Vector3.forward; };
      Caso("5) ATROPELAMENTO LENTO (carro a 1,4 m/s encosta)", "Atropelar(1,4 m/s)", Atrop(1.4f), 1.4f);
      foreach (var kmh in new[] { 20f, 30f, 50f }) {
        float v = kmh / 3.6f, searle7 = v * v * 1.49f / (2 * 0.7f * 9.81f), decisao = 3.3f * (v / (20f / 3.6f)) * (v / (20f / 3.6f));
        Caso($"6) ATROPELAMENTO a {kmh} km/h ({v:F2} m/s), o carro freia como o trânsito (AEmerg) — Searle μ0,7: até {searle7:F1} m; teto da decisão (3,3 m a 20 km/h, ∝ v²): {decisao:F1} m", $"Atropelar({kmh} km/h)", Atrop(v), v, true);
      }
      Caso("7) ATROPELAMENTO a 20 km/h com o carro SEM frear (empurra o corpo)", "Atropelar(20 km/h), carro segue a 5,56 m/s", Atrop(20f / 3.6f), 20f / 3.6f, false);
    } finally {
      EditorSceneManager.ClosePreviewScene(cena); UnityEngine.Object.DestroyImmediate(espelho); UnityEngine.Object.DestroyImmediate(pm);
      SetF(des, "distanciaFisica", distAntes);
      foreach (var (fi, v) in guardados) fi.SetValue(null, v);
      for (int a = 0; a < 32; a++) for (int b = 0; b < 32; b++) if (Physics.GetIgnoreLayerCollision(a, b) != mat[a, b]) Physics.IgnoreLayerCollision(a, b, mat[a, b]);
    }
    sb.Append("\npose animada do corpo (o que o Animator tocaria): " + poseIdle + "\n");
    if (erros.Count > 0) sb.Append("\nERROS:\n  " + string.Join("\n  ", erros) + "\n");
    var txt = sb.ToString();
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T06_npcs_lancados/chicote_{ROTULO}.txt", txt);
    return txt;
  }
}
