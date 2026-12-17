// 04/12/2026 (ep. 6, prioridade: pé congelado com o corpo andando — Morador 92 q36014–q36023, Morador 36, Empinador_Caio): SÓ NO PLAY, só
// leitura. Por 75 s, todo Personagem a até 200 m com malha ligada: a cada quadro lê o pé esquerdo (referencial da raiz) DEPOIS dos Update
// (yield null: o LodPersonagens.Update já fez o Evaluate manual; o grafo GameTime ainda não) e no FIM do quadro (depois de todos os LateUpdate),
// mais o tempo do clipe e a raiz. Congelado = ≥ 6 quadros seguidos com o tempo do clipe mudando, raiz andando (> 5 cm no trecho) e o pé
// no fim do quadro parado (< 1 mm). No 1º congelamento de cada um grava: alvo da saída do grafo x Animator do LOD x p.Animator, enabled,
// avatar.isValid, hasBoundPlayables, modo/tocando do grafo, pé DEPOIS DO UPDATE x FIM (quem escreve depois), comportamentos de pose
// ligados/desligados (EspelhoHumanoide, AndarGenies, PoseCalculadaGenies, PesNoChaoNpc, SolaDepoisDeTudo, LimitePernasNpc…), e de onde vem
// a malha (SkinnedMeshRenderer.rootBone/bones[0]: é o esqueleto do p.Animator?). Grava congela_causa.txt.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables; using UnityEngine.Animations;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "75 s → congela_causa.txt"; }
  static object F(object o, string n) { var f = o?.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance); return f?.GetValue(o); }
  class S { public PipaVerse.Personagem p; public Transform L; public List<(int f, float t, Vector3 meio, Vector3 fim, Vector3 raiz, string c)> h = new List<(int, float, Vector3, Vector3, Vector3, string)>(); public bool feito; public Vector3 meio; }
  static string Rel(PipaVerse.Personagem p, IList lista) {
    var sb = new StringBuilder(); var g = (PlayableGraph)F(p, "graph"); var an = p.Animator;
    Animator alvo = null; if (g.IsValid()) for (int i = 0; i < g.GetOutputCount(); i++) { var o = g.GetOutput(i); if (o.IsOutputOfType<AnimationPlayableOutput>()) { alvo = ((AnimationPlayableOutput)o).GetTarget(); sb.Append($" saída{i}: alvo={(alvo != null ? alvo.name + "#" + alvo.GetInstanceID() : "null")} peso={o.GetWeight()}"); } }
    Animator lodA = null; string lodS = "fora da lista"; if (lista != null) foreach (var it in lista) if (F(it, "p") as PipaVerse.Personagem == p) { lodA = F(it, "a") as Animator; lodS = $"cada{F(it, "cada")} meu{F(it, "meu")} acc{F(it, "acc"):0.000} maxDt{F(it, "maxDt"):0.000} clipeLod={F(it, "clipe")}"; }
    sb.Append($"\n   p.Animator={(an != null ? an.name + "#" + an.GetInstanceID() : "null")} LOD.a={(lodA != null ? lodA.name + "#" + lodA.GetInstanceID() : "null")} alvo==p.Animator {alvo == an} LOD.a==p.Animator {lodA == an} | LOD {lodS}");
    if (an != null) sb.Append($"\n   animator.enabled={an.enabled} ativo={an.gameObject.activeInHierarchy} avatar={(an.avatar != null ? an.avatar.name : "null")} avatar.isValid={(an.avatar != null && an.avatar.isValid)} isHuman={an.isHuman} hasBoundPlayables={an.hasBoundPlayables} cull={an.cullingMode} speed={an.speed} rootMotion={an.applyRootMotion} updateMode={an.updateMode} animadores filhos={p.GetComponentsInChildren<Animator>(true).Length}");
    sb.Append($"\n   grafo válido={g.IsValid()} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} tocando={(g.IsValid() && g.IsPlaying())} Personagem.enabled={p.enabled} clip={p.ClipeReal}({p.Animacao}) t={p.Tempo:0.000}");
    var comps = p.GetComponentsInChildren<Behaviour>(true).Where(b => b != null && !(b is Animator) && System.Array.IndexOf(new[] { "EspelhoHumanoide", "AndarGenies", "PoseCalculadaGenies", "PesNoChaoNpc", "SolaDepoisDeTudo", "LimitePernasNpc", "ObjetosNoVisual", "SemPenetracao", "EmpinarComoJogador", "AvatarJogador", "OlharNpc", "GestosNpc", "TocadorPES" }, b.GetType().Name) >= 0 || b.GetType().GetInterfaces().Any(i => i.Name.Contains("Ajuste")));
    sb.Append("\n   comps de pose: " + string.Join(", ", comps.Select(b => $"{b.GetType().Name}@{b.gameObject.name}{(b.enabled && b.gameObject.activeInHierarchy ? "" : "(off)")}")));
    // 04/12/2026: hipótese do congelamento — PoseCalculadaGenies.Update (ordem 20000) devolve aos ossos o snapshot do quadro anterior DEPOIS do
    // Evaluate manual do LodPersonagens.Update (ordem 0); com uma fonte de pose ativa e pernas com peso 0 (GestosNpc.PosePesoPernas = 0,
    // EmpinarComoJogador com PernasNaGuarda) o LateUpdate recaptura o snapshot velho e as pernas ficam congeladas
    foreach (var pc in p.GetComponentsInChildren<PipaVerse.PoseCalculadaGenies>(true)) { var fonte = F(pc, "jogador") as PipaVerse.IFontePose; var pern = fonte as PipaVerse.IFontePosePernas;
      sb.Append($" | PoseCalculadaGenies@{pc.gameObject.name} on={pc.isActiveAndEnabled} temSnapshot={F(pc, "temSnapshot")} fonte={(fonte != null ? fonte.GetType().Name : "null")} PoseAtiva={(fonte != null && fonte.PoseAtiva)} clipe={fonte?.PoseClipe} peso={(fonte != null ? fonte.PosePeso : 0):0.00} pernas={(pern != null ? pern.PosePesoPernas.ToString("0.00") : "1 (sem IFontePosePernas)")}"); }
    var smr = p.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).Take(3);
    foreach (var r in smr) { var b0 = r.rootBone != null ? r.rootBone : (r.bones.Length > 0 ? r.bones[0] : null); bool doAnim = b0 != null && an != null && b0.IsChildOf(an.transform); sb.Append($"\n   malha {r.name}: rootBone={(b0 != null ? b0.name : "-")} no esqueleto do p.Animator={doAnim} pé da malha={(r.bones.FirstOrDefault(x => x != null && x.name.ToLower().Contains("leftfoot")) is Transform lf ? (lf == p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot) ? "o mesmo osso" : "OUTRO osso " + lf.GetInstanceID()) : "-")}"); }
    return sb.ToString(); }
  static IEnumerator L() {
    var cam = Camera.main; var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); var lista = F(lod, "anims") as IList; var jog = PipaVerse.Jogador.Atual;
    var ss = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && p.Animator != null && p.Animator.isHuman && (jog == null || p.gameObject != jog.gameObject) && (p.transform.position - cam.transform.position).magnitude < 200f && p.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy))
      .Select(p => new S { p = p, L = p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot) }).Where(s => s.L != null).ToList();
    var sb = new StringBuilder(); sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} seguindo {ss.Count} personagens (< 200 m, malha ligada) por 75 s"); float t0 = Time.time; int nCong = 0;
    while (Time.time - t0 < 75f) {
      yield return null;   // depois de todos os Update (o Evaluate manual do LOD já rodou); antes da animação GameTime e dos LateUpdate
      foreach (var s in ss) if (s.p != null && s.L != null) s.meio = s.p.transform.InverseTransformPoint(s.L.position);
      yield return new WaitForEndOfFrame();
      foreach (var s in ss) { if (s.p == null || s.L == null || s.feito) continue; var fim = s.p.transform.InverseTransformPoint(s.L.position);
        s.h.Add((Time.frameCount, s.p.Tempo, s.meio, fim, s.p.transform.position, s.p.ClipeReal)); if (s.h.Count > 40) s.h.RemoveAt(0);
        int n = s.h.Count; if (n < 6) continue; int k = n - 1; int run = 0;
        while (k > 0 && (s.h[k].fim - s.h[k - 1].fim).magnitude < 0.001f) { run++; k--; }
        if (run < 6) continue; var a = s.h[n - 1 - run]; var b = s.h[n - 1];
        var dr = b.raiz - a.raiz; dr.y = 0; bool tempoMuda = Enumerable.Range(n - run, run).Any(i => Mathf.Abs(s.h[i].t - s.h[i - 1].t) > 1e-4f);
        if (dr.magnitude < 0.05f || !tempoMuda) continue;
        s.feito = true; nCong++;
        float dMeio = 0; for (int i = n - run; i < n; i++) dMeio = Mathf.Max(dMeio, (s.h[i].meio - s.h[i - 1].meio).magnitude);
        sb.AppendLine($"== CONGELADO {s.p.name} q{a.f}…q{b.f} ({run} quadros): raiz andou {dr.magnitude * 100f:0.0} cm, clipe {a.c} t {a.t:0.000}→{b.c} t {b.t:0.000}, pé no fim do quadro parado; maior mudança do pé DEPOIS DO UPDATE (antes dos LateUpdate) {dMeio * 1000f:0.0} mm; meio x fim no último quadro {(b.meio - b.fim).magnitude * 1000f:0.0} mm" + Rel(s.p, lista));
        for (int i = n - 1 - run; i < n; i++) { var x = s.h[i]; sb.AppendLine($"     q{x.f} t={x.t:0.000} {x.c} pé meio=({x.meio.x:0.000},{x.meio.y:0.000},{x.meio.z:0.000}) fim=({x.fim.x:0.000},{x.fim.y:0.000},{x.fim.z:0.000}) raiz=({x.raiz.x:0.00},{x.raiz.z:0.00})"); }
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/congela_causa.txt", sb.ToString()); } }
    sb.AppendLine($"fim: {nCong} congelamentos em 75 s");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/congela_causa.txt", sb.ToString()); } }
