// 19/10/2026 — sonda: por que os vendedores das lojas de rodas ficam 90 cm acima do piso (PesNoChaoNpc com ajuste +0,89 todo quadro)
// e por que quem senta no banco fica com os pés no ar. EM PLAY. Só lê (não muda nada). Grava tools/npc_chao/sonda_<hhmmss>.txt
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { if (o == null) return null; var t = o.GetType(); var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); return p != null ? p.GetValue(o) : null; }
  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p != null && s.Length < 140; p = p.parent) s = p.name + "/" + s; return s; }
  static StringBuilder sb; static string arq; static List<Transform> alvos = new List<Transform>(); static Dictionary<Transform, string> antesRender = new Dictionary<Transform, string>();
  const string CHAVE = "sonda_vendedor_cb";
  static void Cb(ScriptableRenderContext c, Camera cam) {
    if (cam != Camera.main) return;
    foreach (var t in alvos) { if (t == null) continue; var an = t.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel; if (an == null) continue;
      antesRender[t] = $"quadril y {an.GetBoneTransform(HumanBodyBones.Hips).position.y:0.000} pé E y {an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y:0.000}"; }
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    arq = "D:/Pipa Verse/Pipa-Verse/tools/npc_chao/sonda_" + System.DateTime.Now.ToString("HHmmss") + ".txt";
    sb = new StringBuilder(); alvos.Clear();
    foreach (var av in Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None))
      if (av.name.StartsWith("Vendedor da Reelo") || (av.GetComponent<PipaVerse.AgendaNpc>() is PipaVerse.AgendaNpc ag && ag.Sentado)) alvos.Add(av.transform);
    var ant = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (ant != null) RenderPipelineManager.beginCameraRendering -= ant;
    System.Action<ScriptableRenderContext, Camera> cb = Cb; RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    jogo.StartCoroutine(Rot()); return $"sonda em {alvos.Count} NPCs -> {arq}";
  }
  static IEnumerator Rot() {
    for (int k = 0; k < 3; k++) {
      yield return new WaitForEndOfFrame();
      foreach (var t in alvos.Take(8)) {
        if (t == null) continue; var av = t.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var an = av.AnimatorVisivel;
        sb.AppendLine($"== quadro {Time.frameCount} {Caminho(t)} pos {t.position} camada {t.gameObject.layer}");
        if (k == 0) {
          sb.AppendLine("   componentes: " + string.Join(", ", t.GetComponents<Component>().Select(c => c == null ? "null" : c.GetType().Name)));
          foreach (var a in t.GetComponentsInChildren<Animator>(true)) sb.AppendLine($"   Animator {Caminho(a.transform)} human={a.isHuman} on={a.isActiveAndEnabled} visivel={(a == an)} cull={a.cullingMode} upd={a.updateMode} applyRoot={a.applyRootMotion} escala {a.transform.lossyScale.x:0.000}");
          foreach (var pn in t.GetComponentsInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true)) { var qa = G(pn, "quadril") as Transform; var pa = G(pn, "anim") as Animator; sb.AppendLine($"   PesNoChaoNpc em {Caminho(pn.transform)} on={pn.isActiveAndEnabled} anim={(pa != null ? Caminho(pa.transform) : "null")} quadril={(qa != null ? Caminho(qa) : "null")} solaPe={G(pn, "solaPe")} solaDedo={G(pn, "solaDedo")} quadrilMotor={(G(pn, "quadrilMotor") as Transform)?.name}"); }
          var p = t.GetComponent<PipaVerse.Personagem>(); if (p != null) sb.AppendLine($"   Personagem anim={(p.Animator != null ? Caminho(p.Animator.transform) : "null")} humanoideDireto={G(p, "humanoideDireto")} npcGenies={G(p, "npcGenies")} atual={G(p, "nomeAtual") ?? G(p, "Atual")}");
          var m = t.GetComponent<PipaVerse.Morador>(); if (m != null) sb.AppendLine($"   Morador parado={G(m, "Parado")} seatOffset={G(m, "seatOffset")} basePos={G(m, "basePos")}");
          if (av.Raiz != null) sb.AppendLine($"   Raiz {Caminho(av.Raiz)} local {av.Raiz.localPosition} escala {av.Raiz.localScale.x:0.000}");
        }
        if (an == null) continue;
        var q = an.GetBoneTransform(HumanBodyBones.Hips); var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = an.GetBoneTransform(HumanBodyBones.RightFoot);
        var pnc = t.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
        sb.AppendLine($"   antes do render: {(antesRender.TryGetValue(t, out var s) ? s : "-")} | fim do quadro: quadril y {q.position.y:0.000} pé E y {pe.position.y:0.000} pé D y {pd.position.y:0.000} raiz y {t.position.y:0.000} | ajuste {(pnc != null ? pnc.Ajuste.ToString("0.000") : "-")}");
        foreach (var o in new[] { pe, pd }) {
          var hs = Physics.RaycastAll(o.position + Vector3.up * 1.2f, Vector3.down, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4);
          sb.AppendLine($"   raios do pé {o.name}: " + string.Join(" ; ", hs.Select(h => $"{Caminho(h.collider.transform)} y {h.point.y:0.00}{(h.collider.transform.IsChildOf(t) ? " PRÓPRIO" : "")}")));
        }
      }
      System.IO.File.WriteAllText(arq, sb.ToString());
      yield return null;
    }
    var v = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (v != null) RenderPipelineManager.beginCameraRendering -= v; System.AppDomain.CurrentDomain.SetData(CHAVE, null);
    sb.AppendLine("FIM"); System.IO.File.WriteAllText(arq, sb.ToString());
  }
}
