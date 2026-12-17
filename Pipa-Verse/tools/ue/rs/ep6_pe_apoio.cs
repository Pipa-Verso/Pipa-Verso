// 04/12/2026 (ep. 6, NPCs sem deslizar): SÓ NO PLAY, só leitura. Deslizar = o pé de APOIO andar no chão. Grava os dois pés de cada
// Personagem a até 400 m (menos o jogador) em 240 quadros; depois, em janelas de 0,25 s (a animação de longe só atualiza a cada
// ~4 quadros, então quadro a quadro dá pico falso) em que o MESMO pé é o mais baixo em todas as amostras e está APOIADO, mede o
// deslocamento no plano. Grava pe_apoio.txt.
// 04/12/2026 (v2, diagnóstico ep6_pe_caso): o medidor v1 tinha 3 artefatos —
//  (1) "apoiado" = a ≤ 3 cm da MENOR altura de pé da gravação inteira: quem senta/levanta, sobe degrau ou anda em rampa tinha quase
//      nenhuma janela válida (0 janelas em 120 s nos 8 casos) e as poucas que sobravam eram justamente as da troca de clipe;
//      agora apoiado = osso do pé (tornozelo) a ≤ 13 cm do CHÃO medido por raio sob ele (sola a ≤ ~3 cm);
//  (2) salto (troca de clipe sem mistura com a raiz mudando de referencial: um quadro com o pé 20–75 cm adiante) contava como
//      "deslize a 2–3 m/s": agora é SALTO à parte (≥ 70 % do deslocamento num único passo de amostra e esse passo > 5 cm);
//  (3) o clipe gravado era o do começo da janela (a troca vinha rotulada com o clipe antigo, ex. "idle_peso" no começo do sentar):
//      agora vai o clipe no passo maior. DESLIZA real = ≥ 2 janelas seguidas acima de 0,25 m/s sem salto.
//  Na tela: renderer.isVisible (o Unity desenhou neste quadro) E dentro do frustum da Camera.main.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Medir()); return "medindo 240 quadros → pe_apoio.txt"; }
  static Transform Osso(PipaVerse.Personagem p, HumanBodyBones b, string nome) { var a = p.Animator != null ? p.Animator : p.GetComponentInChildren<Animator>();
    Transform t = a != null && a.isHuman ? a.GetBoneTransform(b) : null; if (t != null) return t;
    foreach (var x in p.GetComponentsInChildren<Transform>()) { var n = x.name.ToLowerInvariant(); if (n.Contains(nome) && !n.Contains("toe") && !n.Contains("twist")) return x; } return null; }
  struct A { public float t; public Vector3 L, R, raiz, Ll, Rl; public float chL, chR; public string c; public bool vis; }
  const float APOIO_TORNOZELO = 0.13f, LIMITE = 0.25f, JANELA = 0.25f, SALTO_M = 0.05f, SALTO_FRACAO = 0.7f;
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 2f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN; }
  static Vector3 Plano(Vector3 v) { v.y = 0; return v; }
  static IEnumerator Medir() {
    var cam = Camera.main; var jog = PipaVerse.Jogador.Atual;
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && (jog == null || p.gameObject != jog.gameObject) && p.name != "Jogador" && (p.transform.position - cam.transform.position).magnitude < 400f).ToList();
    var pes = new Dictionary<PipaVerse.Personagem, Transform[]>(); var ocultosD = new List<float>();
    foreach (var p in ps) { if (!p.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy)) { ocultosD.Add((p.transform.position - cam.transform.position).magnitude); continue; } var l = Osso(p, HumanBodyBones.LeftFoot, "leftfoot"); var r = Osso(p, HumanBodyBones.RightFoot, "rightfoot"); if (l != null && r != null) pes[p] = new[] { l, r }; }
    var reg = pes.ToDictionary(kv => kv.Key, kv => new List<A>()); var ini = pes.ToDictionary(kv => kv.Key, kv => kv.Key.transform.position);
    for (int q = 0; q < 240; q++) { yield return new WaitForEndOfFrame(); var planos = GeometryUtility.CalculateFrustumPlanes(cam);
      foreach (var kv in pes) if (kv.Key != null) { var L = kv.Value[0].position; var R = kv.Value[1].position;
        reg[kv.Key].Add(new A { t = Time.time, L = L, R = R, raiz = kv.Key.transform.position, Ll = kv.Key.transform.InverseTransformPoint(L), Rl = kv.Key.transform.InverseTransformPoint(R), chL = Chao(L), chR = Chao(R), c = kv.Key.ClipeReal ?? kv.Key.Animacao ?? "-", vis = kv.Key.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && r.isVisible && GeometryUtility.TestPlanesAABB(planos, r.bounds)) }); } }
    var sb = new StringBuilder(); int nD = 0, nS = 0, andando = 0, janelas = 0, visiveis = 0, nVisD = 0, nVisS = 0, nPertoD = 0;
    foreach (var kv in reg) { var p = kv.Key; var a = kv.Value; if (p == null || a.Count < 10) continue; bool visivel = a.Count(x => x.vis) > a.Count / 2; bool perto = (p.transform.position - cam.transform.position).magnitude < 60f; if (visivel) visiveis++;
      bool anda = Plano(p.transform.position - ini[p]).magnitude > 0.5f; if (anda) andando++;
      // apoio relativo ao CHÃO e à altura de apoio do próprio corpo: tornozelo ≤ (menor altura tornozelo-chão da gravação) + 3 cm
      float hMin = float.MaxValue; foreach (var x in a) { if (!float.IsNaN(x.chL)) hMin = Mathf.Min(hMin, x.L.y - x.chL); if (!float.IsNaN(x.chR)) hMin = Mathf.Min(hMin, x.R.y - x.chR); }
      float hApoio = Mathf.Min(APOIO_TORNOZELO, hMin + 0.03f);
      int tot = 0, seguidas = 0, maxSeguidas = 0, saltos = 0; float vmax = 0, saltoMax = 0, vRaiz = 0, vLocal = 0; string cl = "", clS = "";
      for (int i = 0; i < a.Count; i++) { int j = i; while (j < a.Count - 1 && a[j].t - a[i].t < JANELA) j++; if (a[j].t - a[i].t < 0.2f) break;
        bool esq = a[i].L.y <= a[i].R.y, ok = true;
        for (int k = i; k <= j && ok; k++) { var f = esq ? a[k].L : a[k].R; var o = esq ? a[k].R : a[k].L; float ch = esq ? a[k].chL : a[k].chR; ok = f.y <= o.y && !float.IsNaN(ch) && f.y - ch <= hApoio && (k == i || (Plano(a[k].raiz - a[k - 1].raiz).magnitude < 1f && Plano(f - (esq ? a[k - 1].L : a[k - 1].R)).magnitude < 1f)); }   // raiz ou pé pulando > 1 m num quadro = teletransporte (Reposicionar de missão / esqueleto levado por outro sistema), não deslize
        if (!ok) { seguidas = 0; continue; } tot++;
        float d = Plano((esq ? a[j].L : a[j].R) - (esq ? a[i].L : a[i].R)).magnitude, v = d / (a[j].t - a[i].t);
        float passoMax = 0; int kMax = i; for (int k = i; k < j; k++) { float s = Plano((esq ? a[k + 1].L : a[k + 1].R) - (esq ? a[k].L : a[k].R)).magnitude; if (s > passoMax) { passoMax = s; kMax = k + 1; } }
        if (v <= LIMITE) { seguidas = 0; continue; }
        if (passoMax > SALTO_M && passoMax >= SALTO_FRACAO * d) { saltos++; seguidas = 0; if (passoMax > saltoMax) { saltoMax = passoMax; clS = a[kMax - 1].c + "→" + a[kMax].c; } continue; }
        seguidas++; maxSeguidas = Mathf.Max(maxSeguidas, seguidas); if (v > vmax) { vmax = v; cl = a[kMax].c; float dtj = a[j].t - a[i].t; vRaiz = Plano(a[j].raiz - a[i].raiz).magnitude / dtj; vLocal = Plano(esq ? a[j].Ll - a[i].Ll : a[j].Rl - a[i].Rl).magnitude / dtj; } }
      janelas += tot; var an = p.GetComponentInChildren<Animator>(); string cab = $"{(visivel ? "[NA TELA] " : "[fora] ")}{(perto ? "[<60 m] " : "")}cull={(an != null ? an.cullingMode.ToString() : "-")} {p.name}{(anda ? " (andando)" : "")}";
      if (maxSeguidas >= 2) { nD++; if (visivel) nVisD++; if (perto) nPertoD++; sb.AppendLine($"  DESLIZA {cab}: {maxSeguidas} janelas seguidas de {tot} de apoio, pé a {vmax:0.00} m/s com '{cl}' (raiz {vRaiz:0.00} m/s, pé no referencial da raiz {vLocal:0.00} m/s)"); }
      else if (maxSeguidas == 1) sb.AppendLine($"  isolada {cab}: 1 janela de {tot} a {vmax:0.00} m/s com '{cl}' (não conta: < 2 seguidas)");
      if (saltos > 0) { nS++; if (visivel) nVisS++; sb.AppendLine($"  SALTO {cab}: {saltos} janelas, pé pulou {saltoMax * 100f:0} cm num passo em '{clS}'"); } }
    string oc = ocultosD.Count > 0 ? $"; ocultos sem malha visível: {ocultosD.Count}, a {ocultosD.Min():0}–{ocultosD.Max():0} m" : "";
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/pe_apoio.txt",
      System.DateTime.Now.ToString("HH:mm:ss") + $" medidos {pes.Count} de {ps.Count}{oc}; andando {andando}, janelas de apoio {janelas} (tornozelo ≤ altura de apoio do corpo + 3 cm, chão por raio). DESLIZA (≥ 2 janelas seguidas > {LIMITE:0.00} m/s, sem salto): {nD} (na tela {nVisD} de {visiveis} visíveis; < 60 m {nPertoD}). SALTO (pé pula > {SALTO_M * 100f:0} cm num passo): {nS} (na tela {nVisS})" + System.Environment.NewLine + sb); } }
