// 26/11/2026 (ANDAR_NPCS): PROVA DIRETA do pé de apoio — fotos com MARCADOR fixo no chão + o tornozelo no contato + qual vértice é a "sola".
// Só no Play de teste; não grava nada no jogo (o marcador é um cilindro sem colisor, destruído no fim; nenhuma câmera nova, nenhum RenderTexture).
// x = "<tag> <andar|correr> <cf> <segundos reais> <parte do nome ou JOGADOR>"
//   cf = passo de jogo fixo (Time.captureFramerate): 60 para andar (foto a cada 0,1 s de jogo = 6 quadros), 240 para correr (foto a cada quadro).
// O que faz, para UM personagem (o mais perto do jogador com esse nome; "JOGADOR" = o próprio):
//  1) VÉRTICE: assa as malhas do avatar (BakeMesh(true) × localToWorldMatrix, como o jogo) e diz qual é o vértice MAIS BAIXO: nome do renderer,
//     índice, altura em relação ao osso do pé mais próximo, distância a ele e os ossos/pesos desse vértice (é do calçado? tem peso no pé/dedo?).
//  2) CONTATO: grava por quadro os dois tornozelos e o corpo. Contato = tornozelo a ≤ 15 mm da altura mínima dele (medida no 1º segundo).
//     (a altura mínima é tomada nos primeiros 1 s de jogo andando ou 0,35 s correndo, e continua sendo atualizada)
//     Para cada contato: velocidade horizontal MÍNIMA do tornozelo (média de 2 quadros) ÷ velocidade do corpo. 0 % = pé parado no chão; 100 % = levado.
//  3) FOTOS: no primeiro toque depois do 1º segundo finca um MARCADOR (vareta vermelha de 1 cm, 30 cm de altura) no ponto do tornozelo e põe a câmera
//     do jogo PARADA NO MUNDO a 1,6 m de lado, na altura do pé; 8 fotos (a cada 0,1 s de jogo andando; a cada quadro correndo) em
//     production/qa/evidence/pedidos_2026-11-23/p04_npcs/jbm_<tag>_<n>.png, e anota quanto o tornozelo se afastou do marcador em cada foto.
// Saída: medidas/jbm_pe_<tag>.txt. Esconder o HUD antes (p04_hud esconder).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/", PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  static PipaVerse.Personagem alvo; static Transform corpo; static readonly Transform[] pe = new Transform[2]; static string tag, id; static bool correr; static int cf, quadro, ultimo;
  static double fim; static float t0; static readonly float[] ymin = { float.MaxValue, float.MaxValue }; static readonly bool[] alto = { false, false };
  static readonly List<Vector4>[] hist = { new List<Vector4>(), new List<Vector4>() }; static readonly List<Vector4> hc = new List<Vector4>();   // (x, y, z, tempo de jogo)
  static GameObject marcador; static Vector3 camPos, marcaP; static Quaternion camRot; static int fotos, ladoFoto = -1, proxFoto; static StringBuilder rel;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 5); if (a.Length < 5) return "uso: <tag> <andar|correr> <cf> <segundos> <nome|JOGADOR>";
    tag = a[0]; correr = a[1] == "correr"; cf = Mathf.Clamp(int.Parse(a[2]), 30, 240); float seg = float.Parse(a[3], CI); string filtro = a[4];
    var j = PipaVerse.Jogador.Atual; if (j == null || Camera.main == null) return "sem Jogador/câmera";
    alvo = null; if (filtro == "JOGADOR") alvo = j.personagem; else { float melhor = 80f * 80f;
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || p == j.personagem || p.Animator == null || !p.Animator.isHuman || !p.name.Contains(filtro)) continue;
        float d = (p.transform.position - j.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = p; } } }
    if (alvo == null || alvo.Animator == null) return "não achei \"" + filtro + "\" a até 80 m";
    // 26/11: nos MORADORES o Personagem anima o modelo-motor invisível e o corpo que se vê é OUTRO esqueleto (Avatar/PesNoChaoNpc: quadrilMotor).
    // Mede-se o esqueleto que tem malha ligada (o que aparece na tela); se não houver outro, o do Personagem.
    var an = alvo.Animator; string qual = "o do Personagem";
    { var v = EsqueletoVisivel(alvo); if (v != null && v != an) { an = v; qual = "o VISÍVEL (" + v.name + "), diferente do motor do Personagem (" + alvo.Animator.name + ")"; } } pe[0] = an.GetBoneTransform(HumanBodyBones.LeftFoot); pe[1] = an.GetBoneTransform(HumanBodyBones.RightFoot); corpo = filtro == "JOGADOR" ? j.transform : alvo.transform;
    if (pe[0] == null || pe[1] == null) return "o avatar de " + alvo.name + " não tem os ossos dos pés";
    rel = new StringBuilder($"alvo {alvo.name}; clipe real {Real()}; {(correr ? "correr" : "andar")}; passo de jogo 1/{cf} s; esqueleto medido: {qual}\n"); try { rel.Append(Vertice(an)); } catch (System.Exception x) { rel.Append("VÉRTICE: erro " + x.Message + "\n"); }
    for (int k = 0; k < 2; k++) { ymin[k] = float.MaxValue; alto[k] = false; hist[k].Clear(); } hc.Clear(); fotos = 0; ladoFoto = -1; quadro = 0; ultimo = -1; marcador = null;
    Time.captureFramerate = cf; t0 = Time.time; fim = EditorApplication.timeSinceStartup + seg; System.IO.File.Delete(PASTA + "jbm_pe_" + tag + ".txt");
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbm_pe", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "jbm_pe " + tag + ": " + alvo.name + ", " + (correr ? "correr" : "andar") + $", 1/{cf} s, {seg:F0} s";
  }
  static Animator EsqueletoVisivel(PipaVerse.Personagem p) { var proprio = p.Animator; Animator melhor = null; int mais = 0;
    foreach (var c in p.GetComponentsInChildren<Animator>(true)) { if (c == null || !c.isHuman || !c.gameObject.activeInHierarchy) continue; int n = 0;
      foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r != null && r.enabled && r.GetComponentInParent<Animator>() == c) n++;
      if (n > mais || (n == mais && n > 0 && c == proprio)) { mais = n; melhor = c; } }
    return melhor != null ? melhor : (proprio != null && proprio.isHuman ? proprio : null); }
  static string Real() { try { return fReal.GetValue(alvo) as string ?? "-"; } catch { return "?"; } }
  static string Vertice(Animator an) {
    var raiz = an.transform; Transform avo = raiz; while (avo.parent != null && avo.parent.GetComponentInParent<PipaVerse.Personagem>() != null) avo = avo.parent;
    var ossos = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }.Select(b => an.GetBoneTransform(b)).Where(t => t != null).ToArray();
    var bake = new Mesh(); float menor = float.MaxValue; SkinnedMeshRenderer rb = null; int vi = -1; Vector3 pw = Vector3.zero; int nr = 0;
    foreach (var r in alvo.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (r == null || !r.enabled || r.sharedMesh == null) continue; nr++;
      r.BakeMesh(bake, true); var m = r.transform.localToWorldMatrix; var vs = bake.vertices;
      for (int i = 0; i < vs.Length; i++) { var w = m.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; rb = r; vi = i; pw = w; } } }
    Object.DestroyImmediate(bake);
    if (rb == null) return "VÉRTICE: nenhuma malha com pele ativa sob " + alvo.name + "\n";
    Transform perto = null; float dp = float.MaxValue; foreach (var o in ossos) { float d = Vector3.Distance(o.position, pw); if (d < dp) { dp = d; perto = o; } }
    string pesos = "sem pesos"; var bw = rb.sharedMesh.boneWeights; var bs = rb.bones;
    if (bw != null && vi < bw.Length && bs != null) { var w = bw[vi]; System.Func<int, float, string> um = (b, p) => p > 0.01f && b < bs.Length && bs[b] != null ? bs[b].name + " " + p.ToString("F2", CI) + "; " : ""; pesos = um(w.boneIndex0, w.weight0) + um(w.boneIndex1, w.weight1) + um(w.boneIndex2, w.weight2) + um(w.boneIndex3, w.weight3); }
    return $"VÉRTICE MAIS BAIXO do avatar ({nr} malhas com pele): renderer \"{rb.name}\" (malha \"{rb.sharedMesh.name}\"), índice {vi}, em {pw:F3}; osso do pé mais próximo \"{(perto != null ? perto.name : "?")}\" a {dp * 1000f:F0} mm, vértice {(perto != null ? (pw.y - perto.position.y) * 1000f : 0f):F0} mm em relação à altura desse osso; pesos: {pesos}\n";
  }
  static void Cam() { var c = Camera.main; if (c != null && marcador != null) c.transform.SetPositionAndRotation(camPos, camRot); }
  static void Fim() { EditorApplication.update -= Tick; Application.onBeforeRender -= Cam; Time.captureFramerate = 0; if (marcador != null) Object.Destroy(marcador);
    // contato pelo tornozelo: mínimo da velocidade horizontal (2 quadros) ÷ velocidade do corpo, por contato
    var razoes = new List<float>(); float vcMed = 0f; int nvc = 0;
    for (int i = 1; i < hc.Count; i++) { float dt = hc[i].w - hc[i - 1].w; if (dt > 1e-5f) { vcMed += new Vector2(hc[i].x - hc[i - 1].x, hc[i].z - hc[i - 1].z).magnitude / dt; nvc++; } }
    vcMed = nvc > 0 ? vcMed / nvc : 0f;
    for (int k = 0; k < 2; k++) { var h = hist[k]; int i0 = -1;
      for (int i = 0; i <= h.Count; i++) { bool no = i < h.Count && h[i].y <= ymin[k] + 0.015f;
        if (no && i0 < 0) i0 = i; if (!no && i0 >= 0) { if (i - i0 >= 3) { float min = float.MaxValue; for (int q = i0 + 2; q < i; q++) { float dt = h[q].w - h[q - 2].w; if (dt > 1e-5f) min = Mathf.Min(min, new Vector2(h[q].x - h[q - 2].x, h[q].z - h[q - 2].z).magnitude / dt); } if (min < float.MaxValue && vcMed > 0.2f) razoes.Add(min / vcMed); } i0 = -1; } } }
    razoes.Sort(); string r = razoes.Count > 0 ? $"mediana {100f * razoes[razoes.Count / 2]:F0} % (menor {100f * razoes[0]:F0} %, maior {100f * razoes[razoes.Count - 1]:F0} %)" : "sem contato medido";
    rel.Append($"CONTATO PELO TORNOZELO: {razoes.Count} contatos; velocidade horizontal mínima do tornozelo no contato ÷ velocidade do corpo: {r}; corpo {vcMed:F2} m/s; clipe real no fim {Real()}; quadros {hc.Count}\n");
    rel.Append($"RESULTADO: {fotos} fotos com marcador; {razoes.Count} contatos" + (razoes.Count > 0 ? $"; razão {100f * razoes[razoes.Count / 2]:F0}" : "") + "\n");
    System.IO.File.WriteAllText(PASTA + "jbm_pe_" + tag + ".txt", rel.ToString()); }
  static void Tick() {
    if (SessionState.GetString("jbm_pe", "") != id || !EditorApplication.isPlaying || alvo == null) { Fim(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount; quadro++;
    if (EditorApplication.timeSinceStartup > fim) { Fim(); return; }
    float t = Time.time; var pc = corpo.position; hc.Add(new Vector4(pc.x, pc.y, pc.z, t)); bool aquecido = t - t0 > (correr ? 0.35f : 0.6f);   // a 1/240 s por quadro o jogo anda ~0,1 s por segundo real
    for (int k = 0; k < 2; k++) { var p = pe[k].position; hist[k].Add(new Vector4(p.x, p.y, p.z, t));
      if (!aquecido) { if (p.y < ymin[k]) ymin[k] = p.y; continue; }
      if (p.y < ymin[k]) ymin[k] = p.y;
      if (p.y > ymin[k] + 0.04f) alto[k] = true;
      if (marcador == null && fotos == 0 && alto[k] && p.y <= ymin[k] + 0.012f && hc.Count > 3) {   // TOQUE: finca o marcador e para a câmera de lado
        var va = hc[hc.Count - 1] - hc[hc.Count - 3]; var dir = new Vector3(va.x, 0f, va.z); if (dir.sqrMagnitude < 1e-8f) continue; dir.Normalize();
        marcaP = new Vector3(p.x, ymin[k], p.z); marcador = GameObject.CreatePrimitive(PrimitiveType.Cylinder); marcador.name = "jbm_marcador"; var col = marcador.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
        marcador.transform.SetPositionAndRotation(marcaP + Vector3.up * 0.05f, Quaternion.identity); marcador.transform.localScale = new Vector3(0.01f, 0.15f, 0.01f);
        var mr = marcador.GetComponent<Renderer>(); if (mr != null) mr.material.color = Color.red;
        var lado = Vector3.Cross(Vector3.up, dir); var olho = marcaP + Vector3.up * 0.12f; camPos = olho + lado * 1.6f; if (Physics.Linecast(camPos, olho)) camPos = olho - lado * 1.6f;
        camRot = Quaternion.LookRotation(olho - camPos, Vector3.up); Application.onBeforeRender -= Cam; Application.onBeforeRender += Cam; ladoFoto = k; proxFoto = quadro + 1;
        rel.Append($"MARCADOR fincado no toque do pé {(k == 0 ? "esquerdo" : "direito")} em {marcaP:F3} (t = {t - t0:F3} s de jogo)\n"); }
      alto[k] = alto[k] && p.y > ymin[k] + 0.012f; }
    if (marcador != null && fotos < 8 && quadro >= proxFoto) { var p = pe[ladoFoto].position; fotos++; System.IO.Directory.CreateDirectory(FOTOS);
      ScreenCapture.CaptureScreenshot(FOTOS + "jbm_" + tag + "_" + fotos + ".png");
      rel.Append($"foto {fotos}: t = {t - t0:F3} s; tornozelo a {new Vector2(p.x - marcaP.x, p.z - marcaP.z).magnitude * 1000f:F0} mm do marcador (no plano), {(p.y - marcaP.y) * 1000f:F0} mm acima da altura do toque\n");
      proxFoto = quadro + (correr ? 1 : Mathf.Max(1, cf / 10));
      if (fotos >= 8) { Application.onBeforeRender -= Cam; Object.Destroy(marcador); marcador = null; } }
  }
}
