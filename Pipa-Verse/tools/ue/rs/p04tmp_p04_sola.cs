// 25/11/2026 (P04 SOLA): juiz da sola de quem está EM PÉ. fix1718_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança = "<tag> <seg>". Por <seg> s (1 a cada 4 quadros), para cada humano (Personagem com
// Animator humanoide, clipe que não é "sentad*", até 60 m do jogador, no máximo 40): o vértice mais baixo do CALÇADO/pé (osso dominante Foot/Toe,
// peles Genies "<Osso>Bind") e o chão REAL embaixo dele por um raio que parte da altura do TORNOZELO (o osso do pé) — nunca de 30 cm acima: o
// balcão/skate por cima do pé não conta como chão (V4 dos animais: Vendedor da Reelo Skate −153 mm pelo tampo do balcão). Folga = vértice − chão
// (>0 flutua, <0 dentro). Grava medidas/sola_<tag>.csv: t;nome;clipe;folga;chao;y_chao;sola_calcado;tem_pes;raiz_menos_chao.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { const string ARG = "fix1718_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static List<PipaVerse.Personagem> alvos; static string[] nomes = new string[0]; static System.Text.StringBuilder sb; static double t0, dur; static string tag, id; static int quadro; static Mesh bake;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); tag = a[0]; dur = a.Length > 1 ? double.Parse(a[1], CI) : 10;
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    alvos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
      .Where(p => p != null && p.enabled && p.Animator != null && p.Animator.isHuman && (p.transform.position - pj).sqrMagnitude < 60f * 60f)
      .OrderBy(p => (p.transform.position - pj).sqrMagnitude).Take(40).ToList();
    // 25/11 (P04 final3): nomes pedidos (a.Length > 2, separados por "|") entram em QUALQUER distância — Digo, Vendedora da loja de roupas
    nomes = a.Length > 2 ? string.Join(" ", a.Skip(2)).Split('|') : new string[0];
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None))
      if (p != null && nomes.Any(n => n.Length > 0 && p.name.Contains(n)) && !alvos.Contains(p)) alvos.Add(p);
    sb = new System.Text.StringBuilder("t;nome;clipe;folga;chao;y_chao;sola_calcado;tem_pes;raiz_menos_chao\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_sola", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"sola {tag}: {alvos.Count} humanos a até 60 m por {dur:F0} s";
  }
  static void Tick() {
    if (SessionState.GetString("p04_sola", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro || Time.frameCount % 4 != 0) return; quadro = Time.frameCount;
    float t = (float)(EditorApplication.timeSinceStartup - t0); if (bake == null) bake = new Mesh();
    foreach (var p in alvos) {
      if (p == null || p.Animator == null) continue; var clipe = p.Animacao ?? "-"; if (clipe.StartsWith("sentad") || clipe.StartsWith("escada")) continue;   // final6: na escada o raio acha o chão de baixo (Gael +2814 mm)
      var an = p.Animator;
      // o Digo: o Personagem anima o "motor"; o que se vê é o Animator do DigoNovoVisual
      var dnv = p.GetComponentInParent<PipaVerse.Avatares.DigoNovoVisual>(); if (dnv != null && dnv.Visual != null) { var av = dnv.Visual.GetComponent<Animator>(); if (av != null && av.isHuman) an = av; } if (an.avatar == null || !an.isHuman) continue; var peE = an.GetBoneTransform(HumanBodyBones.LeftFoot); var peD = an.GetBoneTransform(HumanBodyBones.RightFoot); if (peE == null || peD == null) continue;
      float menorY = float.PositiveInfinity; Vector3 baixo = Vector3.zero; bool visivel = false;
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue; if (r.isVisible) visivel = true;
        BoneWeight[] bw = null; try { bw = r.sharedMesh.boneWeights; } catch { } var bs = r.bones; if (bw == null || bs == null) continue;
        var ehPe = new bool[bs.Length]; bool algum = false;
        for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; ehPe[i] = n.Contains("Foot") || n.Contains("Toe"); algum |= ehPe[i]; }
        if (!algum) continue;
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
        for (int i = 0; i < vs.Length && i < bw.Length; i++) { if (bw[i].boneIndex0 >= ehPe.Length || !ehPe[bw[i].boneIndex0]) continue; var w = mt.MultiplyPoint3x4(vs[i]); if (w.y < menorY) { menorY = w.y; baixo = w; } }
      }
      bool pedido = nomes.Any(n => n.Length > 0 && p.name.Contains(n));   // final4: pelo nome, mesmo fora da tela
      if ((!visivel && !pedido) || float.IsInfinity(menorY)) continue;
      float tornozelo = Mathf.Max(peE.position.y, peD.position.y) + 0.02f;
      string nome = "-"; float yC = float.NaN; float melhor = float.NegativeInfinity;
      foreach (var h in Physics.RaycastAll(new Vector3(baixo.x, tornozelo, baixo.z), Vector3.down, 3f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) {
        if (h.collider.transform.IsChildOf(p.transform.root) && p.transform.root != h.collider.transform.root) continue;
        if (h.collider.GetComponentInParent<PipaVerse.Personagem>() == p) continue;
        if (h.point.y > melhor) { melhor = h.point.y; nome = h.collider.name; yC = h.point.y; }
      }
      if (float.IsNaN(yC)) continue;
      var pes = p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>() ?? an.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>() ?? (dnv != null ? dnv.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : null);
      var mor = p.GetComponentInParent<PipaVerse.Morador>(); if (pes == null && mor != null) pes = mor.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true);
      float sc = -1f; if (pes != null) { var f = pes.GetType().GetField("SolaCalcado"); if (f != null) sc = (float)f.GetValue(pes); }
      sb.Append(t.ToString("0.00", CI)).Append(';').Append(p.name.Replace(';', ',')).Append(';').Append(clipe).Append(';').Append((menorY - yC).ToString("0.0000", CI)).Append(';')
        .Append(nome.Replace(';', ',')).Append(';').Append(yC.ToString("0.000", CI)).Append(';').Append(sc.ToString("0.0000", CI)).Append(';').Append(pes != null ? "1" : "0").Append(';')
        .Append((p.transform.position.y - yC).ToString("0.0000", CI)).Append('\n');
    }
    if ((EditorApplication.timeSinceStartup - t0) < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "sola_" + tag + ".csv", sb.ToString());
  }
}
