// 28/10/2026: teste em PLAY das 49 pipas-modelo (loja, NPCs) e da física das caudas (CaudaFisica). Nada grava (rodar com sem_gravar).
// ARG: estado          — pipas das crianças: quantas, modelos diferentes, por turma (repetidas?), caudas com física, fps
//      cauda           — 6 pipas com cauda no céu: ângulo da cauda (raiz → ponta) com o vento e com a vertical; compara com a pose parada
//      ir              — leva o jogador para 10 m atrás da turma da Praça do Vento, câmera olhando o céu delas
//      equipar MODELO  — dá a skin da pipa-modelo ao jogador e aplica na pipa equipada (como a compra da loja, sem gravar)
//      ceu             — câmera do jogador olhando para cima (pitch alto) na direção do vento
using UnityEngine; using System.Reflection; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "ajuste"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o?.GetType().GetField(n, F)?.GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var sb = new StringBuilder();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    var lista = ((System.Collections.IEnumerable)G(mis, "praca_"))?.Cast<object>().ToList() ?? new List<object>();
    var kites = lista.Select(e => (e, k: (PipaVerse.Pipa)G(e, "kite"), g: (int)G(e, "grupo"))).Where(x => x.k != null).ToList();
    if (ARG == "estado") {
      var mods = kites.Select(x => x.k.ModeloAtual).ToList();
      sb.AppendLine($"{kites.Count} crianças empinando; {mods.Count(m => m.StartsWith("ref:"))} com pipa-modelo; {mods.Distinct().Count()} modelos diferentes");
      foreach (var t in kites.GroupBy(x => x.g)) { var m = t.Select(x => x.k.ModeloAtual).ToList(); sb.AppendLine($"  turma {t.Key}: {m.Count} pipas, {m.Distinct().Count()} modelos diferentes"); }
      var fis = Object.FindObjectsByType<PipaVerse.CaudaFisica>(FindObjectsSortMode.None);
      sb.AppendLine($"CaudaFisica: {fis.Length} ({fis.Count(f => f.enabled && f.TemCauda)} com cauda ativa, {fis.Count(f => f.vento != null)} no vento do mundo)");
      var pj = j.GetType().GetField("pipa", F)?.GetValue(j) as PipaVerse.Pipa; string mj = pj != null ? pj.ModeloAtual : "?";
      sb.AppendLine($"pipa do jogador: {mj}; fps agora {1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):0} (dt {Time.smoothDeltaTime * 1000f:0.0} ms)");
      return sb.ToString();
    }
    if (ARG == "cauda") {
      int n = 0;
      foreach (var x in kites) {
        var km = (Transform)G(x.k, "kiteMesh"); if (km == null || !km.gameObject.activeInHierarchy) continue;
        var f = km.GetComponentInChildren<PipaVerse.CaudaFisica>(); if (f == null || !f.TemCauda) continue;
        var ossos = km.GetComponentsInChildren<Transform>(true).Where(t => t.name.Length == 6 && t.name[0] == 'c' && t.name[3] == '_' && t.name.StartsWith("c00_")).GroupBy(t => t.name).Select(g => g.First()).OrderBy(t => t.name).ToList();
        if (ossos.Count < 2) continue;
        var raiz = ossos[0].position; var ponta = ossos[ossos.Count - 1].position; var d = ponta - raiz;
        var w = f.vento != null ? f.vento.Amostra(raiz) : Vector3.zero;
        float comVento = w.sqrMagnitude > 0 ? Vector3.Angle(d, w) : -1, comBaixo = Vector3.Angle(d, Vector3.down);
        // pose parada (do modelo): a mesma cadeia sem física, pela orientação da pipa
        var cam = Camera.main; float dist = cam ? Vector3.Distance(cam.transform.position, raiz) : 0;
        sb.AppendLine($"{x.k.ModeloAtual} (turma {x.g}): cauda {d.magnitude:0.00} m, ângulo com o vento {comVento:0}°, com a vertical {comBaixo:0}°, altura {raiz.y:0.0} m, a {dist:0} m da câmera, vento {w.magnitude:0.0} m/s");
        if (++n >= 6) break;
      }
      return n == 0 ? "nenhuma pipa com cauda visível" : sb.ToString();
    }
    if (ARG == "ir") {
      var t0 = kites.Where(x => x.g == 0).ToList(); if (t0.Count == 0) return "sem turma 0";
      var c = t0.Aggregate(Vector3.zero, (a, x) => a + ((GameObject)G(x.e, "go")).transform.position) / t0.Count;
      var v = (PipaVerse.Vento)G(j, "vento"); var dv = v != null ? v.DirecaoBase() : Vector3.forward;
      var alvo = c - dv * 10f; if (Physics.Raycast(alvo + Vector3.up * 30f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario)) alvo.y = h.point.y + 0.05f;
      jog.Teleportar(alvo); jog.Virar(PipaVerse.Tri.YawDe(dv));
      var rig = G(j, "rig"); if (rig != null) { rig.GetType().GetField("pitch", F).SetValue(rig, 0.75f); rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(dv.x, -dv.z)); rig.GetType().GetField("distancia", F).SetValue(rig, 6f); }
      return $"jogador em {alvo} atrás da turma da Praça do Vento ({t0.Count} pipas), olhando o céu a favor do vento";
    }
    if (ARG == "livre") {
      if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "SemGravar desligado: não faço";
      mis.IniciarLivre();
      var alvo = new Vector3(775f, 40f, 46f);
      if (Physics.Raycast(alvo, Vector3.down, out var h, 80f, PipaVerse.Tri.MascaraCenario)) alvo = h.point + Vector3.up * 0.05f;
      jog.Teleportar(alvo);
      return "mundo livre ligado (sem gravar); jogador no chão da Praça do Vento em " + alvo;
    }
    if (ARG.StartsWith("zoom")) {
      // zoom da câmera do jogo (só o campo de visão) na pipa com cauda mais perto do centro da tela; "zoom 0" devolve 60°
      var cam = Camera.main; if (ARG == "zoom 0") { cam.fieldOfView = 60f; return "fov 60"; }
      var melhor = kites.Select(x => (x, km: (Transform)G(x.k, "kiteMesh"))).Where(y => y.km != null && y.km.gameObject.activeInHierarchy && (ARG != "zoom alto" || y.km.GetComponentInChildren<PipaVerse.CaudaFisica>() != null))
        .OrderBy(y => Vector3.Angle(cam.transform.forward, y.km.position - cam.transform.position)).FirstOrDefault();
      if (melhor.km == null) return "nenhuma";
      var dv = melhor.km.position - cam.transform.position; float ang = Vector3.Angle(cam.transform.forward, dv);
      var rig = G(j, "rig"); var fy = rig.GetType().GetField("yaw", F); var fp = rig.GetType().GetField("pitch", F);
      fy.SetValue(rig, Mathf.Atan2(dv.x, -dv.z));
      if (ARG == "zoom alto") fp.SetValue(rig, Mathf.Asin(Mathf.Clamp(dv.normalized.y, -1f, 1f)));
      cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(3.5f / dv.magnitude) * Mathf.Rad2Deg, 3f, 40f);
      return $"zoom em {melhor.x.k.ModeloAtual} a {dv.magnitude:0} m, {ang:0}° do centro, fov {cam.fieldOfView:0.0}; pitch do rig {fp.GetValue(rig)}";
    }
    if (ARG == "ajuste") {
      // corrige o pitch do rig pelo erro vertical da pipa com cauda mais perto do centro (a câmera orbita, o pitch não é a elevação)
      var cam = Camera.main;
      var y = kites.Select(x => (x, km: (Transform)G(x.k, "kiteMesh"))).Where(z => z.km != null && z.km.GetComponentInChildren<PipaVerse.CaudaFisica>() != null)
        .OrderBy(z => Vector3.Angle(cam.transform.forward, z.km.position - cam.transform.position)).First();
      var loc = cam.transform.InverseTransformPoint(y.km.position + Vector3.down * 1.2f);
      float errV = Mathf.Atan2(loc.y, loc.z), errH = Mathf.Atan2(loc.x, loc.z);
      var rig = G(j, "rig"); var fp = rig.GetType().GetField("pitch", F); var fy = rig.GetType().GetField("yaw", F);
      fp.SetValue(rig, (float)fp.GetValue(rig) + errV); fy.SetValue(rig, (float)fy.GetValue(rig) - errH);
      cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(4.5f / loc.magnitude) * Mathf.Rad2Deg, 3f, 40f);
      return $"{y.x.k.ModeloAtual}: erro {errV * Mathf.Rad2Deg:0.0}° vertical, {errH * Mathf.Rad2Deg:0.0}° horizontal; fov {cam.fieldOfView:0.0}";
    }
    if (ARG == "ceu") {
      var v = (PipaVerse.Vento)G(j, "vento"); var dv = v != null ? v.DirecaoBase() : Vector3.forward;
      var rig = G(j, "rig"); rig.GetType().GetField("pitch", F).SetValue(rig, 0.75f); rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(dv.x, -dv.z));
      return "câmera no céu";
    }
    if (ARG.StartsWith("equipar ")) {
      var m = ARG.Substring(8); var it = PipaVerse.Demo.Catalogo.Itens.FirstOrDefault(i => i.modeloRef == m); if (it == null) return "skin não achada: " + m;
      var estado = G(j, "estado"); var eq = (PipaVerse.Demo.EstadoEquipamento)estado.GetType().GetField("equip", F).GetValue(estado);
      if (!eq.skins.Contains(it.id)) eq.skins.Add(it.id);
      var p = PipaVerse.Demo.Equip.PipaEquipada(eq); if (p == null) return "sem pipa equipada";
      p.skin = it.id; p.material = it.material;
      typeof(PipaVerse.Jogo).GetMethod("AplicarPipaEquipada", F).Invoke(j, null);
      var pipa = (PipaVerse.Pipa)j.GetType().GetField("pipa", F).GetValue(j);
      return $"skin {it.nome} ({it.preco} RC) aplicada; pipa do jogador = {pipa.ModeloAtual}, rabiola de laços {(pipa.tail ? "LIGADA" : "desligada")}, material {pipa.MaterialAtual}, SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}";
    }
    return "ARG?";
  }
}
