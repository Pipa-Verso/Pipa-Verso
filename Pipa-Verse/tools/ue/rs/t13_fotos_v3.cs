// T13 v3 (21/10/2026) — fotos do Hall da Fama, 3ª tentativa: igual à v2 + nenhum objeto do fundo (luminária, poste, antena)
//  terminando logo acima/ao lado de uma cabeça (parecia coque solto): teste por RENDERER (não por colisor) em todas as cabeças;
//  + posição de cada cabeça na foto (cabecas_<i>.txt) para o zoom de conferência.
// (v2:)
//  • NPCs COMO NO JOGO: fichas Resources/GeniesNpcs + o visual do jogo (TingirRoupas: cores/tecido; AderecosNpc), feito aqui
//    em modo de edição chamando as MESMAS rotinas do TingirRoupas (Calcular/Criar/Foscar/MetrosPorPixel) por reflexão;
//  • pipa SEGURADA de verdade: a pipa do jogo (Pipa.ConstruirMalha, LOD0 forçado) é encaixada nas mãos da pose aprovada
//    pose_segurar_pipa medindo MALHA da mão × MALHA da pipa (vela+varetas+linha): contato ≤ 8 mm, 0 travessias;
//  • render direto na proporção da moldura (1,90 × 1,30 m → 2048 × 1400), sem esticar;
//  • conferência de peça solta (ilha de malha afastada) e do que aparece logo acima de cada cabeça (raios da câmera).
// Tudo temporário é HideAndDontSave e destruído no fim (não grava a cena). ARG = lista de equipes (ex.: 0,1,2)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection;
using PipaVerse; using PipaVerse.AvatarProprio; using PipaVerse.Avatares;

