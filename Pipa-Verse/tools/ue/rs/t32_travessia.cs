// 29/10/2026 T32 — clipes de travessia com a coxa/pé direitos "uma volta a mais" no espaço de músculos (curva Right Upper Leg
// Front-Back começa em -3,67 = -330° com o jogador em pé; no fim volta a 0 girando a perna por trás e por cima da cabeça).
// Recalcula os músculos QUADRO A QUADRO a partir das rotações reais dos ossos do FBX aprovado (cópia temporária importada
// como Generic, mesmo avatar humano do FBX original), sem curva desenrolada. Nada da animação é refeito: mesma pose do FBX.
// ARG: "medir" (só relatório) | "aplicar" (grava as curvas do corpo nos .anim existentes, mesmo GUID). Fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "@ARG@";
  const string G = "Assets/PipaVerse/Animacoes/Genies/", R = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/", TMP = "Assets/PipaVerse/Temp_T32";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T32_escalar/travessia_" + "@ARG@" + ".txt";
  static readonly HumanBodyBones[] MED = { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
    HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.Head };

  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: abortado";
    bool aplicar = ARG == "aplicar";
    var sb = new StringBuilder($"T32 travessia {ARG} {System.DateTime.Now:HH:mm:ss}\n");
    if (!AssetDatabase.IsValidFolder(TMP)) AssetDatabase.CreateFolder("Assets/PipaVerse", "Temp_T32");
    var alvoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab");
    var alvo = (GameObject)Object.Instantiate(alvoPrefab); alvo.transform.position = new Vector3(0, -600, 0); alvo.hideFlags = HideFlags.DontSave;
    var anA = alvo.GetComponentInChildren<Animator>();
    try {
      foreach (var n in new[] { "travessia_045", "travessia_085", "travessia_135", "travessia_200" })
      {
        var src = G + "genies_" + n + ".fbx"; var tmp = TMP + "/g_" + n + ".fbx";
        AssetDatabase.DeleteAsset(tmp); AssetDatabase.CopyAsset(src, tmp);
        var mi = (ModelImporter)AssetImporter.GetAtPath(tmp);
        mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Off;
        mi.clipAnimations = mi.defaultClipAnimations; mi.SaveAndReimport();
        var gen = AssetDatabase.LoadAllAssetsAtPath(tmp).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        var avSrc = AssetDatabase.LoadAllAssetsAtPath(src).OfType<Avatar>().First();
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(tmp);
        var fonte = (GameObject)Object.Instantiate(modelo); fonte.transform.position = Vector3.zero; fonte.hideFlags = HideFlags.DontSave;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(R + n + ".anim");
        var hp = new HumanPoseHandler(avSrc, fonte.transform); var pose = new HumanPose();
        // ossos da fonte pelo mapa humano do avatar do FBX
        var mapa = avSrc.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
        Transform Osso(GameObject go, string nomeOsso) => go.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == nomeOsso);
        var tFonte = MED.Select(b => { var hn = HumanTrait.BoneName[(int)b]; return mapa.TryGetValue(hn, out var bn) ? Osso(fonte, bn) : null; }).ToArray();
        var tAlvo = MED.Select(b => anA.GetBoneTransform(b)).ToArray();
        int nq = Mathf.RoundToInt(clip.length * 30f) + 1;
        var mus = new float[nq][];
        var bind = AnimationUtility.GetCurveBindings(clip).Where(b => b.type == typeof(Animator)).ToDictionary(b => b.propertyName, b => b);
        var nomes = HumanTrait.MuscleName;
        for (int k = 0; k < nq; k++) { float t = Mathf.Min(k / 30f, clip.length); gen.SampleAnimation(fonte, t); hp.GetHumanPose(ref pose); mus[k] = (float[])pose.muscles.Clone(); }
        // músculos que mudam (corpo; dedos ficam como estão)
        var trocar = new List<int>();
        for (int i = 0; i < nomes.Length; i++)
        {
          var nm = nomes[i]; if (i >= 55 || !bind.ContainsKey(nm)) continue;
          var cv = AnimationUtility.GetEditorCurve(clip, bind[nm]); float dmax = 0; float tmax = 0;
          for (int k = 0; k < nq; k++) { float d = Mathf.Abs(cv.Evaluate(k / 30f) - mus[k][i]); if (d > dmax) { dmax = d; tmax = k / 30f; } }
          if (dmax > 0.02f) { trocar.Add(i); sb.AppendLine($"  {n} {nm}: dif máx {dmax:F2} em {tmax:F2}s (antigo {cv.Evaluate(tmax):F2} → novo {mus[Mathf.RoundToInt(tmax * 30)][i]:F2}); novo min {mus.Min(m => m[i]):F2} max {mus.Max(m => m[i]):F2}"); }
        }
        // clipe novo (cópia em memória) para medir antes de gravar
        var novo = Object.Instantiate(clip);
        foreach (var i in trocar)
        {
          // valor principal do músculo em cada quadro (o mesmo ramo do idle/andar: início e fim sem "volta a mais"). Onde o
          // ramo troca (salto > 1 entre quadros, mesma pose dos dois lados), o meio do segmento segue a curva antiga (contínua)
          // trazida para cada ramo, e a troca acontece num instante (0,5 ms) — a perna não gira no meio.
          var antiga = AnimationUtility.GetEditorCurve(clip, bind[nomes[i]]);
          var kl = new List<Keyframe>(); int degraus = 0;
          for (int k = 0; k < nq; k++)
          {
            float tk = Mathf.Min(k / 30f, clip.length); kl.Add(new Keyframe(tk, mus[k][i]));
            if (k + 1 < nq && Mathf.Abs(mus[k + 1][i] - mus[k][i]) > 1f)
            {
              float tk1 = Mathf.Min((k + 1) / 30f, clip.length), tm = 0.5f * (tk + tk1);
              float dk = antiga.Evaluate(tk) - mus[k][i], dk1 = antiga.Evaluate(tk1) - mus[k + 1][i];
              kl.Add(new Keyframe(tm - 0.0005f, antiga.Evaluate(tm - 0.0005f) - dk)); kl.Add(new Keyframe(tm, antiga.Evaluate(tm) - dk1)); degraus++;
            }
          }
          var c = new AnimationCurve(kl.ToArray());
          for (int k = 0; k < c.length; k++) { AnimationUtility.SetKeyLeftTangentMode(c, k, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, k, AnimationUtility.TangentMode.Linear); }
          sb.AppendLine($"    {nomes[i]}: {degraus} troca(s) de ramo (degrau)");
          AnimationUtility.SetEditorCurve(novo, bind[nomes[i]], c);
        }
        // medida: direção dos segmentos (coxa, canela, pé) relativa ao quadril — fonte (FBX) × clipe novo × clipe antigo no esqueleto do jogo
        float[] Med(AnimationClip ac, out float giroMax, out string pior)
        {
          var res = new float[2]; giroMax = 0; pior = ""; Vector3 coxaAnt = Vector3.zero;
          for (int k = 0; k < nq; k++)
          {
            float t = Mathf.Min(k / 30f, clip.length);
            gen.SampleAnimation(fonte, t); ac.SampleAnimation(alvo, t);
            for (int s = 0; s < 2; s++)
            {
              int o = s == 0 ? 1 : 5;
              for (int seg = 0; seg < 3; seg++)
              {
                var df = Quaternion.Inverse(tFonte[0].rotation) * (tFonte[o + seg + 1].position - tFonte[o + seg].position);
                var da = Quaternion.Inverse(tAlvo[0].rotation) * (tAlvo[o + seg + 1].position - tAlvo[o + seg].position);
                float ang = Vector3.Angle(df, da); if (ang > res[0]) { res[0] = ang; pior = $"{(s == 0 ? "E" : "D")} seg{seg} t={t:F2}"; }
              }
            }
            var coxa = Quaternion.Inverse(alvo.transform.rotation) * (tAlvo[6].position - tAlvo[5].position);
            if (k > 0) giroMax = Mathf.Max(giroMax, Vector3.Angle(coxa, coxaAnt));
            coxaAnt = coxa;
          }
          return res;
        }
        // as rotações dos ossos-referência (quadril) diferem entre os esqueletos; compara no referencial do corpo (raiz) em vez disso
        // medida no esqueleto do jogo, mesmo esqueleto dos dois lados: "ideal" = pose do FBX aprovado passada ao esqueleto
        // do jogo pelo avatar (SetHumanPose com os músculos exatos do quadro); "clipe" = curvas do .anim avaliadas no instante
        // (o que o Animator toca). Posição de cada junta relativa ao quadril (cm) e giro máx. da coxa D por quadro.
        var ideal = (GameObject)Object.Instantiate(alvoPrefab); ideal.transform.position = new Vector3(0, -600, 0); ideal.hideFlags = HideFlags.DontSave;
        var anI = ideal.GetComponentInChildren<Animator>();
        var hpA = new HumanPoseHandler(anA.avatar, anA.transform); var hpI = new HumanPoseHandler(anI.avatar, anI.transform);
        var tIdeal = MED.Select(b => anI.GetBoneTransform(b)).ToArray();
        float meio = 0; string ondeMeio = "";
        float Comp(AnimationClip ac, out float giroMax, out string onde)
        {
          meio = 0; ondeMeio = ""; float pior = 0; giroMax = 0; onde = ""; Vector3 coxaAnt = Vector3.zero;
          var cvs = new AnimationCurve[nomes.Length];
          for (int i = 0; i < nomes.Length; i++) if (bind.TryGetValue(nomes[i], out var bb)) cvs[i] = AnimationUtility.GetEditorCurve(ac, bb);
          var pc = new HumanPose(); var pi = new HumanPose();
          for (int k = 0; k < nq; k++)
          {
            float t = Mathf.Min(k / 30f, clip.length);
            pi.bodyPosition = new Vector3(0, 1, 0); pi.bodyRotation = Quaternion.identity; pi.muscles = mus[k];
            var m = (float[])mus[k].Clone(); for (int i = 0; i < m.Length; i++) if (cvs[i] != null) m[i] = cvs[i].Evaluate(t);
            pc.bodyPosition = pi.bodyPosition; pc.bodyRotation = pi.bodyRotation; pc.muscles = m;
            hpI.SetHumanPose(ref pi); hpA.SetHumanPose(ref pc);
            for (int b = 1; b < MED.Length; b++)
            {
              if (tIdeal[b] == null || tAlvo[b] == null) continue;
              var d = ((tIdeal[b].position - tIdeal[0].position) - (tAlvo[b].position - tAlvo[0].position)).magnitude;
              if (d > pior) { pior = d; onde = $"{MED[b]} t={t:F2}"; }
            }
            if (k + 1 < nq)
            {
              var j0 = tIdeal.Select((x, b) => x != null ? x.position - tIdeal[0].position : Vector3.zero).ToArray();
              pi.muscles = mus[k + 1]; hpI.SetHumanPose(ref pi);
              var jm = tIdeal.Select((x, b) => x != null ? (j0[b] + (x.position - tIdeal[0].position)) * 0.5f : Vector3.zero).ToArray();
              float th = Mathf.Min((k + 0.5f) / 30f, clip.length); var mh = (float[])mus[k].Clone();
              for (int i = 0; i < mh.Length; i++) mh[i] = cvs[i] != null ? cvs[i].Evaluate(th) : 0.5f * (mus[k][i] + mus[k + 1][i]);
              pc.muscles = mh; hpA.SetHumanPose(ref pc);
              for (int b = 1; b < MED.Length; b++) { if (tAlvo[b] == null) continue; var d = (jm[b] - (tAlvo[b].position - tAlvo[0].position)).magnitude; if (d > meio) { meio = d; ondeMeio = $"{MED[b]} t={th:F3}"; } }
              hpA.SetHumanPose(ref pc);
              pc.muscles = m; hpA.SetHumanPose(ref pc);
            }
            var coxa = tAlvo[6].position - tAlvo[5].position;
            if (k > 0) giroMax = Mathf.Max(giroMax, Vector3.Angle(coxa, coxaAnt));
            coxaAnt = coxa;
          }
          return pior;
        }
        float aV = Comp(clip, out float gV, out string oV); float mV = meio; string omV = ondeMeio;
        float aN = Comp(novo, out float gN, out string oN); float mN = meio; string omN = ondeMeio;
        sb.AppendLine($"{n}: {trocar.Count} curvas | ANTIGO: nos quadros {aV * 100:F2} cm, entre quadros {mV * 100:F1} cm ({omV}) | NOVO: nos quadros {aN * 100:F2} cm ({oN}), entre quadros {mN * 100:F1} cm ({omN})");
        foreach (var i in trocar) { var cv0 = AnimationUtility.GetEditorCurve(clip, bind[nomes[i]]); var cv1 = AnimationUtility.GetEditorCurve(novo, bind[nomes[i]]);
          float s0 = 0, s1 = 0; for (int k = 1; k < nq; k++) { s0 = Mathf.Max(s0, Mathf.Abs(cv0.Evaluate(k / 30f) - cv0.Evaluate((k - 1) / 30f))); s1 = Mathf.Max(s1, Mathf.Abs(cv1.Evaluate(k / 30f) - cv1.Evaluate((k - 1) / 30f))); }
          sb.AppendLine($"    {nomes[i]}: início/fim ANTIGO {cv0.Evaluate(0):F2}/{cv0.Evaluate(clip.length):F2} salto máx/quadro {s0:F2} | NOVO {cv1.Evaluate(0):F2}/{cv1.Evaluate(clip.length):F2} salto {s1:F2}"); }
        if (aplicar && trocar.Count > 0)
        {
          foreach (var i in trocar) AnimationUtility.SetEditorCurve(clip, bind[nomes[i]], AnimationUtility.GetEditorCurve(novo, bind[nomes[i]]));
          EditorUtility.SetDirty(clip); sb.AppendLine($"  GRAVADO {R}{n}.anim");
        }
        hp.Dispose(); hpA.Dispose(); hpI.Dispose(); Object.DestroyImmediate(ideal); Object.DestroyImmediate(fonte); Object.DestroyImmediate(novo);
      }
    } finally {
      Object.DestroyImmediate(alvo);
      AssetDatabase.SaveAssets();
      AssetDatabase.DeleteAsset(TMP);
    }
    System.IO.File.WriteAllText(LOG, sb.ToString());
    return sb.ToString().Replace("\"", "'").Replace("\n", " | ");
  }
}
