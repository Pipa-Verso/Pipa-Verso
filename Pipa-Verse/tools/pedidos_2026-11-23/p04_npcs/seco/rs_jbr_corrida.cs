// 26/11/2026 (ANDAR_NPCS): PROVA VISUAL da corrida — câmera FIXA NO MUNDO, régua de duas varetas e o pé medido contra o corpo. Só no Play de teste.
// x = "<tag> <N> <segundos reais> <JOGADOR | parte do nome>"
//   N = valor posto em Personagem.NaturalCorrerMedida nesta janela (0 = como o jogo está; sem a chave em Assets só 0 é aceito). No fim volta a 0.
//   alvo "=corredor1" / "=corredor2" = o 1º / 2º mandado pelo jbh_correr (o corpo EXATO, pelo id — não outro de nome parecido); no fim do alvo pode vir
//   " dist=<m> alt=<m>" (câmera: padrão 4 m e 0,45 m; para ver o pé: dist=2 alt=0.12).
// Passo de jogo fixo de 1/60 s (o do jogo). O personagem já deve estar correndo ou começar logo (jogador: jb_npcs jog=correr; NPC: jbh_correr).
//  1) quando ele passa de 3 m/s por 0,3 s de jogo, escolhe um ponto P do percurso 6 m à frente, finca DUAS VARETAS vermelhas a 0,5 m uma da outra
//     (régua, ao longo do percurso) e põe a câmera do jogo PARADA NO MUNDO, perpendicular ao percurso, a 4 m, na altura do joelho (0,45 m), sem HUD;
//  2) quando o corpo chega a 0,8 m de P: 10 fotos em 10 quadros seguidos (a câmera não se move) em
//     production/qa/evidence/pedidos_2026-11-23/p04_npcs/jbr_<tag>_<n>.png;
//  3) por quadro grava em medidas/jbr_<tag>.csv o corpo, os dois tornozelos e os dois dedos (esqueleto visível);
//  4) razão = deslocamento horizontal do pé, no sentido do corpo, enquanto o ponto mais baixo dele (tornozelo/dedo) está a ≤ 50 mm do chão (o
//     mínimo dele na janela) ÷ deslocamento do corpo no mesmo intervalo: 0 % = plantado; 100 % = arrastado com o corpo; negativo = varrendo para trás.
// Saída: medidas/jbr_<tag>.txt (razão mediana e por intervalo, ritmo, passos por segundo, velocidade, fotos).
using UnityEngine; using UnityEngine.Playables; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/", PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", NP), fTem = typeof(PipaVerse.Personagem).GetField("temAtual", NP), fAtual = typeof(PipaVerse.Personagem).GetField("atual", NP);
  static readonly FieldInfo fN = typeof(PipaVerse.Personagem).GetField("NaturalCorrerMedida", BindingFlags.Public | BindingFlags.Static);
  static PipaVerse.Personagem alvo; static Transform corpo; static readonly Transform[] os = new Transform[4]; static string tag, id; static float N, tRapido = -1f, somaRit; static int nRit, fotos, ultimo; static double fim;
  static readonly List<float[]> linhas = new List<float[]>(); static readonly List<GameObject> varetas = new List<GameObject>(); static bool camPresa, fotografando; static float camDist = 4f, camAlt = 0.45f; static int nCorrer; static readonly List<bool> emCorrer = new List<bool>(); static Vector3 camPos, P, dir; static Quaternion camRot; static StringBuilder rel;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 4); if (a.Length < 4) return "uso: <tag> <N> <segundos> <JOGADOR|nome>"; tag = a[0]; N = float.Parse(a[1], CI); float seg = float.Parse(a[2], CI); string filtro = a[3]; camDist = 4f; camAlt = 0.45f;
    for (int volta = 0; volta < 2; volta++) { int ie = filtro.LastIndexOf(' '); if (ie < 0) break; string ult = filtro.Substring(ie + 1); if (ult.StartsWith("dist=")) camDist = float.Parse(ult.Substring(5), CI); else if (ult.StartsWith("alt=")) camAlt = float.Parse(ult.Substring(4), CI); else break; filtro = filtro.Substring(0, ie); }
    if (fN == null && N > 0.05f) return "SEM A CHAVE NaturalCorrerMedida";
    var j = PipaVerse.Jogador.Atual; if (j == null || Camera.main == null) return "sem Jogador/câmera";
    alvo = null; if (filtro == "JOGADOR") alvo = j.personagem;
    else if (filtro.StartsWith("=corredor")) { int k = 1; int.TryParse(filtro.Substring(9), out k); try { var ls = System.IO.File.ReadAllLines(PASTA + "jbh_correr_ids.txt"); if (k >= 1 && k <= ls.Length) { int idp = int.Parse(ls[k - 1].Split(';')[0]); foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) if (p != null && p.GetInstanceID() == idp) { alvo = p; break; } } } catch { } if (alvo == null) return "não achei o " + filtro + " (jbh_correr_ids.txt)"; }
    else { float melhor = 80f * 80f;
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || p == j.personagem || p.Animator == null || !p.name.Contains(filtro)) continue; float d = (p.transform.position - j.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = p; } } }
    if (alvo == null || alvo.Animator == null) return "não achei \"" + filtro + "\" a até 80 m";
    var an = EsqueletoVisivel(alvo) ?? alvo.Animator;
    os[0] = an.GetBoneTransform(HumanBodyBones.LeftFoot); os[1] = an.GetBoneTransform(HumanBodyBones.LeftToes); os[2] = an.GetBoneTransform(HumanBodyBones.RightFoot); os[3] = an.GetBoneTransform(HumanBodyBones.RightToes);
    if (os[0] == null || os[2] == null) return "o avatar de " + alvo.name + " não tem os ossos dos pés"; corpo = filtro == "JOGADOR" ? j.transform : alvo.transform;
    if (fN != null) fN.SetValue(null, N); linhas.Clear(); emCorrer.Clear(); nCorrer = 0; fotos = 0; ultimo = -1; tRapido = -1f; somaRit = 0f; nRit = 0; camPresa = false; fotografando = false; Limpar();
    string esq = an == alvo.Animator ? "o do Personagem (" + an.name + ")" : "o visível (" + an.name + "), diferente do Personagem (" + alvo.Animator.name + ")";
    rel = new StringBuilder($"alvo {alvo.name}; esqueleto medido: {esq}; NaturalCorrerMedida = {N.ToString("F2", CI)} ({(N > 0.05f ? "ligada" : "desligada: o jogo como está")}); passo de jogo 1/60 s\n");
    Time.captureFramerate = 60; fim = EditorApplication.timeSinceStartup + seg; System.IO.File.Delete(PASTA + "jbr_" + tag + ".txt");
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbr_corrida", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"jbr_corrida {tag}: {alvo.name}, N = {N.ToString("F2", CI)}, {seg:F0} s";
  }
  static Animator EsqueletoVisivel(PipaVerse.Personagem p) { var proprio = p.Animator; Animator melhor = null; int mais = 0;
    foreach (var c in p.GetComponentsInChildren<Animator>(true)) { if (c == null || !c.isHuman || !c.gameObject.activeInHierarchy) continue; int n = 0;
      foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r != null && r.enabled && r.GetComponentInParent<Animator>() == c) n++;
      if (n > mais || (n == mais && n > 0 && c == proprio)) { mais = n; melhor = c; } }
    return melhor != null ? melhor : (proprio != null && proprio.isHuman ? proprio : null); }
  static void Limpar() { foreach (var v in varetas) if (v != null) Object.Destroy(v); varetas.Clear(); Application.onBeforeRender -= Cam; }
  static void Cam() { var c = Camera.main; if (c != null && camPresa) c.transform.SetPositionAndRotation(camPos, camRot); }
  static void Vareta(Vector3 p) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = "jbr_vareta"; var col = g.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
    g.transform.SetPositionAndRotation(p + Vector3.up * 0.25f, Quaternion.identity); g.transform.localScale = new Vector3(0.012f, 0.25f, 0.012f); var r = g.GetComponent<Renderer>(); if (r != null) r.material.color = Color.red; varetas.Add(g); }
  static float Mediana(List<float> v) { if (v.Count == 0) return float.NaN; v.Sort(); return v[v.Count / 2]; }
  static void Tick() {
    if (SessionState.GetString("jbr_corrida", "") != id || !EditorApplication.isPlaying || alvo == null) { Fim(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (EditorApplication.timeSinceStartup > fim) { Fim(); return; }
    float t = Time.time; var c = corpo.position; var l = new float[16]; l[0] = t; l[1] = c.x; l[2] = c.y; l[3] = c.z; for (int b = 0; b < 4; b++) { var p = os[b] != null ? os[b].position : new Vector3(float.NaN, float.NaN, float.NaN); l[4 + b * 3] = p.x; l[5 + b * 3] = p.y; l[6 + b * 3] = p.z; }
    linhas.Add(l); bool ehCorrer = false; try { ehCorrer = (fReal.GetValue(alvo) as string) == "correr"; } catch { } emCorrer.Add(ehCorrer); try { if ((bool)fTem.GetValue(alvo)) { somaRit += (float)((UnityEngine.Animations.AnimationClipPlayable)fAtual.GetValue(alvo)).GetSpeed(); nRit++; } } catch { }
    int n = linhas.Count; if (n < 4) return; var l3 = linhas[n - 4]; var v = new Vector3(l[1] - l3[1], 0f, l[3] - l3[3]) / Mathf.Max(1e-4f, l[0] - l3[0]);
    if (!camPresa) { if (v.magnitude > 3f) { if (tRapido < 0f) tRapido = t; } else tRapido = -1f;
      if (tRapido >= 0f && t - tRapido > 0.3f) { dir = v.normalized; P = new Vector3(c.x, c.y, c.z) + dir * 6f; Vareta(P - dir * 0.25f); Vareta(P + dir * 0.25f);
        var lado = Vector3.Cross(Vector3.up, dir); var olho = P + Vector3.up * camAlt; camPos = olho + lado * camDist; if (Physics.Linecast(camPos, olho)) camPos = olho - lado * camDist;
        camRot = Quaternion.LookRotation(olho - camPos, Vector3.up); camPresa = true; Application.onBeforeRender -= Cam; Application.onBeforeRender += Cam;
        rel.Append($"câmera fixa em {camPos.ToString("F2")} olhando {olho.ToString("F2")}; varetas a 0,5 m uma da outra em volta de P; corpo a {v.magnitude.ToString("F2", CI)} m/s\n"); }
      return; }
    float falta = Vector3.Dot(P - c, dir);
    if (!fotografando && fotos == 0 && falta <= 0.8f) fotografando = true;
    if (fotografando && fotos < 10) { fotos++; System.IO.Directory.CreateDirectory(FOTOS); ScreenCapture.CaptureScreenshot(FOTOS + "jbr_" + tag + "_" + fotos + ".png"); rel.Append($"foto {fotos}: t = {t.ToString("F3", CI)} s; corpo a {falta.ToString("F2", CI)} m de P\n"); if (fotos >= 10) fotografando = false; }
  }
  static void Fim() { EditorApplication.update -= Tick; Time.captureFramerate = 0; Limpar(); camPresa = false; try { if (fN != null) fN.SetValue(null, 0f); } catch { }
    if (rel == null) return; var sb = new StringBuilder("t;corpo_x;corpo_y;corpo_z;tornozeloE_x;tornozeloE_y;tornozeloE_z;dedoE_x;dedoE_y;dedoE_z;tornozeloD_x;tornozeloD_y;tornozeloD_z;dedoD_x;dedoD_y;dedoD_z\n");
    foreach (var l in linhas) sb.Append(string.Join(";", l.Select(x => x.ToString("F4", CI)))).Append('\n'); System.IO.File.WriteAllText(PASTA + "jbr_" + tag + ".csv", sb.ToString());
    // razão por intervalo de pé baixo (≤ 50 mm do mínimo do ponto mais baixo do pé), só com o corpo acima de 3 m/s
    var rz = new List<float>(); var vs = new List<float>(); int n = linhas.Count;
    for (int i = 1; i < n; i++) { float dt = linhas[i][0] - linhas[i - 1][0]; if (dt > 1e-5f) vs.Add(new Vector2(linhas[i][1] - linhas[i - 1][1], linhas[i][3] - linhas[i - 1][3]).magnitude / dt); }
    float vc = Mediana(new List<float>(vs)); nCorrer = 0; float tCorrer = 0f; for (int i = 1; i < n && i < emCorrer.Count; i++) { float dt = linhas[i][0] - linhas[i - 1][0]; if (dt > 1e-5f && emCorrer[i] && new Vector2(linhas[i][1] - linhas[i - 1][1], linhas[i][3] - linhas[i - 1][3]).magnitude / dt > 3f) { nCorrer++; tCorrer += dt; } }
    for (int p = 0; p < 2; p++) { int ia = 4 + p * 6, idd = 7 + p * 6; System.Func<int, float> baixo = i => { float ya = linhas[i][ia + 1], yd = linhas[i][idd + 1]; return float.IsNaN(yd) ? ya : Mathf.Min(ya, yd); };
      float chao = float.MaxValue; for (int i = 0; i < n; i++) chao = Mathf.Min(chao, baixo(i) - linhas[i][2]);   // em relação ao corpo: acompanha rampa
      int i0 = -1; for (int i = 0; i <= n; i++) { bool no = i < n && baixo(i) - linhas[i][2] <= chao + 0.05f;
        if (no && i0 < 0) i0 = i; if (!no && i0 >= 0) { int i1 = i - 1; if (i1 - i0 >= 2) { var dc = new Vector2(linhas[i1][1] - linhas[i0][1], linhas[i1][3] - linhas[i0][3]); float velc = dc.magnitude / Mathf.Max(1e-4f, linhas[i1][0] - linhas[i0][0]);
              bool todoCorrer = true; for (int q = i0; q <= i1 && q < emCorrer.Count; q++) if (!emCorrer[q]) { todoCorrer = false; break; }
              if (velc > 3f && dc.magnitude > 0.05f && todoCorrer) { var dp = new Vector2(linhas[i1][ia] - linhas[i0][ia], linhas[i1][ia + 2] - linhas[i0][ia + 2]); rz.Add(Vector2.Dot(dp, dc.normalized) / dc.magnitude); } } i0 = -1; } } }
    string todas = string.Join(" ", rz.Select(x => (100f * x).ToString("F0", CI))); float med = Mediana(rz); float rit = nRit > 0 ? somaRit / nRit : -1f;
    rel.Append($"PÉ BAIXO (≤ 50 mm) ÷ CORPO, por intervalo (%): {todas}\n");
    rel.Append($"RESULTADO: razão {(float.IsNaN(med) ? "-" : (100f * med).ToString("F0", CI))} % em {rz.Count} intervalos; corpo {vc.ToString("F2", CI)} m/s; ritmo {rit.ToString("F3", CI)}; passos por segundo {(rit > 0f ? rit * 2f / 0.6667f : 0f).ToString("F1", CI)}; fotos {fotos}; clipe {(fReal.GetValue(alvo) as string ?? "-")}; quadros {n}; correndo de verdade (corpo > 3 m/s e clipe correr) {tCorrer.ToString("F1", CI)} s de jogo ({nCorrer} quadros)" + (tCorrer >= 1f ? " — CORREU" : " — NÃO CORREU DE VERDADE (menos de 1 s de jogo acima de 3 m/s em clipe correr): a razão NÃO vale") + "\n");
    System.IO.File.WriteAllText(PASTA + "jbr_" + tag + ".txt", rel.ToString()); rel = null; }
}
