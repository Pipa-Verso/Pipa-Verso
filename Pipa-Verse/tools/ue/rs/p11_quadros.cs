using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Globalization;
// P11 (25/11/2026) — P11_QUADROS: grava os OSSOS de todos os quadros dos clipes que os NPCs mais usam (andar, idle, idle_peso,
// sentado e os de pipa, para conferência), num corpo do avatar próprio carregado no Play. Sem câmera, sem foto, sem gravar nada
// no jogo; uma chamada só (segundos). Saída: tools/pedidos_2026-11-23/p11_manga_moletom/medidas/p11_ossos_unity.txt
//   CORPO ...                                   (quem foi usado)
//   MALHA <nome da malha> <n ossos> <osso0> <osso1> ...   (ordem dos ossos de cada malha de pele do corpo = ordem das bindposes)
//   CLIPE <nome> <duração s> <quadros/s> <n quadros> <humanoide|generico>
//   Q <clipe> <índice> <tempo>      B <osso> m00..m23 (osso -> espaço do Animator), todos os ossos de todas as malhas do corpo
//   no quadro do meio de cada clipe: P <nome da malha> e depois V x y z de cada vértice assado (prova fora do Unity, <= 0,01 mm)
// Clipes: os humanoides de Resources/AnimacoesJogadorGenies (os que AvatarJogador entrega ao Personagem dos NPCs), amostrados com
// AnimationClip.SampleAnimation no Animator do corpo: a pose crua do clipe, sem as camadas de código. O NPC volta ao normal no
// quadro seguinte (o grafo dele repõe a pose).
// 2ª versão (a 1ª vaga não achou corpo: eu exigia o nome exato da malha da pele). Agora o corpo é escolhido pelos OSSOS
// (LeftArmTwist1Bind + Spine2Bind numa malha AvatarBase), com preferência: base recmdZ4c4ENEO817, forma _menino, vestindo o
// moletom rec7sgn6. Se nada servir, o resultado lista o que existe no setor (nomes das malhas), para não gastar outra vaga às cegas.
// Arg "@ARG@" (opcional): lista de nomes de clipe separados por vírgula, no lugar da lista padrão.
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p11_manga_moletom/medidas/p11_ossos_unity.txt";
  static readonly string[] PADRAO = { "andar", "idle", "idle_peso", "sentado", "sentado_conversando", "pipa_parado", "puxar_linha" };
  static string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);
  static bool TemOsso(SkinnedMeshRenderer r, string nome) { foreach (var b in r.bones) if (b != null && b.name == nome) return true; return false; }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA existe: não rodo";
    var arg = "@ARG@"; var quero = new List<string>(arg.Length > 0 && !arg.StartsWith("@") ? arg.Split(',') : PADRAO);
    Animator an = null; int nota = -1; string escolhido = ""; var visto = new Dictionary<string, int>(); int nSmr = 0;
    foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (r.sharedMesh == null) continue; nSmr++;
      string mn = r.sharedMesh.name;
      if (!mn.Contains("AvatarBase")) continue;
      string chave = mn.Length > 44 ? mn.Substring(0, 44) : mn; visto[chave] = visto.TryGetValue(chave, out var c0) ? c0 + 1 : 1;
      if (!TemOsso(r, "LeftArmTwist1Bind") || !TemOsso(r, "Spine2Bind")) continue;
      Animator a = null;
      for (var t = r.transform; t != null && a == null; t = t.parent) { var x = t.GetComponent<Animator>(); if (x != null && x.isHuman) a = x; }
      if (a == null) continue;
      bool moletom = false;
      foreach (var o in a.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (o.sharedMesh != null && o.sharedMesh.name.Contains("rec7sgn6")) moletom = true;
      int n = (mn.Contains("recmdZ4c4ENEO817") ? 8 : 0) + (mn.EndsWith("_menino") ? 4 : 0) + (moletom ? 2 : 0) + (a.gameObject.activeInHierarchy ? 1 : 0);
      if (n > nota) { nota = n; an = a; escolhido = mn + (moletom ? " +moletom" : ""); }
    }
    if (an == null) {
      var d = new StringBuilder("nenhum corpo utilizável; malhas de pele vistas (" + nSmr + " SkinnedMeshRenderer no total): ");
      foreach (var kv in visto) d.Append(kv.Key).Append(" x").Append(kv.Value).Append("; ");
      return d.ToString();
    }
    var todos = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies"); var porNome = new Dictionary<string, AnimationClip>();
    foreach (var c in todos) if (c != null) porNome[c.name] = c;
    var malhas = new List<SkinnedMeshRenderer>(); var ossos = new List<Transform>(); var tem = new HashSet<Transform>();
    foreach (var o in an.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      if (o.sharedMesh == null) continue;
      bool pele = o.sharedMesh.name.Contains("AvatarBase"), mol = o.sharedMesh.name.Contains("rec7sgn6");
      if (!pele && !mol) continue;
      malhas.Add(o);
      foreach (var b in o.bones) if (b != null && tem.Add(b)) ossos.Add(b);
    }
    var sb = new StringBuilder(8 << 20); var raiz = an.transform; var res = new StringBuilder();
    sb.Append("CORPO ").Append(an.name).Append(" nota ").Append(nota).Append(" escolhido ").Append(escolhido).Append(" escala ").Append(N(raiz.lossyScale.x)).Append(" ossos ").Append(ossos.Count).Append('\n');
    foreach (var o in malhas) {
      sb.Append("MALHA ").Append(o.sharedMesh.name).Append(' ').Append(o.bones.Length).Append(' ').Append(o.sharedMesh.vertexCount);
      foreach (var b in o.bones) sb.Append(' ').Append(b != null ? b.name : "-");
      sb.Append('\n');
    }
    var falta = new List<string>(); var bake = new Mesh(); int total = 0;
    foreach (var nome in quero) {
      if (!porNome.TryGetValue(nome.Trim(), out var clip)) { falta.Add(nome); continue; }
      float fps = clip.frameRate > 0 ? clip.frameRate : 30f; int nq = Mathf.Max(1, Mathf.RoundToInt(clip.length * fps) + 1);
      sb.Append("CLIPE ").Append(clip.name).Append(' ').Append(N(clip.length)).Append(' ').Append(N(fps)).Append(' ').Append(nq).Append(clip.isHumanMotion ? " humanoide" : " generico").Append('\n');
      for (int q = 0; q < nq; q++) {
        float t = Mathf.Min(clip.length, q / fps);
        clip.SampleAnimation(an.gameObject, t);
        var inv = raiz.worldToLocalMatrix;
        sb.Append("Q ").Append(clip.name).Append(' ').Append(q).Append(' ').Append(N(t)).Append('\n');
        foreach (var b in ossos) {
          var m = inv * b.localToWorldMatrix;
          sb.Append("B ").Append(b.name);
          for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) sb.Append(' ').Append(N(m[i, j]));
          sb.Append('\n');
        }
        if (q == nq / 2) {   // prova: as malhas assadas neste quadro, no mesmo espaço
          foreach (var o in malhas) {
            if (!o.sharedMesh.name.Contains("_6") && !o.sharedMesh.name.Contains("rec7sgn6")) continue;
            o.BakeMesh(bake, true); var mw = inv * o.transform.localToWorldMatrix;
            sb.Append("P ").Append(o.sharedMesh.name).Append('\n');
            foreach (var v in bake.vertices) { var p = mw.MultiplyPoint3x4(v); sb.Append("V ").Append(N(p.x)).Append(' ').Append(N(p.y)).Append(' ').Append(N(p.z)).Append('\n'); }
          }
        }
        total++;
      }
      res.Append(clip.name).Append('=').Append(nq).Append(' ');
    }
    Object.DestroyImmediate(bake);
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SAIDA));
    System.IO.File.WriteAllText(SAIDA, sb.ToString());
    return "P11_QUADROS ok: corpo " + an.name + " [" + escolhido + ", nota " + nota + "]; quadros " + total + " [" + res.ToString().Trim() + "]"
      + (falta.Count > 0 ? "; clipes NÃO achados em Resources/AnimacoesJogadorGenies: " + string.Join(",", falta) : "") + "; arquivo " + (sb.Length / 1024) + " KB";
  }
}
