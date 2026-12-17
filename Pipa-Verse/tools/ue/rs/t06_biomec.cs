// 25/11/2026 (P04, ordem do coordenador 19:25): a classe Biomecanica (tools/animacao/biomecanica.py) portada para o Unity, TODAS as juntas que ela
// exige (coluna, pescoço, quadril flex/abd/rot, joelho flex/hiperext/rot, tornozelo, ombro flex/abd, cotovelo flex/hiperext, punho, punho_lat),
// mesma geometria (direções dos segmentos comparadas ao REPOUSO do Avatar, descontando o repouso), mesmos LIMITES e folga 0,5°.
// @ARG@ = "jogador <tag>"  : no avatar VISÍVEL do jogador, todos os quadros (30/s) de andar_jogador, correr, pipa_parado, puxar_linha e andar;
//                            grava também se Jogador.TemAndarNovo é verdadeiro (Jogador.cs:766 troca "andar" por "andar_jogador").
//         "npcs <tag> <seg> <nome1|nome2|...>" : ao vivo, todo quadro, nos Personagens pedidos (avatar visível, pose real depois de todos os ajustes).
// Grava medidas/biomecanica_<tag>.txt (quadros, medidas, fora por junta).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "girar t06_girar 50";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/provas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static readonly Dictionary<string, Vector2> LIM = new Dictionary<string, Vector2> {
    {"quadril_flex", new Vector2(-20,125)}, {"quadril_abd", new Vector2(-25,60)}, {"quadril_rot", new Vector2(-60,60)}, {"joelho_flex", new Vector2(0,140)},
    {"joelho_hiperext", new Vector2(0,5)}, {"joelho_rot", new Vector2(-45,45)}, {"tornozelo", new Vector2(-20,35)}, {"coluna_flex", new Vector2(-30,60)},
    {"coluna_lat", new Vector2(-30,30)}, {"coluna_rot", new Vector2(-45,45)}, {"pescoco_flex", new Vector2(-90,50)}, {"pescoco_lat", new Vector2(-40,40)},
    {"pescoco_rot", new Vector2(-70,70)}, {"ombro_flex", new Vector2(-55,180)}, {"ombro_abd", new Vector2(-30,180)}, {"cotovelo_flex", new Vector2(0,145)},
    {"cotovelo_hiperext", new Vector2(0,5)}, {"punho", new Vector2(-80,80)}, {"punho_lat", new Vector2(-30,30)} };
  class Bio {
    public Animator an; Transform raiz; Dictionary<HumanBodyBones, Vector3> P0 = new Dictionary<HumanBodyBones, Vector3>(); Dictionary<HumanBodyBones, Quaternion> R0 = new Dictionary<HumanBodyBones, Quaternion>();
    Vector3 f0, r0, u0; Dictionary<string, float> rest; bool repouso;
    static readonly HumanBodyBones[] OS = { HumanBodyBones.Hips, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.UpperChest,
      HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
      HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
      HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal };
    public bool ok;
    public Bio(Animator a) {
      an = a; raiz = a.transform; if (a.avatar == null || !a.avatar.isHuman) return;
      var sk = new Dictionary<string, SkeletonBone>(); foreach (var b in a.avatar.humanDescription.skeleton) sk[b.name] = b;
      foreach (var hb in OS) { var t = a.GetBoneTransform(hb); if (t == null) continue; var c = new List<Transform>(); for (var x = t; x != null && x != raiz; x = x.parent) c.Add(x);
        var m = Matrix4x4.identity; for (int i = c.Count - 1; i >= 0; i--) { var x = c[i]; m = sk.TryGetValue(x.name, out var sb) ? m * Matrix4x4.TRS(sb.position, sb.rotation, sb.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
        P0[hb] = m.GetColumn(3); R0[hb] = m.rotation; }
      foreach (var hb in new[] { HumanBodyBones.Hips, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
        if (!P0.ContainsKey(hb)) return;
      u0 = (P0[HumanBodyBones.Neck] - P0[HumanBodyBones.Hips]).normalized; r0 = P0[HumanBodyBones.RightUpperLeg] - P0[HumanBodyBones.LeftUpperLeg]; r0 = (r0 - u0 * Vector3.Dot(r0, u0)).normalized;
      f0 = Vector3.Cross(r0, u0).normalized; if (Vector3.Dot(P0[HumanBodyBones.RightToes] - P0[HumanBodyBones.RightFoot], f0) < 0) { f0 = -f0; r0 = -r0; }
      repouso = true; rest = Bruto(); repouso = false; ok = true;
    }
    HumanBodyBones Peito => P0.ContainsKey(HumanBodyBones.UpperChest) ? HumanBodyBones.UpperChest : HumanBodyBones.Chest;
    Vector3 H(HumanBodyBones b) { if (repouso) return P0[b]; return raiz.InverseTransformPoint(an.GetBoneTransform(b).position); }
    Quaternion R(HumanBodyBones b) { if (repouso) return R0[b]; return Quaternion.Inverse(raiz.rotation) * an.GetBoneTransform(b).rotation; }
    void Frame(HumanBodyBones b, out Vector3 f, out Vector3 r, out Vector3 u) { var D = R(b) * Quaternion.Inverse(R0[b]); f = (D * f0).normalized; r = (D * r0).normalized; u = (D * u0).normalized; }
    static Vector3 Dd(Vector3 a, Vector3 b) => (b - a).normalized;
    static float Signed(Vector3 a, Vector3 b, Vector3 e) { a -= e * Vector3.Dot(a, e); b -= e * Vector3.Dot(b, e); if (a.magnitude < 1e-6f || b.magnitude < 1e-6f) return 0f; a.Normalize(); b.Normalize(); return Mathf.Atan2(Vector3.Dot(Vector3.Cross(a, b), e), Vector3.Dot(a, b)) * Mathf.Rad2Deg; }
    static float Asin(float x) => Mathf.Asin(Mathf.Clamp(x, -1f, 1f)) * Mathf.Rad2Deg;
    Dictionary<string, float> Bruto() {
      var m = new Dictionary<string, float>();
      Frame(HumanBodyBones.Hips, out var fp, out var rp, out var upp); Frame(Peito, out var fc, out var rc, out var upc); Frame(HumanBodyBones.Head, out var fh, out var rh, out var uph);
      m["coluna_flex"] = Mathf.Atan2(Vector3.Dot(upc, fp), Vector3.Dot(upc, upp)) * Mathf.Rad2Deg; m["coluna_lat"] = Asin(Vector3.Dot(upc, rp)); m["coluna_rot"] = Signed(rp, rc, upp);
      m["pescoco_flex"] = Mathf.Atan2(Vector3.Dot(uph, fc), Vector3.Dot(uph, upc)) * Mathf.Rad2Deg; m["pescoco_lat"] = Asin(Vector3.Dot(uph, rc)); m["pescoco_rot"] = Signed(rc, rh, upc);
      for (int k = 0; k < 2; k++) {
        bool dir = k == 0; string l = dir ? "Right" : "Left"; var o = dir ? rp : -rp;
        var UL = dir ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg; var LL = dir ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg; var FT = dir ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot; var TO = dir ? HumanBodyBones.RightToes : HumanBodyBones.LeftToes;
        var t = Dd(H(UL), H(LL)); float hf = Mathf.Atan2(Vector3.Dot(t, fp), -Vector3.Dot(t, upp));
        m[l + "_quadril_flex"] = hf * Mathf.Rad2Deg; m[l + "_quadril_abd"] = Asin(Vector3.Dot(t, o));
        var s = Dd(H(LL), H(FT)); var f = Dd(H(FT), H(TO)); float ang = Vector3.Angle(t, s);
        var n = ang > 15 ? Vector3.Cross(t, s) : Vector3.Cross(t, f); if (n.magnitude < 1e-6f) n = o; n.Normalize(); if (Vector3.Dot(n, o) < 0) n = -n;
        m[l + "_quadril_rot"] = Signed(o, n, t) * (dir ? 1 : -1);
        var ft = fp * Mathf.Cos(hf) + upp * Mathf.Sin(hf); ft = (ft - t * Vector3.Dot(ft, t)).normalized; var dob = s - t * Vector3.Dot(t, s);
        if (dob.magnitude > 1e-6f) { dob.Normalize(); float pf = Vector3.Dot(dob, ft); m[l + "_joelho_flex"] = pf <= 0.25f ? ang : 0f; m[l + "_joelho_hiperext"] = pf > 0.25f ? ang : 0f; } else { m[l + "_joelho_flex"] = 0f; m[l + "_joelho_hiperext"] = 0f; }
        m[l + "_joelho_rot"] = Asin(Vector3.Dot(f, n)) * (dir ? 1 : -1);
        m[l + "_tornozelo"] = Vector3.Angle(s, f);
        var oc = dir ? rc : -rc; var UA = dir ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm; var LA = dir ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm; var HD = dir ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand; var MD = dir ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal;
        var a = Dd(H(UA), H(LA)); m[l + "_ombro_flex"] = Mathf.Atan2(Vector3.Dot(a, fc), -Vector3.Dot(a, upc)) * Mathf.Rad2Deg; m[l + "_ombro_abd"] = Asin(Vector3.Dot(a, oc));
        var fr = Dd(H(LA), H(HD)); ang = Vector3.Angle(a, fr); var dob2 = fr - a * Vector3.Dot(a, fr); m[l + "_cotovelo_flex"] = ang; m[l + "_cotovelo_hiperext"] = 0f;
        if (dob2.magnitude > 1e-6f && ang > 8) { dob2.Normalize(); if (Vector3.Dot(dob2, fc) < -0.6f && m[l + "_ombro_flex"] < 100 && m[l + "_ombro_abd"] < 60) m[l + "_cotovelo_hiperext"] = ang; }
        if (P0.ContainsKey(MD) && an.GetBoneTransform(MD) != null) { Frame(LA, out var ffa, out var rfa, out _); var hd = Dd(H(HD), H(MD)); ang = Vector3.Angle(fr, hd); var dob3 = hd - fr * Vector3.Dot(fr, hd);
          if (dob3.magnitude > 1e-6f) { dob3.Normalize(); m[l + "_punho"] = ang * Vector3.Dot(dob3, ffa); m[l + "_punho_lat"] = ang * Vector3.Dot(dob3, rfa) * (dir ? 1 : -1); } else { m[l + "_punho"] = 0f; m[l + "_punho_lat"] = 0f; } }
      }
      return m;
    }
    public Dictionary<string, float> Medir() {
      var b = Bruto(); var m = new Dictionary<string, float>();
      foreach (var kv in b) { var k = kv.Key; var v = kv.Value; var bs = k.StartsWith("Right_") || k.StartsWith("Left_") ? k.Substring(k.IndexOf('_') + 1) : k; float r = rest.TryGetValue(k, out var rr) ? rr : 0f;
        if (bs == "tornozelo") m[k] = -(v - r); else if (bs == "punho" || bs == "punho_lat" || bs == "coluna_flex" || bs == "coluna_lat" || bs == "pescoco_flex" || bs == "pescoco_lat" || bs == "joelho_rot") m[k] = v - r;
        else if (bs == "joelho_flex" || bs == "cotovelo_flex") m[k] = Mathf.Max(0f, v - r); else m[k] = v; }
      return m;
    }
  }
  static void Conta(Dictionary<string, float> m, string grupo, Dictionary<string, List<float>> fora, ref int medidas) {
    foreach (var kv in m) { var bs = kv.Key.StartsWith("Right_") || kv.Key.StartsWith("Left_") ? kv.Key.Substring(kv.Key.IndexOf('_') + 1) : kv.Key; if (!LIM.TryGetValue(bs, out var L)) continue; medidas++;
      if (kv.Value < L.x - 0.5f || kv.Value > L.y + 0.5f) { var key = grupo + " " + kv.Key; if (!fora.TryGetValue(key, out var lst)) fora[key] = lst = new List<float>(); lst.Add(kv.Value); } }
  }
  static string Resumo(string titulo, int quadros, int medidas, Dictionary<string, List<float>> fora) {
    var sb = new System.Text.StringBuilder(titulo + "\n" + $"quadros: {quadros}; medidas junta×quadro: {medidas}; fora: {fora.Values.Sum(x => x.Count)}\n");
    foreach (var kv in fora.OrderBy(x => x.Key)) { var bs = kv.Key.Split(' ').Last(); bs = bs.Substring(bs.IndexOf('_') + 1); LIM.TryGetValue(bs, out var L); sb.Append($"  FORA {kv.Key}: {kv.Value.Count} quadros, {kv.Value.Min():+0.0;-0.0}…{kv.Value.Max():+0.0;-0.0}° (limite {L.x:0}…{L.y:0})\n"); }
    return sb.ToString();
  }
  // ---- ao vivo
  static List<(string nome, Bio bio)> vivos; static Dictionary<string, List<float>> foraV; static int medV, quadV, ultimo; static double t0, dur; static string tagV, id; static bool soGirar;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' ');
    if (a[0] == "jogador") {
      var j = PipaVerse.Jogador.Atual; var avj = j != null ? j.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true) : null; if (avj == null) avj = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
      var an = avj != null ? avj.AnimatorVisivel : null; if (an == null) return "sem o avatar visível do jogador";
      var pTem = typeof(PipaVerse.Jogador).GetProperty("TemAndarNovo", BindingFlags.NonPublic | BindingFlags.Static); object tem = pTem != null ? pTem.GetValue(null) : "?";
      var bio = new Bio(an); if (!bio.ok) return "esqueleto incompleto";
      var fora = new Dictionary<string, List<float>>(); int med = 0, quad = 0;
      foreach (var nome in new[] { "andar_jogador", "correr", "pipa_parado", "puxar_linha", "andar" }) {
        var clip = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + nome); if (clip == null) continue;
        for (float t = 0f; t <= clip.length + 1e-4f; t += 1f / 30f) { clip.SampleAnimation(an.gameObject, t); quad++; Conta(bio.Medir(), nome, fora, ref med); } }
      var txt = Resumo($"Biomecanica COMPLETA (porta de tools/animacao/biomecanica.py, folga 0,5) — JOGADOR, avatar visível, clipes amostrados a 30/s. Jogador.TemAndarNovo = {tem}; clipe tocando agora: {(j != null && j.personagem != null ? j.personagem.Animacao : "-")}", quad, med, fora);
      System.IO.File.WriteAllText(PASTA + "biomecanica_" + a[1] + ".txt", txt); return txt.Length > 1500 ? txt.Substring(0, 1500) : txt;
    }
    if (a[0] == "girar") {   // 06/12 item 2: avatar visível do JOGADOR ao vivo; só conta quadros com a pose pose_i14_girar ativa
      tagV = a[1]; dur = double.Parse(a[2], CI); vivos = new List<(string, Bio)>();
      var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var avj = (PipaVerse.Avatares.AvatarJogador)jg.GetType().GetField("avatarJogador", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(jg);   // o do jogador, não o da criação
      var an = avj != null ? avj.AnimatorVisivel : null; if (an == null) return "sem o avatar visível do jogador";
      var bio = new Bio(an); if (!bio.ok) return "esqueleto incompleto"; vivos.Add(("jogador " + an.name + " @ " + an.transform.position.ToString("F1"), bio)); soGirar = true;
      foraV = new Dictionary<string, List<float>>(); medV = 0; quadV = 0; t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_bio", id);
      EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"biomecanica ao vivo do jogador (só pose de girar) por {dur:F0} s";
    }
    if (a[0] == "npcs") {
      tagV = a[1]; dur = double.Parse(a[2], CI); var nomes = string.Join(" ", a.Skip(3)).Split('|'); vivos = new List<(string, Bio)>();
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p != null && nomes.Any(n => n.Length > 0 && p.name.Contains(n))).Take(8)) {
        var mor = p.GetComponentInParent<PipaVerse.Morador>(); var pes = mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
        var f = pes != null ? pes.GetType().GetField("anim", BindingFlags.NonPublic | BindingFlags.Instance) : null; var an = (f != null ? f.GetValue(pes) as Animator : null) ?? p.Animator;
        if (an == null || !an.isHuman) continue; var bio = new Bio(an); if (bio.ok) vivos.Add((p.name, bio)); }
      foraV = new Dictionary<string, List<float>>(); medV = 0; quadV = 0; t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_bio", id);
      EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"biomecanica ao vivo {tagV}: {vivos.Count} ({string.Join(", ", vivos.Select(x => x.nome))}) por {dur:F0} s";
    }
    return "modo desconhecido";
  }
  static void Tick() {
    if (SessionState.GetString("p04_bio", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (soGirar && (PipaVerse.Jogador.Atual == null || PipaVerse.Jogador.Atual.PoseClipe != "pose_i14_girar")) { if (EditorApplication.timeSinceStartup - t0 < dur) return; }
    else foreach (var v in vivos) { if (v.bio.an == null) continue; quadV++; Conta(v.bio.Medir(), v.nome, foraV, ref medV); }
    if (EditorApplication.timeSinceStartup - t0 < dur) return;
    EditorApplication.update -= Tick;
    System.IO.File.WriteAllText(PASTA + "biomecanica_" + tagV + ".txt", Resumo($"Biomecanica COMPLETA ao vivo (pose real, todos os ajustes) — {string.Join(", ", vivos.Select(x => x.nome))}", quadV, medV, foraV));
  }
}
