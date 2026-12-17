// 11/11/2026 (item 8, NPCs pedestres): censo de TODOS os moradores com navegação — fora do NavMesh, no ar (raiz/pés x chão real),
// em cima de pista (asfalto) e se estão numa zona de travessia, o que estão fazendo (agenda) e atropelamentos desde o 1º censo
// (EventosUrbanos.AoAnunciar, guardado no AppDomain para sobreviver às chamadas). Uso: rs.sh i8_censo.cs [60]
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script {
  static string Piso(Collider c) { if (c == null) return "nada"; var n = c.name.ToLowerInvariant();
    if (n.Contains("arvore") || n.Contains("tracejado")) return "outro:" + c.name;
    if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) return "calcada";
    if (n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada")) return "rua";
    return "outro:" + c.name; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var dom = System.AppDomain.CurrentDomain;
    if (dom.GetData("i8_assinado") == null) {
      dom.SetData("i8_assinado", true); dom.SetData("i8_atrop", 0); dom.SetData("i8_t0", Time.time); dom.SetData("i8_atrop_lista", "");
      PipaVerse.GTA4.EventosUrbanos.AoAnunciar += e => { if (e.tipo != PipaVerse.GTA4.TipoEvento.Atropelamento) return;
        if (e.vitima != null && e.vitima.GetComponentInParent<PipaVerse.Jogador>() != null) return;
        dom.SetData("i8_atrop", (int)dom.GetData("i8_atrop") + 1);
        var nm = e.vitima != null ? e.vitima.name : "?"; var col = Physics.Raycast(e.posicao + Vector3.up * 1f, Vector3.down, out var hh, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hh.collider.name : "-";
        dom.SetData("i8_atrop_lista", (string)dom.GetData("i8_atrop_lista") + $"[{Time.time:F0}s {nm} {e.posicao:F0} chao={col}] "); };
    }
    int altos = 0; var exAlto = new List<string>(); int levantados = 0, afundados = 0; var exLev = new List<string>(); int tot = 0, nav = 0, semNav = 0, foraNM = 0, ar = 0, arPe = 0, semChao = 0, naRua = 0, naRuaZona = 0, ocultos = 0, andando = 0, parados = 0;
    var hist = new Dictionary<string, int>(); var outros = new Dictionary<string, int>(); var exAr = new List<string>(); var exRua = new List<string>();
    int areaFaixa = NavMesh.GetAreaFromName("Faixa"), areaRua = NavMesh.GetAreaFromName("Rua");
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
      if (m.info == null || m.info.kind != "pedestre") continue;
      if (m.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null) { ocultos++; continue; }
      var agd = m.GetComponent<PipaVerse.AgendaNpc>(); if (agd != null && agd.Escondido) { ocultos++; continue; }
      tot++;
      var p = m.transform.position; var ag = m.GetComponent<NavMeshAgent>();
      if (ag != null && ag.enabled) nav++; else semNav++;
      string d = agd != null && agd.enabled ? agd.Descricao.Split(' ')[0] + " " + agd.Descricao.Split(' ')[1] : (m.GetComponent<PipaVerse.GrupoNpc>() != null ? "Grupo" : "semAgenda");
      hist[d] = hist.TryGetValue(d, out var hv) ? hv + 1 : 1;
      if (ag != null && ag.enabled && ag.velocity.magnitude > 0.2f) andando++; else parados++;
      if (!NavMesh.SamplePosition(p, out var nh, 0.35f, NavMesh.AllAreas)) foraNM++;
      // chão real logo abaixo (de 0,5 m acima da raiz até 6 m abaixo)
      float gap = float.NaN; string piso = "nada";
      if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 6.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { gap = p.y - h.point.y; piso = Piso(h.collider); }
      else semChao++;
      // pés do avatar visível
      float pe = float.NaN; var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      if (av != null && av.AnimatorVisivel != null && av.AnimatorVisivel.isHuman && !float.IsNaN(gap)) {
        var l = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftToes) ?? av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftFoot);
        var r = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.RightToes) ?? av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.RightFoot);
        if (l != null && r != null) pe = Mathf.Min(l.position.y, r.position.y) - h.point.y; }
      if (!float.IsNaN(gap) && h.point.y > 2.2f) { altos++; if (exAlto.Count < 12) exAlto.Add($"{m.name}@{p:F1} sobre '{h.collider.name}' [{d}]"); }
      bool noAr = !float.IsNaN(gap) && gap > 0.15f; if (noAr) { ar++; if (exAr.Count < 12) exAr.Add($"{m.name}@{p:F1} raiz+{gap:F2} chao={h.collider.name} [{d}]"); }
      if (!float.IsNaN(pe) && pe > 0.25f) arPe++;
      var pnc = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
      if (pnc != null && !pnc.suspenso) { if (pnc.Ajuste > 0.15f) { levantados++; if (exLev.Count < 12) { string sob = "-"; if (av != null && av.AnimatorVisivel != null) { var f = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftFoot); if (f != null && Physics.Raycast(f.position + Vector3.up * 1.2f, Vector3.down, out var hf, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) sob = hf.collider.name; } exLev.Add($"{m.name} +{pnc.Ajuste:F2} pé sobre '{sob}' [{d}]"); } } else if (pnc.Ajuste < -0.15f) afundados++; }
      if (piso == "rua") { naRua++; bool zona = nh.hit && areaFaixa >= 0 && (nh.mask & (1 << areaFaixa)) != 0; if (zona) naRuaZona++;
        else if (exRua.Count < 12) exRua.Add($"{m.name}@{p:F0} {h.collider.name} [{d}]"); }
      else if (piso.StartsWith("outro")) { var k = piso.Substring(6); k = k.Length > 24 ? k.Substring(0, 24) : k; outros[k] = outros.TryGetValue(k, out var ov) ? ov + 1 : 1; }
    }
    float t0 = (float)dom.GetData("i8_t0");
    var s = $"t={Time.time:F0}s hora={PipaVerse.CicloDiaNoite.Hora:F1} | pedestres na rua {tot} (ocultos {ocultos}) | com NavMeshAgent {nav}, sem {semNav} | andando {andando} parados {parados}\n" +
            $"no alto (chão > 2,2 m: telhado/laje/marquise) {altos} | quadril levantado pelos pés (>15 cm) {levantados}, baixado {afundados} | fora do NavMesh (>0,35 m) {foraNM} | no ar (raiz >15 cm do chão) {ar} | pés >25 cm {arPe} | sem chão embaixo {semChao}\n" +
            $"em cima da pista {naRua} (em zona de travessia {naRuaZona}) | áreas: Faixa={areaFaixa} Rua={areaRua}\n" +
            $"atropelamentos de NPC desde t={t0:F0}s: {(int)dom.GetData("i8_atrop")} {(string)dom.GetData("i8_atrop_lista")}\n" +
            "agenda: " + string.Join(", ", hist.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)) + "\n" +
            "chão 'outro': " + string.Join(", ", outros.OrderByDescending(x => x.Value).Take(15).Select(x => x.Key + " " + x.Value)) + "\n" +
            "no ar: " + string.Join(" | ", exAr) + "\nna pista: " + string.Join(" | ", exRua);
    return s; } }