public static class Script {
  class Fonte : IFontePose { public string clipe; public float q; public Vector3 O; public Quaternion R = Quaternion.identity; public float esc = 1f;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => q; public Vector3 PoseOrigem => O; public Quaternion PoseRot => R;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false; public Quaternion PoseGiro => Quaternion.identity;
    public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero; public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => esc; }
  [System.Serializable] class DadosPipa { public int quadros = 0; public float escala = 0; public float[] q = null; }
  [System.Serializable] class Visual { public string[] tintas = null; public string[] aderecos = null; public float altura = 0; public float escala = 1; }   // = NpcsGenies.Visual
  class Equipe { public string nome; public int ano; public Color cor; public string[] membros; public int[] pipa; public Vector3 centro; public float yaw; public float q; }
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/v3/fotos/";
  const int W = 2048, H = 1400;   // 1,90 m × 1,30 m da moldura = 1,4615; 2048/1400 = 1,4629 (0,09 %)
  // 3ª tentativa: a Rabiola Brava troca moradora_alegre (tiara do AderecosNpc é um anel largo que fica solto em volta da cabeça) por morador_da_cidade_25
  // 2ª tentativa: a Linha de Frente não usa mais jovem_descolado/malandro_da_praca (os únicos NPCs com óculos neon + boné)
  static Equipe[] Equipes() => new[] {
    new Equipe{ nome="Os Ventania", ano=1998, cor=new Color(0.9f,0.2f,0.2f), membros=new[]{"morador_da_cidade_01","morador_da_cidade_02","morador_da_cidade_03","morador_da_cidade_04","morador_da_cidade_05"}, pipa=new[]{1,3}, centro=new Vector3(4.5f,13f,-82f), yaw=180f, q=0 },
    new Equipe{ nome="Linha Fina da Vila", ano=2003, cor=new Color(0.95f,0.8f,0.15f), membros=new[]{"morador_da_cidade_06","morador_da_cidade_07","morador_da_cidade_08","morador_da_cidade_09"}, pipa=new[]{0,2}, centro=new Vector3(3.5f,13f,-81.5f), yaw=165f, q=10 },
    new Equipe{ nome="Céu de Lata", ano=2007, cor=new Color(0.2f,0.5f,0.9f), membros=new[]{"morador_da_cidade_10","morador_da_cidade_11","morador_da_cidade_12","morador_da_cidade_13","morador_da_cidade_14","morador_da_cidade_15"}, pipa=new[]{1,4}, centro=new Vector3(771f,0.5f,52f), yaw=135f, q=20 },
    new Equipe{ nome="Rabiola Brava", ano=2011, cor=new Color(0.3f,0.75f,0.35f), membros=new[]{"morador_da_cidade_16","morador_da_cidade_17","morador_da_cidade_25","morador_da_cidade_18","morador_da_cidade_19"}, pipa=new[]{0,2,4}, centro=new Vector3(5.5f,13f,-82.5f), yaw=195f, q=30 },
    new Equipe{ nome="Linha de Frente", ano=2019, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"adolescente_do_campinho","morador_da_cidade_24","morador_da_cidade_31","adolescente_no_topo_da_escadaria"}, pipa=new[]{1,2}, centro=new Vector3(764f,0.5f,56f), yaw=120f, q=5 },
    new Equipe{ nome="Linha de Frente", ano=2021, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"adolescente_do_campinho","morador_da_cidade_24","morador_da_cidade_31","adolescente_no_topo_da_escadaria","morador_da_cidade_20"}, pipa=new[]{0,2,4}, centro=new Vector3(4f,13f,-81f), yaw=172f, q=15 },
    new Equipe{ nome="Linha de Frente", ano=2023, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"morador_da_cidade_21","adolescente_do_campinho","morador_da_cidade_24","morador_da_cidade_31","adolescente_no_topo_da_escadaria","morador_da_cidade_22"}, pipa=new[]{1,2,3,4}, centro=new Vector3(776f,0.5f,50f), yaw=150f, q=25 },
  };
  static readonly List<GameObject> temp = new List<GameObject>();
  static readonly List<Object> tempObj = new List<Object>();
  static void Temp(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; if (!temp.Contains(g)) temp.Add(g); }
  const BindingFlags PS = BindingFlags.NonPublic | BindingFlags.Static, PI = BindingFlags.NonPublic | BindingFlags.Instance;

  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var quais = "@ARG@".Split(',').Select(int.Parse).ToArray();
    var sb = new System.Text.StringBuilder();
    System.IO.Directory.CreateDirectory(SAI);
    var dp = JsonUtility.FromJson<DadosPipa>(Resources.Load<TextAsset>("pipa_na_mao").text);
    var idle = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").FirstOrDefault(c => c.name == "idle");
    var lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", PI);
    var camGo = new GameObject("t13_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.fieldOfView = 32f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
    try {
      var eqs = Equipes();
      foreach (var ei in quais) {
        var e = eqs[ei]; int n = e.membros.Length;
        var R = Quaternion.Euler(0f, e.yaw, 0f); var dir = R * Vector3.right;
        var corpos = new List<GameObject>(); var pipas = new Dictionary<int, GameObject>();
        sb.Append($"=== equipe {ei} {e.nome} {e.ano}\n");
        for (int i = 0; i < n; i++) {
          var ta = Resources.Load<TextAsset>("GeniesNpcs/" + e.membros[i]); if (ta == null) { sb.Append("sem ficha " + e.membros[i] + "\n"); continue; }
          var falt = new List<string>();
          var g = MontadorAvatar.Montar(ta.text, "t13_" + e.membros[i], falt, false); Temp(g); corpos.Add(g);
          var an = g.GetComponentInChildren<Animator>(true);
          var visTa = Resources.Load<TextAsset>("GeniesNpcs/" + e.membros[i] + "_visual");
          var vis = visTa ? JsonUtility.FromJson<Visual>(visTa.text) : null;
          float alt = vis != null ? vis.altura : 0f;
          float cadeia = Cadeia(an); if (alt > 0.5f && cadeia > 0.3f) g.transform.localScale = Vector3.one * Mathf.Clamp(alt / (cadeia * 1.35f), 0.5f, 1.4f);
          float off = (i - (n - 1) * 0.5f) * 0.78f;
          var p = e.centro + dir * off + R * Vector3.forward * (-Mathf.Abs(off) * 0.12f);
          float chao = Physics.Raycast(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, out var hh, 8f) ? hh.point.y : p.y; p.y = chao;
          var rotI = R * Quaternion.Euler(0f, -off * 6f, 0f);
          g.transform.SetPositionAndRotation(p, rotI);
          float hTornozelo = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - p.y;
          var pA = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var pB = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; var pC = an.GetBoneTransform(HumanBodyBones.LeftFoot).position;
          float esc = Mathf.Clamp((Vector3.Distance(pA, pB) + Vector3.Distance(pB, pC)) / 0.66783f, 0.5f, 1.8f);
          bool comPipa = e.pipa.Contains(i);
          if (idle) { idle.SampleAnimation(an.gameObject, idle.length * ((i * 0.37f) % 1f)); g.transform.SetPositionAndRotation(p, rotI); }
          float qq = (e.q + i * 7) % 60;
          if (comPipa) {
            var pose = g.AddComponent<PoseCalculadaGenies>(); pose.Configurar(new Fonte { clipe = "pose_segurar_pipa", q = qq, O = p, R = rotI, esc = esc }, g.transform);
            lateUpd.Invoke(pose, null); Object.DestroyImmediate(pose);
          }
          float hT = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - p.y;
          var desl = Vector3.up * (hTornozelo - hT); g.transform.position += desl;
          // visual do jogo: cores/tecido e adereços
          string vRel = vis != null ? VisualDoJogo(g, an, vis) : "sem _visual";
          Temp(g);
          sb.Append($"  {e.membros[i]} esc={g.transform.localScale.x:F2} desl={desl.y:F3} faltando={falt.Count} visual: {vRel}\n");
          if (comPipa) {
            int fq = Mathf.FloorToInt(qq) % dp.quadros; var qs = dp.q;
            System.Func<int, Vector3> V = k => new Vector3(qs[9 * fq + k], qs[9 * fq + k + 1], qs[9 * fq + k + 2]);
            var pipa = Pipa.ConstruirMalha(i % 2 == 0 ? e.cor : Color.Lerp(e.cor, Color.white, 0.75f), baixo: e.cor, vitrine: true); Temp(pipa);
            pipa.transform.SetPositionAndRotation(p + desl + rotI * (V(0) * esc), Quaternion.LookRotation(rotI * V(6), rotI * V(3)));
            pipa.transform.localScale = Vector3.one * dp.escala * esc;
            var lg = pipa.GetComponentInChildren<LODGroup>(); if (lg) lg.ForceLOD(0);
            foreach (var ch in pipa.GetComponentsInChildren<Transform>(true)) if (ch.name == "LOD1" || ch.name == "LOD2") ch.gameObject.SetActive(false);
            sb.Append(Encaixar(g, an, pipa, e.membros[i]));
            pipas[i] = pipa;
          }
        }
        // peças soltas (ilhas de malha afastadas) em roupas, cabelo e adereços
        foreach (var g in corpos) sb.Append(Soltas(g));
        // enquadramento
        var b0 = new Bounds(); bool tem = false;
        foreach (var g in temp) foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; if (!tem) { b0 = r.bounds; tem = true; } else b0.Encapsulate(r.bounds); }
        float aspect = (float)W / H; float meiaL = Mathf.Max(b0.extents.x, b0.extents.z) * 1.15f;
        float tg = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float dist = Mathf.Max(meiaL / (tg * aspect), b0.extents.y * 1.30f / tg);
        var alvo = new Vector3(e.centro.x, b0.center.y + b0.extents.y * 0.10f, e.centro.z);
        // câmera: gira em volta da equipe (passos de 4°, até ±40°) e varia a altura até NENHUM objeto fino do fundo terminar no halo das cabeças
        cam.aspect = aspect;
        var cena = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer) && (r.gameObject.hideFlags & HideFlags.DontSave) == 0 && (r is SkinnedMeshRenderer || Palmeira(r) || Tronco(r) >= 0 || Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 2.5f || FinoR(r)) && (r.bounds.center - alvo).magnitude < ((Palmeira(r) || Tronco(r) >= 0) ? 300f : 90f)).ToArray();   // objetos FINOS soltos até 90 m (poste, luminária, antena, placa); peças de prédio lá longe fazem parte da silhueta do prédio
        altos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && (r.gameObject.hideFlags & HideFlags.DontSave) == 0 && ((r is LineRenderer || r is TrailRenderer) || r.name.ToLowerInvariant().Contains("estatua") || (r.bounds.size.y > 8f && Mathf.Min(r.bounds.size.x, r.bounds.size.z) < 1.0f)) && (r.bounds.center - alvo).magnitude < 1500f).ToArray();
        sb.Append($"  objetos finos perto: {cena.Length}" + System.Environment.NewLine);
        sb.Append($"  linhas/mastros altos: {altos.Length}" + System.Environment.NewLine);
        todosPerto = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && (r.gameObject.hideFlags & HideFlags.DontSave) == 0 && (r.bounds.center - alvo).magnitude < 450f && r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh).ToArray();
        sb.Append($"  renderers do cenário até 450 m (conferência por ID): {todosPerto.Length}" + System.Environment.NewLine);
        { var meusE = new HashSet<Transform>(temp.SelectMany(g => g.GetComponentsInChildren<Transform>(true)));
          estranhos = Resources.FindObjectsOfTypeAll<Renderer>().Where(r => r && !EditorUtility.IsPersistent(r) && r.gameObject.scene.IsValid() && r.enabled && r.gameObject.activeInHierarchy && !meusE.Contains(r.transform) && !(r is ParticleSystemRenderer)
            && (r is SkinnedMeshRenderer || Pessoa(r) || (r.gameObject.hideFlags & HideFlags.DontSave) != 0) && ((r.bounds.center - alvo).magnitude < 150f || r.name.ToLowerInvariant().Contains("estatua_digo"))).Concat(altos.Where(r => r.bounds.size.y > 20f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 0.3f)).Distinct().ToArray();   // + hastes de 20–48 m e < 30 cm (para-raios de prédio): no render viram um risco tracejado solto no céu
          // não fazem parte da foto de época (avatar do Digo em pose T no ponto de partida, bicicletas, pré-visualizações de outros agentes):
          // ficam SÓ sem desenhar durante o render (Renderer.forceRenderingOff não é gravado na cena) e voltam no fim
          foreach (var r in estranhos) if (!r.forceRenderingOff) { r.forceRenderingOff = true; escondidos.Add(r); }
          sb.Append($"  pessoas/bicicletas/objetos temporários de outros por perto: {estranhos.Length} ({string.Join(", ", estranhos.Take(8).Select(r => r.name))})" + System.Environment.NewLine); }
        float giroCam = 0f, altCam = 0.25f; string melhorSusp = null; int melhorN = int.MaxValue; float melhorG = 0f, melhorA = 0.25f;
        var giros = new List<float> { 0f }; for (int k = 4; k <= 40; k += 4) { giros.Add(k); giros.Add(-k); }
        // posiciona a câmera e afasta (5 % por passo) até TODOS (corpos e pipas) caberem inteiros na foto, com margem
        float distUsada = dist;
        Quaternion Rg = R; var grade = new System.Text.StringBuilder(); float latCam = 0f; System.Action<float, float, float> Posicionar = (gc, ac, lat) => {
          float d = dist;
          for (int it = 0; it < 25; it++) {
            var lado = Quaternion.Euler(0f, gc, 0f) * (Rg * Vector3.right) * lat; camGo.transform.position = alvo + lado + Quaternion.Euler(0f, gc, 0f) * (Rg * Vector3.forward) * d + Vector3.up * ac; camGo.transform.LookAt(alvo + lado);
            bool cabe = true;
            foreach (var g in temp) foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds;
              for (int k = 0; k < 8 && cabe; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var v = cam.WorldToViewportPoint(c); if (v.z <= 0 || v.x < 0.04f || v.x > 0.96f || v.y < 0.03f || v.y > 0.97f) cabe = false; } }
            if (cabe) break; d *= 1.05f; }
          distUsada = d; };
        // se nenhuma posição de câmera deixa TODAS as cabeças livres de poste/luminária, o GRUPO inteiro gira em volta do centro
        // (mesmo chão: cada pé confere o piso ±3 cm em 5 pontos e nada sólido no espaço do corpo) e a busca recomeça
        var pai = new GameObject("t13_grupo_tmp"); pai.hideFlags = HideFlags.HideAndDontSave; tempObj.Add(pai); pai.transform.position = new Vector3(e.centro.x, 0f, e.centro.z);
        var raizes = temp.ToList(); foreach (var g in raizes) g.transform.SetParent(pai.transform, true);
        var chao0 = corpos.Select(g => g.transform.position.y).ToList();
        var chaoNome = corpos.Select(g => { var q = g.transform.position; var h0 = Physics.RaycastAll(q + Vector3.up * 2.5f, Vector3.down, 5f).Where(x => !raizes.Any(rz => x.transform.IsChildOf(rz.transform))).OrderBy(x => x.distance).FirstOrDefault(); return h0.collider ? h0.collider.name : ""; }).ToList();
        var meus = new HashSet<Transform>(raizes.SelectMany(g => g.GetComponentsInChildren<Transform>(true)));
        bool PisoOk() {
          for (int i = 0; i < corpos.Count; i++) { var q = corpos[i].transform.position;
            foreach (var o in new[] { Vector3.zero, new Vector3(0.25f, 0, 0), new Vector3(-0.25f, 0, 0), new Vector3(0, 0, 0.25f), new Vector3(0, 0, -0.25f) }) {
              var hs = Physics.RaycastAll(new Vector3(q.x + o.x, q.y + 2.5f, q.z + o.z), Vector3.down, 5f).Where(x => !meus.Contains(x.transform)).OrderBy(x => x.distance).ToList();
              if (hs.Count == 0 || Mathf.Abs(hs[0].point.y - chao0[i]) > 0.03f || hs[0].collider.name != chaoNome[i]) return false; }
            if (Physics.OverlapCapsule(q + Vector3.up * 0.4f, q + Vector3.up * 1.7f, 0.22f).Any(c => !meus.Contains(c.transform))) return false; }
          return true; }
        float giroGrupo = 0f;
        var relogio = System.Diagnostics.Stopwatch.StartNew(); bool estourou = false;
        foreach (var gg in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f }) {
          pai.transform.rotation = Quaternion.Euler(0f, gg, 0f);
          if (gg != 0f && !PisoOk()) { grade.Append($"[grupo {gg:F0}: piso/obstáculo] "); continue; }
          assados.Clear(); Rg = Quaternion.Euler(0f, gg, 0f) * R;
          foreach (var gc in new[] { 0f, 8f, -8f, 16f, -16f, 24f, -24f }) { foreach (var lat in new[] { 0f, 0.4f, -0.4f }) { foreach (var ac in new[] { 0.25f, 0.05f, -0.45f }) {
            if (relogio.Elapsed.TotalSeconds > 290) { estourou = true; break; }
            Posicionar(gc, ac, lat);
            var sus = Colados(cam, corpos, cena, out int ns);
            if (ns == 0) { var det = VerificaID(cam, corpos, out int nb); if (nb > 0) { ns = nb; sus = "ID: " + det; } else sus = "ID ok: " + det; }
            if (ns < melhorN) { melhorN = ns; melhorSusp = sus; melhorG = gc; melhorA = ac; latCam = lat; giroGrupo = gg; }
            if (ns == 0) break; }
            if (melhorN == 0 || estourou) break; }
            if (melhorN == 0 || estourou) break; }
          grade.Append($"[grupo {gg:F0}: melhor até aqui {melhorN}] ");
          if (melhorN == 0 || estourou) break; }
        if (estourou) grade.Append("[busca parada em 290 s: fica a melhor] ");
        pai.transform.rotation = Quaternion.Euler(0f, giroGrupo, 0f); assados.Clear(); Rg = Quaternion.Euler(0f, giroGrupo, 0f) * R;
        sb.Append("  busca: " + grade + System.Environment.NewLine);
        sb.Append($"  grupo girado {giroGrupo:F0} graus em volta do centro (mesmo piso)" + System.Environment.NewLine);
        giroCam = melhorG; altCam = melhorA;
        Posicionar(giroCam, altCam, latCam); dist = distUsada;
        { Colados(cam, corpos, cena, out int _n, SAI + $"../zoom/mascara_{ei}.png"); }
        { var detF = VerificaID(cam, corpos, out int nbF); sb.Append($"  CONFERÊNCIA FINAL por ID (objeto pequeno a ≤ 8 cm da cabeça): {nbF} -> {detF}" + System.Environment.NewLine); }
        sb.Append($"  camera girada {giroCam:F0} graus, altura +{altCam:F2} m, lado {latCam:F2} m; objetos finos do fundo no halo das cabecas: {melhorN}" + (melhorN > 0 ? " -> " + melhorSusp : "") + System.Environment.NewLine);
        // posição das cabeças na foto (pixel, origem em cima à esquerda) e tamanho de 1 m na profundidade da cabeça
        { var cab = new System.Text.StringBuilder();
          foreach (var g in corpos) { var an2 = g.GetComponentInChildren<Animator>(true); var hb = an2.GetBoneTransform(HumanBodyBones.Head);
            float topo2 = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Max(r => r.bounds.max.y);
            var sp = Vector3.Scale(cam.WorldToViewportPoint(new Vector3(hb.position.x, topo2, hb.position.z)), new Vector3(W, H, 1f)); float pm = H / (2f * sp.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            cab.Append($"{g.name};{sp.x:F0};{H - sp.y:F0};{pm:F1}" + System.Environment.NewLine); }
          System.IO.File.WriteAllText(SAI + $"cabecas_{ei}.txt", cab.ToString()); }
        var flGo = new GameObject("t13_flash_tmp"); flGo.hideFlags = HideFlags.HideAndDontSave; var fl = flGo.AddComponent<Light>();
        fl.type = LightType.Spot; fl.spotAngle = 75f; fl.range = dist + 3f; fl.intensity = 1.0f * dist * dist; fl.color = new Color(1f, 0.96f, 0.9f); fl.shadows = LightShadows.None;
        flGo.transform.position = camGo.transform.position + Vector3.up * 0.4f; flGo.transform.LookAt(alvo);
        // o que aparece logo acima de cada cabeça (até 30 cm acima, ±12 cm para os lados), por raios da câmera
        sb.Append(AcimaDasCabecas(cam, corpos));
        // riscos soltos no céu: objeto que na foto vira linha (≤ 8 px de largura e ≥ 80 px de altura, ex.: para-raios de 47 m a 300 m) fica sem desenhar só neste render
        { int riscos = 0; var frR = GeometryUtility.CalculateFrustumPlanes(cam);
          var nomesR = new List<string>(); var meusR = new HashSet<Transform>(temp.SelectMany(g => g.GetComponentsInChildren<Transform>(true)));
          foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (meusR.Contains(r.transform) || !r.enabled) continue; if (!r || r.forceRenderingOff || !GeometryUtility.TestPlanesAABB(frR, r.bounds)) continue; var b = r.bounds;
            float x0 = 9e9f, x1 = -9e9f, y0 = 9e9f, y1 = -9e9f; bool ok = true;
            for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var v = cam.WorldToViewportPoint(c); if (v.z <= 0) { ok = false; break; } x0 = Mathf.Min(x0, v.x * W); x1 = Mathf.Max(x1, v.x * W); y0 = Mathf.Min(y0, v.y * H); y1 = Mathf.Max(y1, v.y * H); }
            if (ok && x1 - x0 <= 8f && y1 - y0 >= 40f) { r.forceRenderingOff = true; escondidos.Add(r); riscos++; if (nomesR.Count < 12) nomesR.Add(r.name); } }
          sb.Append($"  riscos finos escondidos só no render: {riscos} ({string.Join(", ", nomesR)})" + System.Environment.NewLine); }
        // sonda (depuração): v3/sonda.txt = "equipe;x;y" (pixel da foto, origem em cima) -> o que está naquele pixel
        try { var fs = SAI + "../sonda.txt"; if (System.IO.File.Exists(fs)) { var pz = System.IO.File.ReadAllText(fs).Trim().Split(';'); if (int.Parse(pz[0]) == ei) {
          float px0 = float.Parse(pz[1]), py0 = float.Parse(pz[2]); var achs = new List<string>(); var cand = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !r.forceRenderingOff).ToList();
          cand.AddRange(Resources.FindObjectsOfTypeAll<Renderer>().Where(r => !EditorUtility.IsPersistent(r) && r.enabled && !r.forceRenderingOff && !cand.Contains(r)));
          foreach (var r in cand) { var b = r.bounds; float x0 = 9e9f, x1 = -9e9f, y0 = 9e9f, y1 = -9e9f; bool ok = true;
            for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var v = cam.WorldToViewportPoint(c); if (v.z <= 0) { ok = false; break; } x0 = Mathf.Min(x0, v.x * W); x1 = Mathf.Max(x1, v.x * W); y0 = Mathf.Min(y0, H - v.y * H); y1 = Mathf.Max(y1, H - v.y * H); }
            if (ok && px0 >= x0 - 2 && px0 <= x1 + 2 && py0 >= y0 && py0 <= y1 ) { var t = r.transform; string cm = t.name; for (int i = 0; i < 3 && t.parent; i++) { t = t.parent; cm = t.name + "/" + cm; } achs.Add($"{cm} [{r.GetType().Name} flags={r.gameObject.hideFlags} larg={x1 - x0:F0}px alt={y1 - y0:F0}px]"); } }
          sb.Append("  SONDA: " + string.Join(" | ", achs.Take(15)) + System.Environment.NewLine); } } } catch (System.Exception ex) { sb.Append("  SONDA erro " + ex.Message + System.Environment.NewLine); }
        var tx = Render(cam, W, H);
        Object.DestroyImmediate(flGo);
        float idade = Mathf.Clamp01((2026 - e.ano) / 28f) * 0.22f; var px = tx.GetPixels(); var sep = new Color(0.93f, 0.82f, 0.64f);
        for (int k = 0; k < px.Length; k++) { var cc = px[k]; float l = cc.r * 0.3f + cc.g * 0.59f + cc.b * 0.11f; px[k] = Color.Lerp(cc, new Color(l * sep.r + 0.06f, l * sep.g + 0.05f, l * sep.b + 0.03f), idade); }
        tx.SetPixels(px); tx.Apply();
        System.IO.File.WriteAllBytes(SAI + $"foto_equipe_{ei}.png", tx.EncodeToPNG()); Object.DestroyImmediate(tx);
        sb.Append($"  foto {W}x{H} cam dist {dist:F1} m\n");
        // zoom nas mãos de TODOS que seguram pipa: frente (como a foto), 3/4 (40°) e lado (80°)
        foreach (var kv in pipas) {
          var anZ = corpos[kv.Key].GetComponentInChildren<Animator>(true);
          var mz = (anZ.GetBoneTransform(HumanBodyBones.LeftHand).position + anZ.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
          var frente = (camGo.transform.position - mz); frente.y = 0; frente.Normalize();
          var tiras = new List<Texture2D>();
          foreach (var ang in new[] { 0f, 40f, -80f }) {
            var dz = Quaternion.Euler(0f, ang, 0f) * frente;
            var cz = new GameObject("t13_camz_tmp"); cz.hideFlags = HideFlags.HideAndDontSave; var c2 = cz.AddComponent<Camera>(); c2.fieldOfView = 40f; c2.nearClipPlane = 0.05f; c2.farClipPlane = 300f; c2.aspect = 1f;
            cz.transform.position = mz + dz * (ang < -10f ? 0.42f : 0.85f) + Vector3.up * 0.08f; if (ang < -10f) c2.fieldOfView = 70f; cz.transform.LookAt(mz);
            var flz = new GameObject("t13_flash_tmp"); flz.hideFlags = HideFlags.HideAndDontSave; var lz = flz.AddComponent<Light>(); lz.type = LightType.Spot; lz.spotAngle = 60f; lz.range = 3f; lz.intensity = 1.5f; lz.shadows = LightShadows.None; flz.transform.position = cz.transform.position; flz.transform.LookAt(mz);
            tiras.Add(Render(c2, 700, 700)); Object.DestroyImmediate(flz); Object.DestroyImmediate(cz);
          }
          var folha = new Texture2D(2100, 700, TextureFormat.RGB24, false);
          for (int t = 0; t < 3; t++) folha.SetPixels(t * 700, 0, 700, 700, tiras[t].GetPixels());
          folha.Apply(); System.IO.File.WriteAllBytes(SAI + $"maos_{ei}_{e.membros[kv.Key]}.png", folha.EncodeToPNG());
          Object.DestroyImmediate(folha); foreach (var t in tiras) Object.DestroyImmediate(t);
        }
        foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear(); assados.Clear(); Object.DestroyImmediate(pai); foreach (var r in escondidos) if (r) r.forceRenderingOff = false; escondidos.Clear();
      }
    } catch (System.Exception ex) { sb.Append("ERRO " + ex); }
    finally {
      foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear();
      foreach (var o in tempObj) if (o) Object.DestroyImmediate(o); tempObj.Clear();
      foreach (var r in escondidos) if (r) r.forceRenderingOff = false; escondidos.Clear();
      Object.DestroyImmediate(camGo);
    }
    try { System.IO.File.WriteAllText(SAI + "../medicoes_unity_" + "@ARG@".Replace(",", "_") + ".txt", sb.ToString()); } catch { }
    return sb.ToString();
  }

  static Texture2D Render(Camera c, int w, int h) {
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
    c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
    return t;
  }

  // ------------------------------------------------------------------ visual do jogo (NpcsGenies.AplicarVisual em modo de edição)
  static string VisualDoJogo(GameObject g, Animator an, Visual vis) {
    var tipo = typeof(TingirRoupas);
    var tr = g.AddComponent<TingirRoupas>(); tr.enabled = false;   // só para usar Configurar/Achar; LateUpdate não roda
    tr.Configurar(vis.tintas ?? new string[0]);
    var achar = tipo.GetMethod("Achar", PI); var tecPad = tipo.GetMethod("TecidoPadrao", PS); var mpp = tipo.GetMethod("MetrosPorPixel", PS);
    var calc = tipo.GetMethod("Calcular", PS); var criar = tipo.GetMethod("Criar", PS); var foscar = tipo.GetMethod("Foscar", PS);
    var lisura = (Dictionary<string, float>)tipo.GetField("Lisura", PS).GetValue(null);
    int pintadas = 0, foscas = 0;
    foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      var ms = r.sharedMaterials;
      for (int i = 0; i < ms.Length; i++) {
        var m = ms[i]; if (m == null || m.shader == null) continue; var sh = m.shader.name;
        if (sh.Contains("MegaSkin") || sh.Contains("MegaHair") || sh.Contains("MegaFlair")) {
          var nova = new Material(m) { name = m.name + "_fosco" }; tempObj.Add(nova);
          foscar.Invoke(null, new object[] { nova, sh.Contains("MegaSkin") ? 0.45f : 0.55f }); ms[i] = nova; foscas++; continue;
        }
        if (!m.HasProperty("_BaseMap")) continue; var a0 = m.GetTexture("_BaseMap"); if (a0 == null) continue;
        var cat = TingirRoupas.Categoria(a0.name);
        var tinta = achar.Invoke(tr, new object[] { cat });
        System.Func<string, object> F = k => tinta?.GetType().GetField(k).GetValue(tinta);
        bool temCor = tinta != null && (bool)F("temCor");
        var tecido = tinta != null && !string.IsNullOrEmpty((string)F("tecido")) ? (string)F("tecido") : (string)tecPad.Invoke(null, new object[] { cat, a0.name });
        if (tecido == null && !temCor) continue;
        if (tecido != null && !lisura.ContainsKey(tecido)) tecido = "malha";
        var n0 = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
        var alb = Ler(a0, false); Color32[] nrm = n0 != null && tecido != null ? Ler(n0, true) : null;
        Color cor = temCor ? (Color)F("cor") : Color.white; bool brancos = tinta != null && (bool)F("manterBrancos");
        Color? corB = tinta != null && (bool)F("temCorBranco") ? (Color)F("corBranco") : (Color?)null;
        var args = new object[] { alb, nrm, temCor, cor, brancos, corB, tecido, (float)mpp.Invoke(null, new object[] { r.sharedMesh, i }), null, null };
        calc.Invoke(null, args);
        var saiA = (Color32[])args[8]; var saiN = (Color32[])args[9]; if (saiA == null) continue;
        var nm = new Material(m) { name = m.name + "_tecido" }; tempObj.Add(nm);
        var ta = (Texture2D)criar.Invoke(null, new object[] { saiA, false, "tecido_" + a0.name }); tempObj.Add(ta);
        nm.SetTexture("_BaseMap", ta); if (nm.HasProperty("_MainTex")) nm.SetTexture("_MainTex", ta); nm.SetColor("_BaseColor", Color.white);
        if (saiN != null && nm.HasProperty("_BumpMap")) { var tn = (Texture2D)criar.Invoke(null, new object[] { saiN, true, "tecido_n_" + a0.name }); tempObj.Add(tn); nm.SetTexture("_BumpMap", tn); nm.SetFloat("_BumpScale", 1f); }
        if (tecido != null) {
          if (nm.HasProperty("_MetallicGlossMap")) nm.SetTexture("_MetallicGlossMap", Texture2D.blackTexture);
          nm.SetFloat("_Metallic", 0f); float s = lisura[tecido]; nm.SetFloat("_Smoothness", s);
          if (nm.HasProperty("_GlossMapScale")) nm.SetFloat("_GlossMapScale", s); if (nm.HasProperty("_OcclusionStrength")) nm.SetFloat("_OcclusionStrength", 1f);
        }
        ms[i] = nm; pintadas++;
      }
      r.sharedMaterials = ms;
    }
    Object.DestroyImmediate(tr);
    string ad = "";
    // 3ª tentativa: os adereços gerados (pulseira/tiara do AderecosNpc) são anéis largos que ficam soltos em volta do pulso/cabeça -> NÃO entram na foto
    if (vis.aderecos != null && vis.aderecos.Length > 0) { ad = $" adereços[{string.Join(",", vis.aderecos)}]=fora da foto (ficam soltos)"; }
    if (false) {
      var a = g.AddComponent<AderecosNpc>(); a.Configurar(an, vis.aderecos);
      bool ok = (bool)typeof(AderecosNpc).GetMethod("Montar", PI).Invoke(a, null); a.enabled = false;
      ad = $" adereços[{string.Join(",", vis.aderecos)}]={(ok ? "ok" : "FALHOU")}";
    }
    return $"peças tingidas={pintadas} pele/cabelo foscos={foscas}{ad}";
  }
  static Color32[] Ler(Texture src, bool dados) {   // = TingirRoupas.Ler, com DestroyImmediate (modo de edição)
    bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB); const int L = 1024;
    var rt = RenderTexture.GetTemporary(L, L, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    var antes = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = rt;
    var tmp = new Texture2D(L, L, TextureFormat.RGBA32, false, !srgb); tmp.ReadPixels(new Rect(0, 0, L, L), 0, 0, false);
    RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt); var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
  }

  // ------------------------------------------------------------------ malha da mão × malha da pipa
  class Malha { public Vector3[] v; public int[] t; }
  static Malha Assar(SkinnedMeshRenderer r) { var m = new Mesh(); r.BakeMesh(m, true); var M = r.transform.localToWorldMatrix; var res = new Malha { v = m.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(), t = m.triangles }; Object.DestroyImmediate(m); return res; }
  static List<Malha> MalhasPipa(GameObject pipa) {
    var l = new List<Malha>();
    foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(false)) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var M = mf.transform.localToWorldMatrix; l.Add(new Malha { v = mf.sharedMesh.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(), t = mf.sharedMesh.triangles }); }
    return l;
  }
  // pontos e arestas do corpo, separados em mão esquerda, mão direita e resto
  class Corpo { public List<Vector3>[] pts = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() }; public List<(Vector3, Vector3)>[] ars = { new List<(Vector3, Vector3)>(), new List<(Vector3, Vector3)>(), new List<(Vector3, Vector3)>() }; }
  static Corpo LerCorpo(GameObject g, Animator an, Bounds perto) {
    var c = new Corpo();
    var mE = new HashSet<Transform>(an.GetBoneTransform(HumanBodyBones.LeftHand).GetComponentsInChildren<Transform>(true));
    var mD = new HashSet<Transform>(an.GetBoneTransform(HumanBodyBones.RightHand).GetComponentsInChildren<Transform>(true));
    foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      if (!r.enabled || !r.sharedMesh) continue; var bw = r.sharedMesh.boneWeights; var bs = r.bones; var mm = Assar(r);
      var grupo = new int[mm.v.Length];
      for (int i = 0; i < mm.v.Length; i++) {
        float sE = 0, sD = 0;
        if (bw.Length == mm.v.Length) { var w = bw[i];
          void S(int bi, float wt) { if (bi < 0 || bi >= bs.Length || !bs[bi]) return; if (mE.Contains(bs[bi])) sE += wt; else if (mD.Contains(bs[bi])) sD += wt; }
          S(w.boneIndex0, w.weight0); S(w.boneIndex1, w.weight1); S(w.boneIndex2, w.weight2); S(w.boneIndex3, w.weight3); }
        grupo[i] = sE >= 0.5f ? 0 : sD >= 0.5f ? 1 : 2;
        if (grupo[i] < 2 || perto.Contains(mm.v[i])) c.pts[grupo[i]].Add(mm.v[i]);
      }
      for (int k = 0; k < mm.t.Length; k += 3) for (int a = 0; a < 3; a++) {
        int i0 = mm.t[k + a], i1 = mm.t[k + (a + 1) % 3]; if (i0 > i1) continue;   // cada aresta uma vez (aprox.)
        int gr = grupo[i0] == grupo[i1] ? grupo[i0] : 2;
        if (gr < 2 || perto.Contains(mm.v[i0]) || perto.Contains(mm.v[i1])) c.ars[gr].Add((mm.v[i0], mm.v[i1]));
      }
    }
    return c;
  }
  // grade de triângulos (2 cm) para busca rápida
  class Grade { public float C = 0.02f; public Dictionary<Vector3Int, List<(Vector3, Vector3, Vector3)>> d = new Dictionary<Vector3Int, List<(Vector3, Vector3, Vector3)>>();
    public void Por(Vector3 a, Vector3 b, Vector3 c) { var mn = Vector3Int.FloorToInt(Vector3.Min(a, Vector3.Min(b, c)) / C); var mx = Vector3Int.FloorToInt(Vector3.Max(a, Vector3.Max(b, c)) / C);
      for (int x = mn.x; x <= mx.x; x++) for (int y = mn.y; y <= mx.y; y++) for (int z = mn.z; z <= mx.z; z++) { var k = new Vector3Int(x, y, z); if (!d.TryGetValue(k, out var l)) d[k] = l = new List<(Vector3, Vector3, Vector3)>(); l.Add((a, b, c)); } }
    public IEnumerable<(Vector3, Vector3, Vector3)> Perto(Vector3 mn, Vector3 mx) { var a = Vector3Int.FloorToInt(mn / C); var b = Vector3Int.FloorToInt(mx / C); 
      for (int x = a.x; x <= b.x; x++) for (int y = a.y; y <= b.y; y++) for (int z = a.z; z <= b.z; z++) if (d.TryGetValue(new Vector3Int(x, y, z), out var l)) foreach (var t in l) yield return t; } }
  static Grade GradeDe(List<Malha> ms, Matrix4x4 T) { var g = new Grade(); foreach (var m in ms) { var v = m.v.Select(x => T.MultiplyPoint3x4(x)).ToArray(); for (int k = 0; k < m.t.Length; k += 3) g.Por(v[m.t[k]], v[m.t[k + 1]], v[m.t[k + 2]]); } return g; }
  static Vector3 PontoMaisPerto(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    var ab = b - a; var ac = c - a; var ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
    var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
    var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  static bool Cruza(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c) {   // segmento × triângulo (Möller–Trumbore)
    var d = q - p; var e1 = b - a; var e2 = c - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-12f) return false;
    float f = 1f / det; var s = p - a; float u = f * Vector3.Dot(s, h); if (u < 0 || u > 1) return false; var qq = Vector3.Cross(s, e1); float v = f * Vector3.Dot(d, qq); if (v < 0 || u + v > 1) return false;
    float t = f * Vector3.Dot(e2, qq); return t > 0 && t < 1;
  }
  // medida EXATA na malha (pontos/arestas do corpo já no referencial T da pipa)
  static (float dist, int cruz) Medir(Grade gr, List<Vector3> pts, List<(Vector3, Vector3)> ars, Matrix4x4 T, float raio) {
    float dmin = 9f; int cz = 0; var rr = Vector3.one * raio;
    foreach (var p0 in pts) { var p = T.MultiplyPoint3x4(p0); foreach (var (a, b, c) in gr.Perto(p - rr, p + rr)) { float d = (PontoMaisPerto(p, a, b, c) - p).magnitude; if (d < dmin) dmin = d; } }
    foreach (var (p0, q0) in ars) { var p = T.MultiplyPoint3x4(p0); var q = T.MultiplyPoint3x4(q0); foreach (var (a, b, c) in gr.Perto(Vector3.Min(p, q), Vector3.Max(p, q))) if (Cruza(p, q, a, b, c)) { cz++; break; } }
    return (dmin, cz);
  }
  // fração dos vértices da mão fora do contorno da vela (dedos à vista ao lado da borda), no plano da pipa
  static float ForaDoContorno(List<Vector3> pts, Matrix4x4 T, bool[,] ocup, float x0, float y0, float cel) {
    int fora = 0; foreach (var p0 in pts) { var p = T.MultiplyPoint3x4(p0); int ix = Mathf.FloorToInt((p.x - x0) / cel), iy = Mathf.FloorToInt((p.y - y0) / cel);
      bool dentro = ix >= 0 && iy >= 0 && ix < ocup.GetLength(0) && iy < ocup.GetLength(1) && ocup[ix, iy]; if (!dentro) fora++; }
    return pts.Count > 0 ? (float)fora / pts.Count : 0f;
  }

  // campo de alturas da pipa (4 mm) no referencial dela: busca rápida (a medida final é EXATA, triângulo a triângulo)
  class Campo { public float x0, y0, cel = 0.004f; public int nx, ny; public bool[,] occ; public float[,] zmin, zmax; public int[,] px, py;
    public Campo(List<Malha> ms, Matrix4x4 T) {
      var vs = ms.Select(m => m.v.Select(x => T.MultiplyPoint3x4(x)).ToArray()).ToList(); var todos = vs.SelectMany(v => v);
      x0 = todos.Min(p => p.x) - 0.08f; y0 = todos.Min(p => p.y) - 0.08f; nx = Mathf.CeilToInt((todos.Max(p => p.x) + 0.08f - x0) / cel); ny = Mathf.CeilToInt((todos.Max(p => p.y) + 0.08f - y0) / cel);
      occ = new bool[nx, ny]; zmin = new float[nx, ny]; zmax = new float[nx, ny]; px = new int[nx, ny]; py = new int[nx, ny];
      for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { zmin[i, j] = 9; zmax[i, j] = -9; }
      for (int mi = 0; mi < ms.Count; mi++) { var v = vs[mi]; var t = ms[mi].t;
        for (int k = 0; k < t.Length; k += 3) { var a = v[t[k]]; var b = v[t[k + 1]]; var c = v[t[k + 2]]; float lado = Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude); int n = Mathf.Clamp(Mathf.CeilToInt(lado / (cel * 0.5f)), 1, 40);
          for (int si = 0; si <= n; si++) for (int ti = 0; ti <= n - si; ti++) { var p = a + (b - a) * (si / (float)n) + (c - a) * (ti / (float)n); int ix = Mathf.FloorToInt((p.x - x0) / cel), iy = Mathf.FloorToInt((p.y - y0) / cel); if (ix < 0 || iy < 0 || ix >= nx || iy >= ny) continue; occ[ix, iy] = true; if (p.z < zmin[ix, iy]) zmin[ix, iy] = p.z; if (p.z > zmax[ix, iy]) zmax[ix, iy] = p.z; } } }
      var fila = new Queue<(int, int)>(); for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { if (occ[i, j]) { px[i, j] = i; py[i, j] = j; fila.Enqueue((i, j)); } else px[i, j] = -1; }
      while (fila.Count > 0) { var (i, j) = fila.Dequeue(); foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) }) { int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= nx || b >= ny || px[a, b] >= 0) continue; px[a, b] = px[i, j]; py[a, b] = py[i, j]; fila.Enqueue((a, b)); } }
    }
    bool Cel(Vector3 p, out int ix, out int iy) { ix = Mathf.FloorToInt((p.x - x0) / cel); iy = Mathf.FloorToInt((p.y - y0) / cel); return ix >= 0 && iy >= 0 && ix < nx && iy < ny; }
    public float Dist(Vector3 p) {
      if (!Cel(p, out var ix, out var iy)) return 0.1f;
      int sx = px[ix, iy], sy = py[ix, iy]; if (sx < 0) return 0.1f;
      float dz = p.z < zmin[sx, sy] ? zmin[sx, sy] - p.z : p.z > zmax[sx, sy] ? p.z - zmax[sx, sy] : 0f;
      if (occ[ix, iy]) return dz;
      float d2 = Mathf.Max(0, new Vector2(p.x - (x0 + (sx + 0.5f) * cel), p.y - (y0 + (sy + 0.5f) * cel)).magnitude - cel * 0.5f);
      return Mathf.Sqrt(d2 * d2 + dz * dz);
    }
    float Lado(Vector3 p, out bool ok) { ok = Cel(p, out var ix, out var iy) && occ[ix, iy]; if (!ok) return 0; float zm = (zmin[ix, iy] + zmax[ix, iy]) * 0.5f; if (p.z >= zmin[ix, iy] - 0.0005f && p.z <= zmax[ix, iy] + 0.0005f) return 0; return p.z - zm; }
    public bool Cruza(Vector3 a, Vector3 b) {
      var m = (a + b) * 0.5f; float sa = Lado(a, out var oa), sm = Lado(m, out var om), sb = Lado(b, out var ob);
      if ((oa && sa == 0) || (om && sm == 0) || (ob && sb == 0)) return true;
      return (oa && om && sa * sm < 0) || (om && ob && sm * sb < 0) || (oa && ob && sa * sb < 0);
    }
  }
  static (float dist, int cruz) Rapido(Campo c, List<Vector3> pts, List<(Vector3, Vector3)> ars, Matrix4x4 T) {
    float d = 9; foreach (var p in pts) { float x = c.Dist(T.MultiplyPoint3x4(p)); if (x < d) d = x; }
    int cz = 0; foreach (var (a, b) in ars) if (c.Cruza(T.MultiplyPoint3x4(a), T.MultiplyPoint3x4(b))) cz++;
    return (d, cz);
  }

  static string Encaixar(GameObject g, Animator an, GameObject pipa, string nome) {
    // referencial da pipa SEM escala (metros): origem/rotação da raiz da pipa
    var piv = pipa.transform.position; var rot = pipa.transform.rotation;
    var mundoParaP = Matrix4x4.TRS(piv, rot, Vector3.one).inverse;
    var malhas = MalhasPipa(pipa); var vela = new List<Malha>();
    foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(false)) if (mf.name == "Vela" && mf.sharedMesh.isReadable) { var M = mf.transform.localToWorldMatrix; vela.Add(new Malha { v = mf.sharedMesh.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(), t = mf.sharedMesh.triangles }); }
    var gr = GradeDe(malhas, mundoParaP);
    var semLinha = new List<Malha>(); foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(false)) if (mf.name != "Linha" && mf.sharedMesh && mf.sharedMesh.isReadable) { var M = mf.transform.localToWorldMatrix; semLinha.Add(new Malha { v = mf.sharedMesh.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(), t = mf.sharedMesh.triangles }); }
    var campo = new Campo(semLinha, mundoParaP);
    // contorno da vela (ocupação 4 mm no plano xy da pipa)
    var vv = vela.SelectMany(m => m.v).Select(x => mundoParaP.MultiplyPoint3x4(x)).ToList();
    float cel = 0.004f; float x0 = vv.Min(p => p.x) - 0.01f, y0 = vv.Min(p => p.y) - 0.01f; int nx = Mathf.CeilToInt((vv.Max(p => p.x) + 0.01f - x0) / cel), ny = Mathf.CeilToInt((vv.Max(p => p.y) + 0.01f - y0) / cel);
    var ocup = new bool[nx, ny];
    foreach (var m in vela) { var v = m.v.Select(x => mundoParaP.MultiplyPoint3x4(x)).ToArray(); for (int k = 0; k < m.t.Length; k += 3) { var a = v[m.t[k]]; var b = v[m.t[k + 1]]; var c = v[m.t[k + 2]];
        for (float s = 0; s <= 1; s += 0.2f) for (float t = 0; t <= 1 - s; t += 0.2f) { var p = a + (b - a) * s + (c - a) * t; ocup[Mathf.Clamp(Mathf.FloorToInt((p.x - x0) / cel), 0, nx - 1), Mathf.Clamp(Mathf.FloorToInt((p.y - y0) / cel), 0, ny - 1)] = true; } } }
    var bp = new Bounds(pipa.GetComponentsInChildren<Renderer>().Select(r => r.bounds.center).Aggregate(Vector3.zero, (s, x) => s + x) / Mathf.Max(1, pipa.GetComponentsInChildren<Renderer>().Length), Vector3.one * 1.4f);
    var corpo = LerCorpo(g, an, bp);
    // amostras para a busca (rápida): vértices e arestas das mãos completos; corpo sub-amostrado
    var ptsM = new[] { corpo.pts[0].Where((x, i) => i % 2 == 0).ToList(), corpo.pts[1].Where((x, i) => i % 2 == 0).ToList() }; var arM = new[] { corpo.ars[0].Where((x, i) => i % 2 == 0).ToList(), corpo.ars[1].Where((x, i) => i % 2 == 0).ToList() };
    var ptsC = corpo.pts[2].Where((x, i) => i % 8 == 0).ToList(); var arC = corpo.ars[2].Where((x, i) => i % 8 == 0).ToList();
    // ponto de partida: plano da pipa passando pelas palmas, contorno à altura em que a largura da pipa = distância entre as mãos
    var cE = mundoParaP.MultiplyPoint3x4(ptsM[0].Aggregate(Vector3.zero, (s, x) => s + x) / ptsM[0].Count);
    var cD = mundoParaP.MultiplyPoint3x4(ptsM[1].Aggregate(Vector3.zero, (s, x) => s + x) / ptsM[1].Count);
    // delta = movimento da pipa no próprio referencial (t em m, r em graus); avaliação: pontos do corpo levados para o referencial da pipa movida
    var piv0 = Vector3.zero;
    System.Func<Vector3, Vector3, Matrix4x4> Delta = (t, r) => Matrix4x4.TRS(piv0 + t, Quaternion.Euler(r), Vector3.one) * Matrix4x4.Translate(-piv0);
    string antes; { var m0 = Medir(gr, ptsM[0].Concat(ptsM[1]).ToList(), arM[0].Concat(arM[1]).ToList(), mundoParaP, 0.01f); antes = $"antes: mão×pipa {(m0.dist > 1 ? ">10" : (m0.dist * 1000).ToString("F1"))} mm, travessias {m0.cruz}"; }
    // cantos da vela (referencial da pipa) e altura do pescoço: a pipa fica abaixo do queixo
    var cantos = new[] { vv.OrderByDescending(q => q.y).First(), vv.OrderBy(q => q.y).First(), vv.OrderBy(q => q.x).First(), vv.OrderByDescending(q => q.x).First() };
    float pescocoY = an.GetBoneTransform(HumanBodyBones.Neck).position.y;
    bool exato = false; var arC2 = corpo.ars[2].Where((x, i) => i % 2 == 0).ToList();
    float Custo(Matrix4x4 D, out string det) {
      var T = D.inverse * mundoParaP; float custo = 0; det = "";
      for (int h = 0; h < 2; h++) { var (d, cz) = exato ? Medir(gr, corpo.pts[h], corpo.ars[h], T, 0.01f) : Rapido(campo, ptsM[h], arM[h], T); if (d > 1f) d = 0.02f; float fora = ForaDoContorno(ptsM[h], T, ocup, x0, y0, cel);
        custo += 60f * cz + Mathf.Max(0, d * 1000f - 3f) * 4f + 400f * (Mathf.Max(0, 0.25f - fora) + Mathf.Max(0, fora - 0.75f)); det += $"{(h == 0 ? "E" : "D")}:{d * 1000:F1}mm cz={cz} fora={fora:P0} "; }
      var (dc, czc) = exato ? Medir(gr, ptsC, arC2, T, 0.012f) : Rapido(campo, ptsC, arC, T); if (dc > 1f) dc = 0.02f; custo += 60f * czc + Mathf.Max(0, 6f - dc * 1000f) * 3f;
      var Mw0 = Matrix4x4.TRS(piv, rot, Vector3.one) * D; float topoY = cantos.Max(k => Mw0.MultiplyPoint3x4(k).y); custo += Mathf.Max(0, (topoY - (pescocoY - 0.03f)) * 1000f) * 20f;   // pipa não cobre o rosto
      det += $"corpo:{dc * 1000:F1}mm cz={czc}";
      return custo;
    }
    // início: roda no plano para alinhar as mãos com o eixo x e desce/sobe até a largura bater; z no meio das palmas
    var meio = (cE + cD) * 0.5f; float roll = Mathf.Atan2(cD.y - cE.y, cD.x - cE.x) * Mathf.Rad2Deg;
    float meiaSep = Vector2.Distance(new Vector2(cE.x, cE.y), new Vector2(cD.x, cD.y)) * 0.5f;
    // alturas (no referencial da pipa) em que a meia-largura da vela = meia separação das mãos: metade de baixo e de cima
    float yMeio = y0 + ny * cel * 0.5f; var yAlvos = new List<float>(); float yLarga = 0f, maxW = 0f;
    for (int iy = 0; iy < ny; iy++) { int a = -1, b = -1; for (int ix = 0; ix < nx; ix++) if (ocup[ix, iy]) { if (a < 0) a = ix; b = ix; } if (a >= 0 && (b - a) * cel > maxW) { maxW = (b - a) * cel; yLarga = y0 + (iy + 0.5f) * cel; } }
    foreach (var baixo in new[] { true, false }) { float yA = 0, md = 9f;
      for (int iy = 0; iy < ny; iy++) { float y = y0 + (iy + 0.5f) * cel; if (baixo != (y < yLarga)) continue; int a = -1, b = -1; for (int ix = 0; ix < nx; ix++) if (ocup[ix, iy]) { if (a < 0) a = ix; b = ix; } if (a < 0) continue; float mw = (b - a + 1) * cel * 0.5f; if (Mathf.Abs(mw - meiaSep) < md) { md = Mathf.Abs(mw - meiaSep); yA = y; } }
      if (md < 9f) yAlvos.Add(yA); }
    piv0 = Vector3.zero;   // pivô fixo na origem da pipa; os pontos de partida já levam a borda certa às mãos
    var rnd = new System.Random(nome.GetHashCode());
    (Vector3, Vector3, float) Fase1(Vector3 tIni, Vector3 rIni) {
      var bt = tIni; var br = rIni; float bc = Custo(Delta(bt, br), out _); float pT = 0.03f, pR = 8f;
      for (int it = 0; it < 900 && bc > 0.01f; it++) {
        var tt = bt + new Vector3((float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1)) * pT;
        var rr = br + new Vector3((float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1)) * pR;
        float c = Custo(Delta(tt, rr), out _); if (c < bc) { bc = c; bt = tt; br = rr; } else if (it % 70 == 69) { pT *= 0.75f; pR *= 0.75f; }
      }
      return (bt, br, bc);
    }
    // partidas: a colocação aprovada (pipa_na_mao) e, para cada altura achada, a borda da vela nas mãos (girada no plano)
    var partidas = new List<(Vector3, Vector3)> { (Vector3.zero, Vector3.zero) };
    foreach (var yA in yAlvos) { var rq = Quaternion.Euler(0, 0, roll); partidas.Add((meio - rq * new Vector3(0, yA, 0), new Vector3(0, 0, roll))); }
    var cands = partidas.Select(pp => Fase1(pp.Item1, pp.Item2)).ToList();
    // 2ª fase: medida EXATA (triângulo a triângulo) — escolhe a melhor partida e refina até zerar travessias e cumprir contato/pescoço
    exato = true;
    var melhorT = Vector3.zero; var melhorR = Vector3.zero; float melhor = float.MaxValue;
    foreach (var cd in cands) { float c = Custo(Delta(cd.Item1, cd.Item2), out _); if (c < melhor) { melhor = c; melhorT = cd.Item1; melhorR = cd.Item2; } }
    float passoT = 0.012f, passoR = 4f; int itEx = 0;
    for (; itEx < 400 && melhor > 0.01f; itEx++) {
      var tt = melhorT + new Vector3((float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1)) * passoT;
      var rr = melhorR + new Vector3((float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1), (float)(rnd.NextDouble() * 2 - 1)) * passoR;
      float c = Custo(Delta(tt, rr), out _); if (c < melhor) { melhor = c; melhorT = tt; melhorR = rr; } else if (itEx % 50 == 49) { passoT *= 0.7f; passoR *= 0.7f; }
    }
    // aplica: pipa movida = pipa · delta
    var Dm = Delta(melhorT, melhorR); var Mw = Matrix4x4.TRS(piv, rot, Vector3.one) * Dm;
    pipa.transform.SetPositionAndRotation(Mw.GetColumn(3), Mw.rotation);
    // conferência EXATA final: malhas completas (mãos e corpo inteiro perto da pipa), pipa já no lugar
    var T2 = Matrix4x4.TRS(pipa.transform.position, pipa.transform.rotation, Vector3.one).inverse;
    var gr2 = GradeDe(MalhasPipa(pipa), T2);
    var fE = Medir(gr2, corpo.pts[0], corpo.ars[0], T2, 0.01f); var fD = Medir(gr2, corpo.pts[1], corpo.ars[1], T2, 0.01f); var fC = Medir(gr2, corpo.pts[2], corpo.ars[2], T2, 0.012f);
    float foE = ForaDoContorno(corpo.pts[0], T2 * Matrix4x4.identity, ocup, x0, y0, cel), foD = ForaDoContorno(corpo.pts[1], T2, ocup, x0, y0, cel);
    bool ok = fE.dist <= 0.008f && fD.dist <= 0.008f && fE.cruz == 0 && fD.cruz == 0 && fC.cruz == 0 && cantos.Max(k => Mw.MultiplyPoint3x4(k).y) <= pescocoY;
    return $"    PIPA {nome}: {antes} | movida {melhorT.magnitude * 100:F1} cm, giro {melhorR.ToString("F1")}° | MÃO E×PIPA {(fE.dist > 1 ? ">10" : (fE.dist * 1000).ToString("F1"))} mm trav {fE.cruz} dedos fora {foE:P0} | MÃO D×PIPA {(fD.dist > 1 ? ">10" : (fD.dist * 1000).ToString("F1"))} mm trav {fD.cruz} dedos fora {foD:P0} | topo da pipa {(cantos.Max(k => Mw.MultiplyPoint3x4(k).y) - pescocoY) * 100:F1} cm do pescoço | CORPO×PIPA {(fC.dist > 1 ? ">12" : (fC.dist * 1000).ToString("F1"))} mm trav {fC.cruz} | custo final {melhor:F2} ({itEx} passos exatos) => {(ok ? "OK" : "FALHA")}\n";
  }

  // ------------------------------------------------------------------ peças soltas
  static string Soltas(GameObject g) {
    var todos = new List<Vector3>(); var dono = new List<int>(); var nomeIlha = new List<string>(); var ehBase = new List<bool>(); int id = 0; var tris = new List<(Vector3, Vector3, Vector3, int)>();
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue; Malha mm;
      if (r is SkinnedMeshRenderer s && s.sharedMesh) mm = Assar(s);
      else if (r.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh && mf.sharedMesh.isReadable) { var M = r.transform.localToWorldMatrix; mm = new Malha { v = mf.sharedMesh.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(), t = mf.sharedMesh.triangles }; }
      else continue;
      int n = mm.v.Length; var pai = Enumerable.Range(0, n).ToArray();
      int F(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
      for (int k = 0; k < mm.t.Length; k += 3) { int a = F(mm.t[k]); pai[F(mm.t[k + 1])] = a; pai[F(mm.t[k + 2])] = a; }
      var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < n; i++) { var key = Vector3Int.RoundToInt(mm.v[i] * 10000f); if (pos.TryGetValue(key, out var j)) pai[F(i)] = F(j); else pos[key] = i; }
      var usados = new HashSet<int>(mm.t);
      var mapa = new Dictionary<int, int>();
      for (int i = 0; i < n; i++) { if (!usados.Contains(i)) continue; int raiz = F(i); if (!mapa.TryGetValue(raiz, out var k)) { k = id++; mapa[raiz] = k; nomeIlha.Add(r.name); ehBase.Add(r.name.StartsWith("AvatarBase")); } todos.Add(mm.v[i]); dono.Add(k); }
      for (int k = 0; k < mm.t.Length; k += 3) tris.Add((mm.v[mm.t[k]], mm.v[mm.t[k + 1]], mm.v[mm.t[k + 2]], mapa[F(mm.t[k])]));
    }
    const float C = 0.02f; var grade = new Dictionary<Vector3Int, List<int>>();
    for (int i = 0; i < todos.Count; i++) { var k = Vector3Int.FloorToInt(todos[i] / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(i); }
    var porIlha = new Dictionary<int, List<int>>(); for (int i = 0; i < todos.Count; i++) { if (!porIlha.TryGetValue(dono[i], out var l)) porIlha[dono[i]] = l = new List<int>(); l.Add(i); }
    var sb = new System.Text.StringBuilder(); int soltas = 0, conf = 0;
    foreach (var kv in porIlha) {
      if (ehBase[kv.Key] || kv.Value.Count < 15) continue; conf++;   // roupas, cabelo, adereços (o corpo-base é uma peça só)
      float dmin = 9f;
      foreach (var i in kv.Value) { var k0 = Vector3Int.FloorToInt(todos[i] / C);
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++) if (grade.TryGetValue(k0 + new Vector3Int(dx, dy, dz), out var l)) foreach (var j in l) if (dono[j] != kv.Key) { float d = (todos[j] - todos[i]).magnitude; if (d < dmin) dmin = d; } }
      if (dmin > 0.005f) {   // vértice×vértice exagera (malha esparsa): confere ponto×TRIÂNGULO das outras peças
        var bi = new Bounds(todos[kv.Value[0]], Vector3.zero); foreach (var i in kv.Value) bi.Encapsulate(todos[i]); bi.Expand(0.04f);
        var perto = tris.Where(t => t.Item4 != kv.Key && bi.Contains(t.Item1)).ToList();
        dmin = 9f; foreach (var i in kv.Value) foreach (var t in perto) { float d = (PontoMaisPerto(todos[i], t.Item1, t.Item2, t.Item3) - todos[i]).magnitude; if (d < dmin) dmin = d; }
      }
      if (dmin > 0.003f) { soltas++; sb.Append($"      SOLTA {nomeIlha[kv.Key]} v={kv.Value.Count} vão (ponto×triângulo)={(dmin > 1 ? ">2cm" : (dmin * 1000).ToString("F0") + " mm")}\n"); }
    }
    return $"  {g.name}: ilhas conferidas (roupa/cabelo/adereço) {conf}, soltas {soltas}\n" + sb;
  }

  // ------------------------------------------------------------------ o que aparece acima das cabeças
  static string AcimaDasCabecas(Camera cam, List<GameObject> corpos) {
    var sb = new System.Text.StringBuilder();
    var meus = new HashSet<Transform>(corpos.SelectMany(g => g.GetComponentsInChildren<Transform>(true)));
    foreach (var g in corpos) {
      var an = g.GetComponentInChildren<Animator>(true); var cab = an.GetBoneTransform(HumanBodyBones.Head);
      float topo = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Max(r => r.bounds.max.y);
      var achados = new Dictionary<string, float>();
      for (float dy = -0.12f; dy <= 0.36f; dy += 0.03f) for (float dx = -0.20f; dx <= 0.201f; dx += 0.04f) {
        var alvo = new Vector3(cab.position.x, topo + dy, cab.position.z) + cam.transform.right * dx;
        var raio = new Ray(cam.transform.position, (alvo - cam.transform.position).normalized);
        float dAlvo = (alvo - cam.transform.position).magnitude;
        if (Physics.Raycast(raio, out var h, 400f) && !meus.Contains(h.transform) && h.distance > dAlvo) { var k = h.collider.name; if (!achados.ContainsKey(k)) achados[k] = h.distance - dAlvo; }
      }
      sb.Append($"    acima de {g.name}: " + (achados.Count == 0 ? "só céu" : string.Join(", ", achados.Select(kv => $"{kv.Key} ({kv.Value:F0} m atrás)"))) + "\n");
    }
    return sb.ToString();
  }

  // objetos FINOS do fundo (poste, luminária, antena, placa) que aparecem no halo de uma cabeça: do queixo até 45 cm acima do topo, ±35 cm para os lados
  // ------------------------------------------------------------------ conferência POR PIXEL: máscara dos personagens × máscara dos objetos finos do fundo
  // (poste, luminária, antena, caixa, placa...). Mede, na foto, o vão entre a parte VISÍVEL de cada objeto fino e a cabeça (do pescoço para cima)
  // de cada pessoa. Vão < 8 cm (na profundidade da cabeça) = "colado" (parece coque/acessório ou objeto atravessando) -> conta 1.
  static Material matMasc; static Renderer[] altos = new Renderer[0]; static MeshRenderer[] todosPerto = new MeshRenderer[0]; static Material matID; static Renderer[] estranhos = new Renderer[0]; static List<Renderer> escondidos = new List<Renderer>();
  static Dictionary<SkinnedMeshRenderer, Mesh> cenaAssada = new Dictionary<SkinnedMeshRenderer, Mesh>();
  static bool Pessoa(Renderer r) { var t = r.transform; for (int i = 0; i < 6 && t != null; i++, t = t.parent) { var n = t.name.ToLowerInvariant(); if (n.Contains("bike") || n.Contains("bmx") || n.Contains("bicicleta") || n.Contains("npc") || n.Contains("morador") || n.Contains("estatua_digo")) return true; } return false; }
  static Dictionary<GameObject, List<Mesh>> assados = new Dictionary<GameObject, List<Mesh>>();
  static bool[] Mascara(Camera cam, int w, int h, System.Action<UnityEngine.Rendering.CommandBuffer> desenhar) {
    if (matMasc == null) { matMasc = new Material(Shader.Find("Hidden/Internal-Colored")); matMasc.hideFlags = HideFlags.HideAndDontSave; matMasc.SetColor("_Color", Color.white); matMasc.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always); matMasc.SetInt("_ZWrite", 0); matMasc.SetInt("_Cull", 0); tempObj.Add(matMasc); }
    var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
    var cb = new UnityEngine.Rendering.CommandBuffer();
    cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, Color.black);
    cb.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
    desenhar(cb); Graphics.ExecuteCommandBuffer(cb); cb.Release();
    var antes = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
    var px = t.GetPixels32(); Object.DestroyImmediate(t); var m = new bool[w * h]; for (int i = 0; i < m.Length; i++) m[i] = px[i].r > 127; return m;
  }
  static List<Mesh> Assados(GameObject g) {
    if (assados.TryGetValue(g, out var l)) return l; l = new List<Mesh>();
    foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; Mesh m = null;
      if (r is SkinnedMeshRenderer s && s.sharedMesh) { var b = new Mesh(); s.BakeMesh(b, true); var M = r.transform.localToWorldMatrix; b.vertices = b.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(); m = b; tempObj.Add(b); }
      else if (r.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh) { var b = Object.Instantiate(mf.sharedMesh); if (b.isReadable) { var M = r.transform.localToWorldMatrix; b.vertices = b.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(); m = b; tempObj.Add(b); } }
      if (m != null) l.Add(m); }
    assados[g] = l; return l;
  }
  // ------------------------------------------------------------------ conferência FINAL por ID de objeto (com profundidade): em volta de cada cabeça
  // (até 8 cm, na profundidade da cabeça) não pode aparecer NENHUM objeto pequeno na foto (poste, fio, planta, caixa, placa, antena...).
  // "Pequeno" = ocupa menos de 0,6 % da foto. Fundo grande (céu, parede, morro, copa de árvore, prédio) pode encostar.
  static string VerificaID(Camera cam, List<GameObject> corpos, out int n) {
    const int w = 768, h = 525; n = 0; var sb = new System.Text.StringBuilder();
    if (matID == null) { matID = new Material(Shader.Find("Hidden/Internal-Colored")); matID.hideFlags = HideFlags.HideAndDontSave; matID.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual); matID.SetInt("_ZWrite", 1); matID.SetInt("_Cull", 0); tempObj.Add(matID); }
    var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { sRGB = false });
    var cb = new UnityEngine.Rendering.CommandBuffer(); cb.SetRenderTarget(rt); cb.ClearRenderTarget(true, true, Color.clear);
    cb.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
    var mpb = new MaterialPropertyBlock(); var lista = new List<Renderer>();
    System.Func<int, Vector4> Cor = id => new Vector4((id & 255) / 255f, ((id >> 8) & 255) / 255f, ((id >> 16) & 255) / 255f, 1f);
    // pessoas do grupo = id 1
    mpb.SetVector("_Color", Cor(1)); foreach (var g in temp) foreach (var m in Assados(g)) for (int k = 0; k < m.subMeshCount; k++) cb.DrawMesh(m, Matrix4x4.identity, matID, k, 0, mpb);
    var fr = GeometryUtility.CalculateFrustumPlanes(cam);
    foreach (var r in todosPerto) { if (r.forceRenderingOff || !GeometryUtility.TestPlanesAABB(fr, r.bounds)) continue; lista.Add(r); int id = lista.Count + 1; var mf = r.GetComponent<MeshFilter>();
      var b = new MaterialPropertyBlock(); b.SetVector("_Color", Cor(id)); for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) cb.DrawMesh(mf.sharedMesh, r.localToWorldMatrix, matID, k, 0, b); }
    Graphics.ExecuteCommandBuffer(cb); cb.Release();
    var antes = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
    var px = t.GetPixels32(); Object.DestroyImmediate(t);
    var ids = new int[w * h]; var conta = new Dictionary<int, int>();
    for (int i = 0; i < ids.Length; i++) { int id = px[i].a < 128 ? 0 : px[i].r | (px[i].g << 8) | (px[i].b << 16); ids[i] = id; if (id > 1) { conta.TryGetValue(id, out var c); conta[id] = c + 1; } }
    int limiteArea = Mathf.RoundToInt(w * h * 0.006f);
    foreach (var g in corpos) {
      var an = g.GetComponentInChildren<Animator>(true); var hb = an.GetBoneTransform(HumanBodyBones.Head); var pe = an.GetBoneTransform(HumanBodyBones.Neck);
      float topo = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Max(r => r.bounds.max.y);
      var vt = cam.WorldToViewportPoint(new Vector3(hb.position.x, topo, hb.position.z)); var vn = cam.WorldToViewportPoint(pe.position);
      float pm = h / (2f * vt.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
      int cx = Mathf.RoundToInt(vt.x * w), yTop = Mathf.RoundToInt(vt.y * h) + 2, yNeck = Mathf.RoundToInt(vn.y * h), hx = Mathf.RoundToInt(0.30f * pm), lim = Mathf.Max(2, Mathf.RoundToInt(0.08f * pm));
      var achados = new Dictionary<int, int>();
      for (int y = yNeck; y <= yTop; y++) for (int x = cx - hx; x <= cx + hx; x++) { if (x < 0 || y < 0 || x >= w || y >= h || ids[y * w + x] != 1) continue;
        for (int dy = -lim; dy <= lim; dy++) for (int dx = -lim; dx <= lim; dx++) { int a = x + dx, b2 = y + dy; if (a < 0 || b2 < 0 || a >= w || b2 >= h || dx * dx + dy * dy > lim * lim) continue; int id = ids[b2 * w + a]; if (id <= 1) continue; if (conta[id] < limiteArea && !achados.ContainsKey(id)) achados[id] = conta[id]; } }
      if (achados.Count > 0) { n++; sb.Append($"{g.name.Replace("t13_", "")}: perto da cabeça {string.Join(", ", achados.Keys.Take(4).Select(id => id - 2 < lista.Count ? lista[id - 2].name : "?"))}; "); }
    }
    if (n == 0) sb.Append("nenhum objeto pequeno encostado em cabeça");
    return sb.ToString();
  }

  static string Colados(Camera cam, List<GameObject> corpos, Renderer[] cena, out int n, string salvar = null) {
    const int w = 640, h = 438; n = 0; var sb = new System.Text.StringBuilder();
    var C = Mascara(cam, w, h, cb => { foreach (var g in temp) foreach (var m in Assados(g)) for (int k = 0; k < m.subMeshCount; k++) cb.DrawMesh(m, Matrix4x4.identity, matMasc, k, 0); });
    // objetos finos ATRÁS das pessoas (mais longe que 1 m atrás do centro do grupo)
    var centro = corpos.Select(g => g.transform.position).Aggregate(Vector3.zero, (a, b) => a + b) / corpos.Count; float dGrupo = (centro - cam.transform.position).magnitude;
    var P = Mascara(cam, w, h, cb => { foreach (var r in altos) { if ((r.bounds.ClosestPoint(cam.transform.position) - cam.transform.position).magnitude < dGrupo + 0.5f) continue; var mf0 = r.GetComponent<MeshFilter>(); if (mf0 && mf0.sharedMesh) { for (int k = 0; k < mf0.sharedMesh.subMeshCount; k++) cb.DrawMesh(mf0.sharedMesh, r.localToWorldMatrix, matMasc, k, 0); } else cb.DrawRenderer(r, matMasc, 0, 0); }
      foreach (var r in cena) { if (r is SkinnedMeshRenderer || Pessoa(r)) continue; var bs = r.bounds.size; bool vertical = Mathf.Max(bs.x, bs.z) < 0.8f && bs.y > 1.5f; bool palm = Palmeira(r); int tr = Tronco(r); if (!FinoR(r) && !vertical && !palm && tr < 0) continue; if ((r.bounds.ClosestPoint(cam.transform.position) - cam.transform.position).magnitude < dGrupo + 0.5f) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) { if (!palm && tr >= 0 && !FinoR(r) && !vertical && k != tr) continue; cb.DrawMesh(mf.sharedMesh, r.localToWorldMatrix, matMasc, k, 0); } } });
    // pessoas/animais/bicicletas do cenário: qualquer pedaço visível na foto conta (ex.: NPC parado atrás do grupo)
    var Q = Mascara(cam, w, h, cb => { foreach (var r in estranhos) { if (r.forceRenderingOff) continue; if ((r.bounds.ClosestPoint(cam.transform.position) - cam.transform.position).magnitude < 0.3f) continue; Mesh m = null;
      if (r is SkinnedMeshRenderer sk) { if (!cenaAssada.TryGetValue(sk, out m)) { m = new Mesh(); sk.BakeMesh(m, true); var M = r.transform.localToWorldMatrix; m.vertices = m.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray(); cenaAssada[sk] = m; tempObj.Add(m); } for (int k = 0; k < m.subMeshCount; k++) cb.DrawMesh(m, Matrix4x4.identity, matMasc, k, 0); }
      else { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) cb.DrawMesh(mf.sharedMesh, r.localToWorldMatrix, matMasc, k, 0); } else cb.DrawRenderer(r, matMasc, 0, 0); } } });
    // ninguém (nem pipa) pode estar tapado por objeto do cenário entre a câmera e o grupo: raios até os vértices
    { var meusT = new HashSet<Transform>(temp.SelectMany(g => g.GetComponentsInChildren<Transform>(true))); var co = cam.transform.position;
      foreach (var g in temp) { int tot = 0, tap = 0; foreach (var m in Assados(g)) { var vs = m.vertices; for (int i = 0; i < vs.Length; i += 37) { tot++; var d = vs[i] - co; float L = d.magnitude;
          var hs = Physics.RaycastAll(co, d / L, L - 0.05f); if (hs.Any(x => !meusT.Contains(x.transform))) tap++; } }
        if (tot > 0 && tap > tot * 0.01f) { n++; sb.Append($"{g.name.Replace("t13_", "")} tapado por cenário {100f * tap / tot:F0}%; "); } } }
    // hastes muito finas e altas (vergalhão/para-raios de prédio, > 20 m e < 30 cm): parecem um risco no céu -> qualquer pedaço visível conta
    { int vh = 0; var co = cam.transform.position;
      foreach (var r in altos) { var bz = r.bounds.size; if (!(bz.y > 20f && Mathf.Max(bz.x, bz.z) < 0.3f)) continue;
        for (int k = 0; k <= 20; k++) { var q = new Vector3(r.bounds.center.x, r.bounds.min.y + bz.y * k / 20f, r.bounds.center.z); var v = cam.WorldToViewportPoint(q); if (v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
          var d = q - co; var raiz = r.transform.root; if (!Physics.RaycastAll(co, d.normalized, d.magnitude - 3f).Any(x => x.transform.root != raiz)) vh++; } }
      if (vh > 0) { sb.Append($"(haste fina no quadro: {vh} pontos, só aviso); "); } }
    // (a Estatua_Digo, 42 m, entra em "estranhos": fica sem desenhar só durante o render, porque aparecia atrás de ombro/cabeça)
    int vistosQ = 0; for (int i = 0; i < Q.Length; i++) if (Q[i] && !C[i]) vistosQ++;
    if (vistosQ > 0) { n++; sb.Append($"pessoa/bicicleta do cenário visível: {vistosQ} px; "); }
    if (salvar != null) { var t = new Texture2D(w, h, TextureFormat.RGB24, false); var px = new Color32[w * h]; for (int i = 0; i < px.Length; i++) px[i] = C[i] ? new Color32(255, 255, 255, 255) : P[i] ? new Color32(255, 0, 0, 255) : new Color32(0, 0, 0, 255); t.SetPixels32(px); t.Apply(); System.IO.File.WriteAllBytes(salvar, t.EncodeToPNG()); Object.DestroyImmediate(t); }
    // a máscara pode sair de cabeça para baixo (D3D): confere pela cabeça do 1º
    foreach (var g in corpos) {
      var an = g.GetComponentInChildren<Animator>(true); var hb = an.GetBoneTransform(HumanBodyBones.Head); var pe = an.GetBoneTransform(HumanBodyBones.Neck);
      float topo = Assados(g).Count > 0 ? g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Max(r => r.bounds.max.y) : hb.position.y + 0.15f;
      var vt = cam.WorldToViewportPoint(new Vector3(hb.position.x, topo, hb.position.z)); var vn = cam.WorldToViewportPoint(pe.position);
      float pm = h / (2f * vt.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
      int cx = Mathf.RoundToInt(vt.x * w), yTop = Mathf.RoundToInt(vt.y * h) + 2, yNeck = Mathf.RoundToInt(vn.y * h);
      int R = Mathf.Max(3, Mathf.RoundToInt(0.15f * pm)); int lim = Mathf.Max(2, Mathf.RoundToInt(0.08f * pm)); int hx = Mathf.RoundToInt(0.30f * pm);
      bool flip = false;   // conferido na mascara_0.png: a máscara sai na mesma orientação da foto
      System.Func<bool[], int, int, bool> Em = (M, x, y) => { if (x < 0 || y < 0 || x >= w || y >= h) return false; return M[(flip ? h - 1 - y : y) * w + x]; };
      // BFS a partir dos pixels da cabeça (máscara C entre pescoço e topo, ±30 cm), até R; o 1º pixel de objeto fino visível (P e não C) dá o vão
      var dist = new Dictionary<int, int>(); var fila = new Queue<(int, int)>();
      for (int y = yNeck; y <= yTop; y++) for (int x = cx - hx; x <= cx + hx; x++) if (Em(C, x, y)) { dist[y * w + x] = 0; fila.Enqueue((x, y)); }
      int vao = int.MaxValue;
      while (fila.Count > 0) { var (x, y) = fila.Dequeue(); int d = dist[y * w + x]; if (d >= vao || d >= R) continue;
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int a = x + dx, b = y + dy; if (a < 0 || b < 0 || a >= w || b >= h) continue; int k = b * w + a; if (dist.ContainsKey(k)) continue; dist[k] = d + 1;
          if (Em(P, a, b) && !Em(C, a, b)) { if (d + 1 < vao) vao = d + 1; continue; }
          if (!Em(C, a, b)) fila.Enqueue((a, b)); } }
      bool colado = vao <= lim; if (colado) n++;
      sb.Append($"{g.name.Replace("t13_", "")}: vão cabeça×objeto fino {(vao == int.MaxValue ? ">15" : (vao / pm * 100f).ToString("F0"))} cm{(colado ? " COLADO" : "")}; ");
    }
    return sb.ToString();
  }

  static string Suspeitos(Camera cam, List<GameObject> corpos, Renderer[] cena, int H, out int n) {
    var sb = new System.Text.StringBuilder(); n = 0; var vistos = new HashSet<string>();
    foreach (var g in corpos) {
      var an = g.GetComponentInChildren<Animator>(true); var hb = an.GetBoneTransform(HumanBodyBones.Head);
      float topo = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Max(r => r.bounds.max.y);
      var sp = Vector3.Scale(cam.WorldToViewportPoint(new Vector3(hb.position.x, topo, hb.position.z)), new Vector3(W, H, 1f)); if (sp.z <= 0) continue;
      float pm = H / (2f * sp.z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
      float hx0 = sp.x - 0.35f * pm, hx1 = sp.x + 0.35f * pm, hy0 = sp.y - 0.30f * pm, hy1 = sp.y + 0.45f * pm;   // cabeça inteira + 35 cm para os lados + 45 cm acima
      foreach (var r in cena) {
        var b = r.bounds; float dc = (b.center - cam.transform.position).magnitude; if (dc < sp.z + 0.3f) continue;   // só o que está atrás
        float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; bool atras = false;
        for (int k = 0; k < 8; k++) { var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var s = Vector3.Scale(cam.WorldToViewportPoint(c), new Vector3(W, H, 1f)); if (s.z <= 0) { atras = true; break; } x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y); }
        if (atras) continue;
        if (x1 < hx0 || x0 > hx1) continue;               // não cruza o halo na horizontal
        if (y1 < hy0 || y0 > hy1) continue;               // não cruza o halo na vertical (poste passando atrás da cabeça também conta)
        bool f = FinoR(r); if (!f && (x1 - x0) / pm > 0.7f) continue;   // largo (casa, árvore, prédio): fundo normal
        n += f ? 10 : 1; /* poste/luminária/antena pesa 10 */ var k2 = r.name + "@" + g.name; if (vistos.Add(k2)) sb.Append($"{r.name} atrás de {g.name}; ");
      }
    }
    return sb.ToString();
  }

  static readonly string[] FINOS = { "poste", "lum", "antena", "bandeirola", "rabiola", "placa", "para-raio", "pararaio", "mastro", "haste", "vara", "fio", "ramal", "cabo", "wire" };
  static bool Palmeira(Renderer r) { var n = r.name.ToLowerInvariant(); return n.Contains("palmeira") || n.Contains("palm") || n.Contains("coqueir"); }
  static int Tronco(Renderer r) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; var n = ms[i].name.ToLowerInvariant(); if (n.Contains("tronco") || n.Contains("trunk") || n.Contains("bark")) return i; } return -1; }
  static bool FinoR(Renderer r) { return Fino(r.name) || (r.transform.parent && Fino(r.transform.parent.name)); }
  static bool Fino(string n) { n = n.ToLowerInvariant(); foreach (var k in FINOS) if (n.Contains(k)) return true; return false; }

  static float Cadeia(Animator a) {
    float s = 0f; var cs = new[] { new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head }, new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot } };
    foreach (var ch in cs) { Transform ant = null; foreach (var b in ch) { var t = a.GetBoneTransform(b); if (t == null) continue; if (ant != null) s += Vector3.Distance(ant.position, t.position); ant = t; } }
    return s;
  }
}
