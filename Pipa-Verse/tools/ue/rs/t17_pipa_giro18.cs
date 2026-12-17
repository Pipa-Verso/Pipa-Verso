// t17 rodada18 (16/11/2026) — GIRO DA PIPA NA MÃO do morador com o clipe morador_correr_pipa REGERADO (rodada 12). Base: perseg_anim_morador_
// medir.cs (12/11, mesma conta do PerseguicaoPipas.PorNaMaoClipe / prova da corrida). A prova da rodada 17 no Play: pipa × corpo −124,7 mm
// com os maoPipaCima/Costas do JSON (o giro de 30° achado em 12/11 com o clipe ANTIGO). Fora do Play, cena de prévia, avatar
// Genies_Jogador: (1) folga com o JSON de hoje; (2) procura o MENOR giro da pipa em volta da ponta presa nos dedos, a partir da pega do
// Blender (dados/morador_correr_pipa.json), com folga ≥ 5 mm em TODOS os quadros (procura de 2 em 2, o escolhido conferido quadro a
// quadro). MODO "medir": só escreve; "gravar": troca SÓ maoPipaCima/maoPipaCostas no Resources/perseguicao_pipa.json (o .sh guarda a
// cópia). Saída: tools/agentes_12-11/t17_andar/rodada18/pipa_giro.txt, linha T17_PIPA=OK|ERRO.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Playables; using UnityEngine.Animations;
using System.Linq; using System.Text; using System.IO; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/unity_anim/";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada18/";
  const string JSON = "Assets/PipaVerse/Resources/perseguicao_pipa.json";
  const string FBX = "Assets/PipaVerse/Animacoes/Genies/genies_morador_correr_pipa.fbx";
  const string ANIM = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/morador_correr_pipa.anim";
  const string MODO = "@MODO@";
  static StringBuilder sb;
  public static string Run() {
    sb = new StringBuilder(); string arg = MODO.StartsWith("@") ? "medir" : MODO;
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "Play/compilando: nada feito";
    try { if (arg == "importar") return "importar desligado na rodada 18"; Medir(arg == "gravar"); } catch (System.Exception e) { sb.AppendLine("T17_PIPA=ERRO exceção " + e); }
    Directory.CreateDirectory(SAI); File.WriteAllText(SAI + "pipa_giro.txt", sb.ToString());
    return sb.ToString();
  }

  static void Importar() {
    AssetDatabase.ImportAsset(FBX, ImportAssetOptions.ForceSynchronousImport);
    var mi = AssetImporter.GetAtPath(FBX) as ModelImporter; if (mi == null) { sb.AppendLine("sem " + FBX); return; }
    mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Off;
    var hd = mi.humanDescription; hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f; hd.armStretch = 0f; hd.legStretch = 0f; mi.humanDescription = hd;
    var clips = mi.defaultClipAnimations;
    foreach (var c in clips) {
      c.loopTime = true; c.loopPose = true;
      c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
      c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true; c.heightFromFeet = false;
    }
    mi.clipAnimations = clips; mi.SaveAndReimport();
    var av = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().FirstOrDefault();
    var fonte = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
    if (fonte == null) { sb.AppendLine("sem clipe no FBX"); return; }
    var clip = Object.Instantiate(fonte); clip.name = "morador_correr_pipa";
    AssetDatabase.DeleteAsset(ANIM); AssetDatabase.CreateAsset(clip, ANIM); AssetDatabase.SaveAssets();
    sb.AppendLine($"IMPORTADO {ANIM}: avatar humano={(av != null && av.isValid && av.isHuman)} humanMotion={clip.humanMotion} dur={clip.length:F4}s ({clip.length * 120:F1} q a 120) loop={clip.isLooping} averageSpeed={clip.averageSpeed.magnitude:F3}");
  }

  static Quaternion Guinada(AnimationClipPlayable p, float dur, PlayableGraph g, HumanPoseHandler h) {   // a mesma do CorredorPipa
    var soma = Vector3.zero; var hp = new HumanPose();
    for (int i = 0; i < 8; i++) { p.SetTime(dur * i / 8f); g.Evaluate(0f); h.GetHumanPose(ref hp); var f = hp.bodyRotation * Vector3.forward; f.y = 0f; if (f.sqrMagnitude > 1e-6f) soma += f.normalized; }
    return soma.sqrMagnitude > 1e-6f ? Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up)) : Quaternion.identity;
  }

  static void Medir(bool gravar) {
    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM); if (clip == null) { sb.AppendLine("sem " + ANIM); return; }
    var j = JObject.Parse(File.ReadAllText(D + "dados/morador_correr_pipa.json")); var q0 = (JObject)j["quadros"][0];
    float[] A(JToken t) => t.ToObject<float[]>();
    var anc = A(q0["anc"]); var cima = A(q0["cima"]); var costas = A(q0["costas"]); float maoB = (float)q0["mao_comp"];
    int N = (int)j["n"]; float fps = (float)j["fps"]; float dur = clip.length;
    sb.AppendLine($"clipe {clip.name}: {dur:F4} s (Blender {N} q a {fps} = {N / fps:F4} s), humano={clip.humanMotion}, loop={clip.isLooping}");
    var cena = EditorSceneManager.NewPreviewScene();
    try {
      // ---- 1) fidelidade: o clipe no esqueleto do próprio FBX (o mesmo do Blender) × posições do Blender
      {
        var mod = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FBX), cena);
        var an = mod.GetComponent<Animator>() ?? mod.AddComponent<Animator>();
        an.avatar = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().First();
        var g = PlayableGraph.Create("med_fbx"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var pc = AnimationClipPlayable.Create(g, clip); pc.SetApplyFootIK(false); var sa = AnimationPlayableOutput.Create(g, "s", an); sa.SetSourcePlayable(pc);
        var B = new (string n, HumanBodyBones b)[] { ("RightHand", HumanBodyBones.RightHand), ("LeftHand", HumanBodyBones.LeftHand), ("RightToeBase", HumanBodyBones.RightToes), ("LeftToeBase", HumanBodyBones.LeftToes), ("Head", HumanBodyBones.Head) };
        float pior = 0; string onde = "";
        for (int f = 0; f < N; f += 2) {
          pc.SetTime(f / fps); g.Evaluate(0f);
          var hips = an.GetBoneTransform(HumanBodyBones.Hips).position; var qd = j["quadros"][f]; var hb = A(qd["Hips"]);
          foreach (var (n, b) in B) {
            var t = an.GetBoneTransform(b); if (t == null) continue; var pbv = A(qd[n]);
            var rb = new Vector3(-(pbv[0] - hb[0]), pbv[2] - hb[2], -(pbv[1] - hb[1]));   // Blender (x,y,z) → Unity FBX (−x, z, −y), relativo ao quadril
            var ru = t.position - hips; float e = (Quaternion.Inverse(Rot0(an)) * ru - rb).magnitude;
            if (e > pior) { pior = e; onde = $"{n} q{f}"; }
          }
        }
        sb.AppendLine($"juntas no esqueleto do FBX (Humanoid) × Blender, relativas ao quadril: pior {pior * 1000:F1} mm ({onde})");
        g.Destroy(); Object.DestroyImmediate(mod);
      }
      // ---- 2) no avatar do jogo, como o CorredorPipa toca
      var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/AvataresOffline/Jogador/Genies_Jogador.prefab");
      var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      var av = go.GetComponentsInChildren<Animator>().First(a => a.avatar != null && a.avatar.isHuman);
      sb.AppendLine($"avatar: {go.name} / {av.name} ({av.avatar.name}), malhas {go.GetComponentsInChildren<SkinnedMeshRenderer>().Length}");
      var graph = PlayableGraph.Create("med"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
      var p = AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(false); var saida = AnimationPlayableOutput.Create(graph, "c", av); saida.SetSourcePlayable(p);
      var handler = new HumanPoseHandler(av.avatar, av.transform); var hp = new HumanPose(); var hm = new HumanPose();
      var gC = Guinada(p, dur, graph, handler);
      handler.GetHumanPose(ref hm);   // a pose "do motor": o corpo onde a raiz está
      var raizY = go.transform.position.y;
      Transform O(HumanBodyBones b) => av.GetBoneTransform(b);
      // passo pelo pé apoiado (como CorredorPipa.Montar vai medir): pé direito apoiado entre as frações [0; 0,2] do ciclo
      float tA = 0f, tB = 0.2f * dur;
      Vector3 PeRel(float t) { Pose(p, graph, handler, ref hp, hm, gC, t); var d = O(HumanBodyBones.RightToes).position - O(HumanBodyBones.Hips).position; d.y = 0; return d; }
      var dA = PeRel(tA); var dB = PeRel(tB); float vPe = (dB - dA).magnitude / (tB - tA); float passo = vPe * dur;
      float hQ = O(HumanBodyBones.Hips).position.y - raizY;
      sb.AppendLine($"no avatar do jogo: pé apoiado anda {vPe:F3} m/s relativo ao quadril → passo do ciclo {passo:F3} m (Blender 2,300 m no rig de quadril {(float)j["quadril_repouso_z"]:F3} m); quadril deste avatar na corrida {hQ:F3} m");
      // pipa do jogo
      var kite = PipaVerse.Pipa.ConstruirMalha(Color.white); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kite, cena);
      var m = kite.transform; var caixa = CaixaArmacao(m); var ancU = new Vector3(caixa.center.x, caixa.min.y, caixa.center.z);   // 12/11: ponta da vareta, sem a rabiola na caixa
      var kv = new List<Vector3>(); foreach (var mf in kite.GetComponentsInChildren<MeshFilter>()) { var mm = m.worldToLocalMatrix * mf.transform.localToWorldMatrix; kv.AddRange(mf.sharedMesh.vertices.Select(v => mm.MultiplyPoint3x4(v))); }
      sb.AppendLine($"pipa do jogo: caixa {caixa.size.x:F3}×{caixa.size.y:F3}×{caixa.size.z:F3} m (Blender 0,521×0,620×0,051)");
      { var esc0 = m.lossyScale; int tot = kv.Count; kv = kv.Where(v => Vector3.Scale(v - ancU, esc0).magnitude > 0.06f).ToList(); sb.AppendLine($"pontos da pipa medidos: {kv.Count} de {tot} (fora a ponta presa nos dedos, 6 cm)"); }
      var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.gameObject.activeInHierarchy && s.sharedMesh != null).ToArray();
      var malha = new Mesh(); float folga = float.MaxValue; int fF = 0; float chaoApoio = 0, desl = 0, baixo = float.MaxValue; var linApoio = new StringBuilder();
      var fotos = new List<int>();
      Vector3? peIni = null; float tIni = 0;
      var quadrosMao = new List<(Vector3 p, Quaternion r)>(); var corpoV = new List<Vector3[]>(); var corpoN = new List<Vector3[]>();
      for (int f = 0; f < N; f++) {
        float t = f / fps; Pose(p, graph, handler, ref hp, hm, gC, t);
        PorNaMao(av, m, ancU, anc, cima, costas, maoB);
        var vs = new List<Vector3>(); var ns = new List<Vector3>();
        { quadrosMao.Add((m.position, m.rotation)); corpoV.Add(null); corpoN.Add(null); }
        foreach (var s in smrs) { s.BakeMesh(malha, false); var mw = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one); vs.AddRange(malha.vertices.Select(v => mw.MultiplyPoint3x4(v))); ns.AddRange(malha.normals.Select(v => mw.MultiplyVector(v).normalized)); }
        var kw = kv.Select(v => m.TransformPoint(v)).ToArray();
        float fo = Folga(kw, vs.ToArray(), ns.ToArray()); if (fo < folga) { folga = fo; fF = f; }
        { corpoV[corpoV.Count - 1] = vs.ToArray(); corpoN[corpoN.Count - 1] = ns.ToArray(); }
        float yb = vs.Min(v => v.y) - raizY; baixo = Mathf.Min(baixo, yb);
        // pé direito apoiado (quadros 88..22 do Blender): sola × chão e deslize com o corpo andando a vPe
        bool apoio = f >= 90 || f <= 20;
        if (apoio) {
          chaoApoio = Mathf.Max(chaoApoio, Mathf.Abs(yb));
          var pe = O(HumanBodyBones.RightToes).position - O(HumanBodyBones.Hips).position; pe.y = 0;
          float tt = f >= 90 ? t - dur : t;
          if (peIni == null) { peIni = pe; tIni = tt; }
          var frente = (O(HumanBodyBones.RightToes).position - O(HumanBodyBones.RightFoot).position); frente.y = 0; frente.Normalize();
          var esperado = peIni.Value - (dA - dB).normalized * 0f; // só a velocidade: o pé recua vPe·(t−t0)
          var rec = (pe - peIni.Value).magnitude - vPe * (tt - tIni); desl = Mathf.Max(desl, Mathf.Abs(rec));
        }
        if (f % 16 == 0) fotos.Add(f);
      }
      sb.AppendLine($"pipa × corpo com a pega do BLENDER (sem giro): menor folga {folga * 1000:F2} mm (q{fF})");
      // r18: com o JSON de hoje (o que o jogo usa), todos os quadros
      var Lj = PipaVerse.AjustesPerseguicao.Atual.ladrao;
      float[] F3(Vector3 v) => new[] { v.x, v.y, v.z };
      float folgaJ = float.MaxValue; int fJ = 0;
      for (int f = 0; f < N; f++) {
        Pose(p, graph, handler, ref hp, hm, gC, f / fps); PorNaMao(av, m, ancU, F3(Lj.maoPipaAncora), F3(Lj.maoPipaCima), F3(Lj.maoPipaCostas), Lj.maoPipaComp);
        var vs2 = new List<Vector3>(); var ns2 = new List<Vector3>();
        foreach (var s2 in smrs) { s2.BakeMesh(malha, false); var mw = Matrix4x4.TRS(s2.transform.position, s2.transform.rotation, Vector3.one); vs2.AddRange(malha.vertices.Select(v => mw.MultiplyPoint3x4(v))); ns2.AddRange(malha.normals.Select(v => mw.MultiplyVector(v).normalized)); }
        float fo2 = Folga(kv.Select(v => m.TransformPoint(v)).ToArray(), vs2.ToArray(), ns2.ToArray()); if (fo2 < folgaJ) { folgaJ = fo2; fJ = f; }
      }
      sb.AppendLine($"pipa × corpo com o JSON DE HOJE (cima {Lj.maoPipaCima}, costas {Lj.maoPipaCostas}): menor folga {folgaJ * 1000:F1} mm (q{fJ}) — a prova do Play (rodada 17) mediu −124,7 mm");
      // 12/11/2026 (coordenador): a pipa do jogo (1,1 m) passava pela cabeça na pega aprovada (pipa de 0,62 m no Blender). Procura o
      // MENOR giro da pipa em volta da ponta presa nos dedos que deixa a vela fora do corpo (≥ 5 mm) em todos os quadros (de 4 em 4).
      {
        var ancMundo = new List<Vector3>();
        for (int i = 0; i < quadrosMao.Count; i++) { m.SetPositionAndRotation(quadrosMao[i].p, quadrosMao[i].r); ancMundo.Add(m.TransformPoint(ancU)); }
        var cands = new List<(float ang, Quaternion q, string nome)>();
        foreach (int ax in new[] { 0, -10, 10, -20, 20, -30, 30, -40, 40, -50, 50, -60, 60, -75, 75, -90, 90 }) foreach (int ay in new[] { 0, -15, 15, -30, 30, -45, 45, -60, 60, -90, 90 }) foreach (int az in new[] { 0, -10, 10, -20, 20, -30, 30, -40, 40, -60, 60 }) {
          var q = Quaternion.Euler(ax, ay, az); cands.Add((Quaternion.Angle(Quaternion.identity, q), q, $"x{ax} y{ay} z{az}")); }
        bool achou = false; var kvA = kv.ToArray();
        foreach (var cnd in cands.OrderBy(c => c.ang)) {
          float pior = float.MaxValue;
          for (int i = 0; i < quadrosMao.Count && pior >= 0.005f; i += 2) {
            var r2 = quadrosMao[i].r * cnd.q; m.SetPositionAndRotation(quadrosMao[i].p, quadrosMao[i].r);
            var pos2 = ancMundo[i] - r2 * Vector3.Scale(ancU, m.lossyScale); m.SetPositionAndRotation(pos2, r2);
            pior = Mathf.Min(pior, Folga(kvA.Select(v => m.TransformPoint(v)).ToArray(), corpoV[i], corpoN[i]));
          }
          if (pior < 0.005f) continue;
          // conferência em TODOS os quadros
          for (int i = 1; i < quadrosMao.Count && pior >= 0.005f; i += 2) {
            var r2 = quadrosMao[i].r * cnd.q; m.SetPositionAndRotation(quadrosMao[i].p, quadrosMao[i].r);
            var pos2 = ancMundo[i] - r2 * Vector3.Scale(ancU, m.lossyScale); m.SetPositionAndRotation(pos2, r2);
            pior = Mathf.Min(pior, Folga(kvA.Select(v => m.TransformPoint(v)).ToArray(), corpoV[i], corpoN[i]));
          }
          if (pior < 0.005f) continue;
          sb.AppendLine($"GIRO DA PIPA NA MÃO escolhido (a partir da pega do Blender): {cnd.nome} ({cnd.ang:F0}°) → folga pipa × corpo {pior * 1000:F1} mm em TODOS os {quadrosMao.Count} quadros");
          // o mesmo giro em coordenadas do referencial da mão (para o maoPipaCima/maoPipaCostas do JSON)
          var o = av.GetBoneTransform(HumanBodyBones.RightHand); Pose(p, graph, handler, ref hp, hm, gC, 0f);
          var oo = av.GetBoneTransform(HumanBodyBones.RightHand).position; var mid = av.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position;
          var e1 = (mid - oo).normalized; var e2 = av.GetBoneTransform(HumanBodyBones.RightIndexProximal).position - av.GetBoneTransform(HumanBodyBones.RightLittleProximal).position;
          e2 = (e2 - e1 * Vector3.Dot(e2, e1)).normalized; var e3 = -Vector3.Cross(e1, e2);
          var up0 = (cima[0] * e1 + cima[1] * e2 + cima[2] * e3).normalized; var tr0 = (costas[0] * e1 + costas[1] * e2 + costas[2] * e3).normalized;
          var rN = Quaternion.LookRotation(tr0, up0) * cnd.q; var upN = rN * Vector3.up; var trN = rN * Vector3.forward;
          var nc = new Vector3(Vector3.Dot(upN, e1), Vector3.Dot(upN, e2), Vector3.Dot(upN, e3)); var nt = new Vector3(Vector3.Dot(trN, e1), Vector3.Dot(trN, e2), Vector3.Dot(trN, e3));
          sb.AppendLine($"NOVO maoPipaCima = [{nc.x:F6}, {nc.y:F6}, {nc.z:F6}]; NOVO maoPipaCostas = [{nt.x:F6}, {nt.y:F6}, {nt.z:F6}]");
          if (gravar) {
            var txt = File.ReadAllText(JSON); var ci = System.Globalization.CultureInfo.InvariantCulture; int trocas = 0;
            foreach (var (campo, v) in new[] { ("maoPipaCima", nc), ("maoPipaCostas", nt) }) {
              var rx = new System.Text.RegularExpressions.Regex("(\"" + campo + "\"\\s*:\\s*\\{\\s*\"x\"\\s*:\\s*)[-0-9.eE]+(\\s*,\\s*\"y\"\\s*:\\s*)[-0-9.eE]+(\\s*,\\s*\"z\"\\s*:\\s*)[-0-9.eE]+");
              if (rx.Matches(txt).Count != 1) continue;
              txt = rx.Replace(txt, mm2 => mm2.Groups[1].Value + v.x.ToString("0.000000", ci) + mm2.Groups[2].Value + v.y.ToString("0.000000", ci) + mm2.Groups[3].Value + v.z.ToString("0.000000", ci)); trocas++;
            }
            if (trocas == 2) { File.WriteAllText(JSON, txt); AssetDatabase.ImportAsset(JSON, ImportAssetOptions.ForceSynchronousImport); sb.AppendLine("T17_PIPA=OK gravado no perseguicao_pipa.json (maoPipaCima/maoPipaCostas)"); }
            else sb.AppendLine($"T17_PIPA=ERRO campos não achados 1 vez no json ({trocas} de 2) — nada gravado");
          } else sb.AppendLine("T17_PIPA=OK (medir) — nada gravado");
          achou = true; break;
        }
        if (!achou) sb.AppendLine("T17_PIPA=ERRO nenhum giro testado deixa a vela ≥ 5 mm fora do corpo em todos os quadros");
      }
      sb.AppendLine($"pé direito apoiado (q90..q20): malha mais baixa × chão pior {chaoApoio * 1000:F1} mm; deslize do pé com o passo medido: pior {desl * 1000:F1} mm; malha mais baixa no ciclo {baixo * 1000:F1} mm");
      // r18: sem as fotos (a prova do Play tira as fotos com a câmera do jogo)
      handler.Dispose(); graph.Destroy(); Object.DestroyImmediate(kite); Object.DestroyImmediate(malha); Object.DestroyImmediate(go);
    } finally { EditorSceneManager.ClosePreviewScene(cena); }
  }

  static Quaternion Rot0(Animator an) => an.transform.rotation;

  static void Pose(AnimationClipPlayable p, PlayableGraph g, HumanPoseHandler h, ref HumanPose hp, HumanPose motor, Quaternion gC, float t) {
    p.SetTime(t); g.Evaluate(0f); h.GetHumanPose(ref hp);
    var corpo = motor.bodyPosition; corpo.y = hp.bodyPosition.y; hp.bodyPosition = corpo; hp.bodyRotation = gC * hp.bodyRotation; h.SetHumanPose(ref hp);
  }

  /// <summary>A pipa na mão direita pelo referencial da mão (o mesmo cálculo do PerseguicaoPipas.PorNaMaoClipe).</summary>
  static void PorNaMao(Animator av, Transform m, Vector3 ancU, float[] anc, float[] cima, float[] costas, float maoB) {
    var o = av.GetBoneTransform(HumanBodyBones.RightHand).position; var mid = av.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position;
    var e1 = (mid - o).normalized; var e2 = av.GetBoneTransform(HumanBodyBones.RightIndexProximal).position - av.GetBoneTransform(HumanBodyBones.RightLittleProximal).position;
    e2 = (e2 - e1 * Vector3.Dot(e2, e1)).normalized; var e3 = -Vector3.Cross(e1, e2);   // o Unity é canhoto: o e1×e2 do Blender é −Cross
    float k = (mid - o).magnitude / Mathf.Max(1e-4f, maoB);
    var a = o + k * (anc[0] * e1 + anc[1] * e2 + anc[2] * e3);
    var up = (cima[0] * e1 + cima[1] * e2 + cima[2] * e3).normalized; var tr = (costas[0] * e1 + costas[1] * e2 + costas[2] * e3).normalized;
    var r = Quaternion.LookRotation(tr, up);
    m.SetPositionAndRotation(a - r * Vector3.Scale(ancU, m.lossyScale), r);
  }

  static float Folga(Vector3[] kw, Vector3[] vs, Vector3[] ns) {
    var bb = new Bounds(kw[0], Vector3.zero); foreach (var p in kw) bb.Encapsulate(p); bb.Expand(0.12f);
    const float C = 0.03f; var grade = new Dictionary<Vector3Int, List<int>>();
    for (int i = 0; i < vs.Length; i++) { if (!bb.Contains(vs[i])) continue; var c = Vector3Int.FloorToInt(vs[i] / C); if (!grade.TryGetValue(c, out var l)) grade[c] = l = new List<int>(); l.Add(i); }
    float menor = 0.06f;
    foreach (var p in kw) {
      var c = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; int bi = -1;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (var i in l) { float e = (vs[i] - p).sqrMagnitude; if (e < d2) { d2 = e; bi = i; } }
      if (bi < 0) continue;
      float d = Mathf.Sqrt(d2); menor = Mathf.Min(menor, Vector3.Dot(p - vs[bi], ns[bi]) >= 0 ? d : -d);
    }
    return menor;
  }

  static Bounds CaixaArmacao(Transform m) {
    bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; var n = mf.name.ToLowerInvariant(); if (!(n.StartsWith("vela") || n.StartsWith("vareta"))) continue;
      var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    }
    return tem ? b : CaixaLocal(m);
  }
  static Bounds CaixaLocal(Transform m) {
    bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    }
    return b;
  }

  static void Fotos(UnityEngine.SceneManagement.Scene cena, GameObject go, AnimationClipPlayable p, PlayableGraph g, HumanPoseHandler h, HumanPose hp, HumanPose hm, Quaternion gC,
                    Animator av, Transform m, Vector3 ancU, float[] anc, float[] cima, float[] costas, float maoB, List<int> quadros, float fps) {
    var luz = new GameObject("luz"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(luz, cena); var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.4f; luz.transform.rotation = Quaternion.Euler(40, 140, 0);
    var chao = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(chao, cena); chao.transform.rotation = Quaternion.Euler(90, 0, 0); chao.transform.localScale = Vector3.one * 8;
    var mc = new Material(Shader.Find("Universal Render Pipeline/Lit")); mc.color = new Color(0.45f, 0.45f, 0.42f); chao.GetComponent<Renderer>().sharedMaterial = mc;
    var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, cena);
    var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.7f, 0.78f); cam.fieldOfView = 28; cam.nearClipPlane = 0.02f;
    int W = 480, H = 640; var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt;
    foreach (var az in new[] { 90f, 35f, 180f }) {
      var folha = new Texture2D(W * quadros.Count, H, TextureFormat.RGB24, false);
      for (int a = 0; a < quadros.Count; a++) {
        Pose(p, g, h, ref hp, hm, gC, quadros[a] / fps); PorNaMao(av, m, ancU, anc, cima, costas, maoB);
        var c = new Vector3(0, 1.05f, 0); var dir = Quaternion.Euler(-6, az, 0) * Vector3.forward;
        cam.transform.position = c - dir * 5.2f; cam.transform.LookAt(c);
        cam.Render(); RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
        folha.SetPixels(W * a, 0, W, H, tx.GetPixels()); Object.DestroyImmediate(tx); RenderTexture.active = null;
      }
      File.WriteAllBytes(D + $"fotos/morador_correr_pipa_az{az:0}.png", folha.EncodeToPNG()); Object.DestroyImmediate(folha);
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(luz); Object.DestroyImmediate(chao); Object.DestroyImmediate(mc);
  }
}
