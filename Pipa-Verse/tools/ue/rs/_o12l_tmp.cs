// P05 (24/11/2026) passo I: assenta no chão real (vertical) os postes no ar/enterrados e leva junto as pontas dos cabos. Antes: passo H: religa os 7 postes de luz tirados do asfalto (pé no chão, ≥0,85 m dos cabos). Passo G anterior: religa 8 postes desligados em 08/10 pela malha viária que ainda seguravam 17 cabos ligados (fio no ar),
// apoiados no chão exato, e prende as pontas na cruzeta/isolador. Plano: plano2.py -> plano7_unity.txt.
// (cabeçalho original:) fios fora dos postes — conserto COMPLETO (plano calculado no disco por plano.py → plano_unity.txt).
// Roda FORA do Play, com a tools/.trava_unity na mão, pelo tools/ue/rs/o12l_rs.sh. aplicar = "medir" (só confere o casamento) ou "aplicar".
//  B) Poste_RE_0480/0509/0565/0576 voltam ao RE_Postes.glb (o O12G moveu 7–11,75 m em 13/11; o O12L tirou os prédios e não devolveu)
//     e as malhas de vão/ramal em Cenario/LowPoly_Predios/Fios voltam ao .glb (menos Ramal_RE_0419, que o prédio 248 cobre).
//  A) 9 postes da Vila com malha PosteGLB_ComCaixa desenhada 1,06 m ao lado da origem: o poste anda até onde os fios prendem.
//  E) 33 postes de luz sem rede com cabo a < 0,85 m: afastados na calçada (nunca para mais perto da faixa, nunca dentro de prédio).
//  C/D) 218 cabos: pontas puxadas para o isolador/cruzeta e, onde passam colados num poste com rede, presos no isolador dele
//     (vértices deslocados por interpolação linear ao longo do vão; malha nova em Cenario/RedeEletrica/P05/).
// Depois: p05_gravar.cs grava a cena; gerar os setores (o12f_gerar_cidade.cs).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Globalization;
public static class Script {
  const string MODO = "aplicar";
  const string PF = "Assets/PipaVerse/Cenario/LowPoly_Predios/Fios/", PN = "Assets/PipaVerse/Cenario/RedeEletrica/P05";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/";
  static readonly string[] POSTES_O12G = { "Poste_RE_0480", "Poste_RE_0509", "Poste_RE_0565", "Poste_RE_0576" };
  static Vector3 V(string s) { var p = s.Split(','); return new Vector3(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture)); }
  static void Pontas(Vector3[] w, Vector3 a0, Vector3 b0, out Vector3 a, out Vector3 b) {
    // pontas = média dos vértices nos extremos ao longo do eixo a0→b0 (horizontal), como no plano.py
    var u = new Vector3(b0.x - a0.x, 0, b0.z - a0.z).normalized; float mn = float.MaxValue, mx = float.MinValue;
    foreach (var p in w) { var s = Vector3.Dot(p, u); mn = Mathf.Min(mn, s); mx = Mathf.Max(mx, s); }
    float k = Mathf.Max(0.02f, 0.01f * (mx - mn)); Vector3 sa = Vector3.zero, sb = Vector3.zero; int na = 0, nb = 0;
    foreach (var p in w) { var s = Vector3.Dot(p, u); if (s <= mn + k) { sa += p; na++; } if (s >= mx - k) { sb += p; nb++; } }
    a = sa / Mathf.Max(1, na); b = sb / Mathf.Max(1, nb);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool ap = MODO == "aplicar"; var sb = new StringBuilder($"P05 modo={MODO} {System.DateTime.Now:dd/MM HH:mm}\n");
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var bairros = GameObject.Find("ReeloCityBairros");
    if (rede == null || bairros == null) return "ERRO: sem ReeloCityBairros/RedeEletrica";
    var cena = rede.scene; var todosT = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    int nb = 0, nm = 0, nerr = 0; var apagar = new HashSet<string>();
    // ---- A/E) mover postes (casados por nome + posição de antes, ≤ 10 cm)
    var linhas = File.ReadAllLines(DIR + "plano7_unity.txt"); int nmov = 0, nmovFalta = 0;
    foreach (var l in linhas.Where(l => l.StartsWith("MOV|"))) {
      var c = l.Split('|'); var nome = c[2]; var de = V(c[3]); var d = V(c[4]);
      var cand = todosT.Where(t => t.name == nome && (t.position - de).magnitude < 0.10f).ToList();
      if (cand.Count != 1) { nmovFalta++; sb.Append($"{c[1]} {nome}: {cand.Count} candidatos em {de:F2} — NÃO movido\n"); continue; }
      if (ap) { Undo.RecordObject(cand[0], "p05"); cand[0].position += d; if (c.Length > 5 && c[5] == "ATIVAR") { Undo.RecordObject(cand[0].gameObject, "p05"); cand[0].gameObject.SetActive(true); } }
      nmov++; sb.Append($"{c[1]} {nome}: {de:F2} -> {de + d:F2} ({d.magnitude:F2} m)\n");
    }
    // ---- C/D) deformar cabos
    var mfs = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).Where(m => m.sharedMesh != null).GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.ToList());
    if (ap && !AssetDatabase.IsValidFolder(PN)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "P05");
    int ndef = 0, ndefFalta = 0; float piorCasa = 0;
    foreach (var l in linhas.Where(l => l.StartsWith("DEF|"))) {
      var c = l.Split('|'); var nome = c[1]; var a0 = V(c[2]); var b0 = V(c[3]);
      var ctrl = c[4].Split(';').Select(x => { var q = x.Split(':'); return (s: float.Parse(q[0], CultureInfo.InvariantCulture), d: V(q[1])); }).OrderBy(x => x.s).ToList();
      if (!mfs.TryGetValue(nome, out var lst)) { ndefFalta++; sb.Append($"DEF {nome}: não achei\n"); continue; }
      MeshFilter alvo = null; float melhor = 9e9f;
      foreach (var mf in lst) {
        var w = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray(); if (w.Length < 4) continue;
        Pontas(w, a0, b0, out var a, out var b); float e = Mathf.Min((a - a0).magnitude + (b - b0).magnitude, (a - b0).magnitude + (b - a0).magnitude);
        if (e < melhor) { melhor = e; alvo = mf; }
      }
      if (alvo == null || melhor > 0.25f) { ndefFalta++; sb.Append($"DEF {nome}: casamento ruim ({melhor:F2} m) — NÃO mexido\n"); continue; }
      piorCasa = Mathf.Max(piorCasa, melhor); ndef++;
      if (!ap) continue;
      { var chave = $"{nome}|{a0.x:F2},{a0.y:F2},{a0.z:F2}"; var mp = DIR + "malhas_P05I.txt";   // malha já feita pelo remendo dos setores: a fonte usa a MESMA
        var l2 = File.Exists(mp) ? File.ReadAllLines(mp).FirstOrDefault(x => x.StartsWith(chave + "|")) : null; var pronta = l2 != null ? AssetDatabase.LoadAssetAtPath<Mesh>(l2.Split('|')[2]) : null;
        if (pronta != null && pronta.vertexCount == alvo.sharedMesh.vertexCount) { Undo.RecordObject(alvo, "p05"); alvo.sharedMesh = pronta; continue; } }
      var u = new Vector3(b0.x - a0.x, 0, b0.z - a0.z).normalized; float den = Mathf.Max(Vector3.Dot(b0 - a0, u), 1e-4f);
      var xs = new List<float>(); var vs = new List<Vector3>();
      if (ctrl[0].s > 0f) { xs.Add(0f); vs.Add(Vector3.zero); }
      foreach (var q in ctrl) { xs.Add(q.s); vs.Add(q.d); }
      if (ctrl[ctrl.Count - 1].s < 1f) { xs.Add(1f); vs.Add(Vector3.zero); }
      var m0 = alvo.sharedMesh; var nova = Object.Instantiate(m0); var lv = m0.vertices; var nv = new Vector3[lv.Length];
      for (int i = 0; i < lv.Length; i++) {
        var w = alvo.transform.TransformPoint(lv[i]); float s = Mathf.Clamp01(Vector3.Dot(w - a0, u) / den);
        int j = 1; while (j < xs.Count - 1 && xs[j] < s) j++;
        float f = Mathf.InverseLerp(xs[j - 1], xs[j], s); var dv = Vector3.Lerp(vs[j - 1], vs[j], f);
        nv[i] = alvo.transform.InverseTransformPoint(w + dv);
      }
      nova.vertices = nv; nova.RecalculateBounds(); nova.name = nome + "_P05I";
      var caminho = AssetDatabase.GenerateUniqueAssetPath($"{PN}/{nome}_P05I.asset"); AssetDatabase.CreateAsset(nova, caminho);
      Undo.RecordObject(alvo, "p05"); alvo.sharedMesh = nova;
    }
    // ---- I) postes ornamentais da Laje Nova (uma malha só com 55 postes): cada poste no ar/enterrado desce/sobe até o chão
    int norn = 0;
    { var lo = File.ReadAllLines(DIR + "ornamentais_dy.txt"); var cam = lo[0].Trim(); var m0 = AssetDatabase.LoadAllAssetsAtPath(cam).OfType<Mesh>().FirstOrDefault();
      var usa = m0 == null ? new List<MeshFilter>() : cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)).Where(x => x.sharedMesh == m0).ToList();
      sb.Append($"ornamentais: malha {cam} {(m0 ? m0.name + " " + m0.vertexCount + "v" : "NÃO ACHADA")}, objetos {usa.Count}\n");
      if (ap && m0 != null && usa.Count == 1) {
        var nova = Object.Instantiate(m0); var v = nova.vertices; var mf0 = usa[0];
        for (int i = 1; i < lo.Length; i++) { if (string.IsNullOrWhiteSpace(lo[i])) continue; var q = lo[i].Split(':'); int k = int.Parse(q[0]); float dy = float.Parse(q[1], CultureInfo.InvariantCulture);
          var w = mf0.transform.TransformPoint(v[k]); w.y += dy; v[k] = mf0.transform.InverseTransformPoint(w); norn++; }
        nova.vertices = v; nova.RecalculateBounds(); nova.name = m0.name + "_P05I";
        var cm = AssetDatabase.GenerateUniqueAssetPath(PN + "/Postes_ornamentais_P05I.asset"); AssetDatabase.CreateAsset(nova, cm);
        Undo.RecordObject(mf0, "p05"); mf0.sharedMesh = nova;
        foreach (var mc in mf0.GetComponents<MeshCollider>()) if (mc.sharedMesh == m0) { Undo.RecordObject(mc, "p05"); mc.sharedMesh = nova; }
      } }
    int napag = 0;
    if (ap) {
      AssetDatabase.SaveAssets();
      foreach (var p in apagar) if (AssetDatabase.DeleteAsset(p)) napag++;   // substituído = apagado (malhas do O12 que voltaram ao .glb)
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena);
    }
    var r = $"B: postes {nb}, malhas devolvidas {nm} (erros {nerr}), apagadas {napag} | A/E postes movidos {nmov} (não casados {nmovFalta}) | " +
            $"cabos deformados {ndef} (não casados {ndefFalta}, pior casamento {piorCasa:F3} m)\n" + sb;
    File.WriteAllText(DIR + "aplicar7_" + MODO + ".txt", r); return r.Length > 1800 ? r.Substring(0, 1800) : r;
  }
}
