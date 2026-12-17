// 26/11/2026 (ANDAR_NPCS): VELOCIDADE NATURAL dos clipes de andar e correr do jogador, medida NO CLIPE — determinístico, SEM Play (modo de edição).
// Clipes: Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim e correr.anim (os mesmos AnimationClip que o Personagem toca).
// Esqueleto: Resources/AvatarProprio/EsqueletoAvatar.prefab (Animator humanoide), instanciado escondido, escala 1, destruído no fim. Nada é gravado.
// 240 amostras por ciclo com AnimationClip.SampleAnimation; posições RELATIVAS À RAIZ do objeto (+Z = frente).
// v2 (06:55, depois da 1ª rodada: andar 2,320 válido; correr inválido — "≤ 15 mm do mínimo" só achava 4 % do ciclo):
//  (1) TABELA por fase, a cada 2,5 % do ciclo, dos dois pés: altura do tornozelo e do dedo acima do próprio mínimo, o ponto mais baixo do pé (mín. dos
//      dois) e a velocidade PARA TRÁS do tornozelo e do dedo — para ler o apoio a olho;
//  (2) APOIO = o maior trecho contíguo (o ciclo é fechado) em que o ponto mais baixo do pé está no quartil inferior da faixa dele E sobe/desce a
//      menos de 0,3 m/s; N1 = MEDIANA da velocidade para trás do PONTO DE CONTATO (o osso mais baixo em cada amostra: calcanhar no começo, dedo
//      no fim) nesse trecho; os dois pés têm de concordar em ±10 %, senão "SEM VEREDITO";
//  (3) conferência independente: N2 = 2 × (excursão do ponto de contato no apoio + N1 × tempo de voo do passo) ÷ ciclo (se o apoio passa de meio
//      ciclo, como no andar, N2 = excursão ÷ tempo de apoio); e o movimento de raiz embutido no clipe (AnimationClip.averageSpeed/apparentSpeed);
//  (4) CONTA FECHADA do correr: jogador a 5,5 m/s (escala 1), NPC a 5,0 m/s (escala 0,89) e um caso a 3,5 m/s (abaixo do teto), hoje (2,12 e teto
//      2,2) × com N.
// Saída: tools/pedidos_2026-11-23/p04_npcs/medidas/natural_clipes.txt (e o resumo no retorno).
using UnityEngine; using UnityEditor; using System.Globalization; using System.Text; using System.Collections.Generic;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/natural_clipes.txt"; const int NA = 240;
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static string F(float v, string f = "F3") => float.IsNaN(v) ? "—" : v.ToString(f, CI);
  static float Mediana(List<float> v) { if (v.Count == 0) return float.NaN; v.Sort(); return v[v.Count / 2]; }
  public static string Run() {
    if (Application.isPlaying) return "só fora do Play (modo de edição)";
    var prefab = Resources.Load<GameObject>("AvatarProprio/EsqueletoAvatar"); if (prefab == null) return "não achei Resources/AvatarProprio/EsqueletoAvatar";
    var go = Object.Instantiate(prefab); go.hideFlags = HideFlags.HideAndDontSave; go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.transform.localScale = Vector3.one;
    var sb = new StringBuilder("VELOCIDADE NATURAL DOS CLIPES (medida no clipe, sem Play) v2 — " + System.DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "\n"); string resumo = "";
    try {
      var an = go.GetComponentInChildren<Animator>(true); if (an == null || an.avatar == null || !an.isHuman) return "o EsqueletoAvatar.prefab não tem Animator humanoide válido";
      var raiz = an.transform; var ts = new[] { an.GetBoneTransform(HumanBodyBones.LeftFoot), an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightFoot), an.GetBoneTransform(HumanBodyBones.RightToes) };
      if (ts[0] == null || ts[2] == null) return "o esqueleto não tem os ossos dos pés";
      sb.Append($"esqueleto: Resources/AvatarProprio/EsqueletoAvatar.prefab (avatar {an.avatar.name}, humanScale {F(an.humanScale)}); dedos: {(ts[1] != null && ts[3] != null ? "sim" : "NÃO (só tornozelo)")}; {NA} amostras por ciclo\n\n");
      float nAndar = float.NaN, nCorrer = float.NaN, durCorrer = 0f; bool correrOk = false;
      foreach (var nome in new[] { "andar_jogador", "correr" }) {
        var clip = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + nome); if (clip == null) { sb.Append(nome + ": clipe não achado em Resources/AnimacoesJogadorGenies\n"); continue; }
        float len = clip.length, dt = len / NA; var pos = new Vector3[4][]; for (int b = 0; b < 4; b++) pos[b] = new Vector3[NA];
        for (int k = 0; k < NA; k++) { clip.SampleAnimation(an.gameObject, k * dt); for (int b = 0; b < 4; b++) pos[b][k] = ts[b] != null ? raiz.InverseTransformPoint(ts[b].position) : new Vector3(0f, 99f, 0f); }
        // por pé: alturas acima do próprio mínimo, ponto mais baixo, velocidades para trás
        var ha = new float[2][]; var hd = new float[2][]; var h = new float[2][]; var va = new float[2][]; var vd = new float[2][]; var vc = new float[2][]; var vy = new float[2][];
        for (int p = 0; p < 2; p++) { var a = pos[p * 2]; var d = pos[p * 2 + 1]; bool temDedo = ts[p * 2 + 1] != null; float ma = float.MaxValue, md = float.MaxValue;
          for (int k = 0; k < NA; k++) { ma = Mathf.Min(ma, a[k].y); if (temDedo) md = Mathf.Min(md, d[k].y); }
          ha[p] = new float[NA]; hd[p] = new float[NA]; h[p] = new float[NA]; va[p] = new float[NA]; vd[p] = new float[NA]; vc[p] = new float[NA]; vy[p] = new float[NA];
          for (int k = 0; k < NA; k++) { ha[p][k] = a[k].y - ma; hd[p][k] = temDedo ? d[k].y - md : 99f; h[p][k] = Mathf.Min(ha[p][k], hd[p][k]); }
          for (int k = 0; k < NA; k++) { int k0 = (k + NA - 1) % NA, k1 = (k + 1) % NA; va[p][k] = -(a[k1].z - a[k0].z) / (2f * dt); vd[p][k] = temDedo ? -(d[k1].z - d[k0].z) / (2f * dt) : float.NaN;
            vc[p][k] = ha[p][k] <= hd[p][k] ? va[p][k] : vd[p][k]; vy[p][k] = (h[p][k1] - h[p][k0]) / (2f * dt); } }
        // (2) apoio: maior trecho contíguo (cíclico) no quartil inferior da faixa e |vy| < 0,3 m/s
        var n1 = new float[2]; var exc = new float[2]; var tap = new float[2]; var ini = new int[2]; var compr = new int[2]; var noAp = new bool[2][];
        for (int p = 0; p < 2; p++) { float faixa = 0f; for (int k = 0; k < NA; k++) faixa = Mathf.Max(faixa, h[p][k]); var ok = new bool[NA]; for (int k = 0; k < NA; k++) ok[k] = h[p][k] <= 0.25f * faixa && Mathf.Abs(vy[p][k]) < 0.3f;
          int melhorI = -1, melhorL = 0; for (int s = 0; s < NA; s++) { if (!ok[s] || ok[(s + NA - 1) % NA]) continue; int l = 0; while (l < NA && ok[(s + l) % NA]) l++; if (l > melhorL) { melhorL = l; melhorI = s; } }
          if (melhorI < 0 && ok[0]) { melhorI = 0; melhorL = NA; }
          noAp[p] = new bool[NA]; var vs = new List<float>(); float e = 0f; for (int q = 0; q < melhorL; q++) { int k = (melhorI + q) % NA; noAp[p][k] = true; vs.Add(vc[p][k]); e += vc[p][k] * dt; }
          n1[p] = Mediana(vs); exc[p] = e; tap[p] = melhorL * dt; ini[p] = melhorI; compr[p] = melhorL; }
        int voo = 0, duplo = 0; for (int k = 0; k < NA; k++) { if (!noAp[0][k] && !noAp[1][k]) voo++; if (noAp[0][k] && noAp[1][k]) duplo++; }
        var n2 = new float[2]; for (int p = 0; p < 2; p++) n2[p] = tap[p] >= len * 0.5f ? (tap[p] > 0f ? exc[p] / tap[p] : float.NaN) : 2f * (exc[p] + n1[p] * (len * 0.5f - tap[p])) / len;
        float N1 = (n1[0] + n1[1]) * 0.5f, N2 = (n2[0] + n2[1]) * 0.5f; bool concordam = n1[0] > 0.1f && n1[1] > 0.1f && Mathf.Abs(n1[0] - n1[1]) <= 0.10f * N1;
        var avg = clip.averageSpeed;
        sb.Append($"=== {nome} (Assets/PipaVerse/Resources/AnimacoesJogadorGenies/{nome}.anim): ciclo {F(len, "F4")} s; passos por segundo a ritmo 1: {F(2f / len, "F2")}\n");
        sb.Append($"   movimento de raiz embutido no clipe: averageSpeed ({F(avg.x, "F2")}; {F(avg.y, "F2")}; {F(avg.z, "F2")}) m/s, × humanScale = {F(avg.z * an.humanScale, "F2")} no eixo de avanço; apparentSpeed {F(clip.apparentSpeed, "F2")}; hasMotionCurves {clip.hasMotionCurves}; hasRootCurves {clip.hasRootCurves}; isHumanMotion {clip.isHumanMotion}\n");
        sb.Append("   fase % | ESQUERDO: tornozelo mm, dedo mm, mais baixo mm, v trás tornozelo, v trás dedo, apoio | DIREITO: idem\n");
        for (int r = 0; r < 40; r++) { int k = r * NA / 40; sb.Append($"   {F(100f * k / NA, "F1").PadLeft(5)} |");
          for (int p = 0; p < 2; p++) sb.Append($" {F(1000f * ha[p][k], "F0").PadLeft(4)} {F(1000f * hd[p][k], "F0").PadLeft(4)} {F(1000f * h[p][k], "F0").PadLeft(4)}  {F(va[p][k], "F2").PadLeft(6)} {F(vd[p][k], "F2").PadLeft(6)}  {(noAp[p][k] ? "APOIO" : "     ")} |");
          sb.Append('\n'); }
        sb.Append($"   APOIO (quartil inferior da altura e |vy| < 0,3 m/s): esquerdo de {F(100f * ini[0] / NA, "F0")} % por {F(100f * compr[0] / NA, "F0")} % do ciclo ({F(tap[0])} s); direito de {F(100f * ini[1] / NA, "F0")} % por {F(100f * compr[1] / NA, "F0")} % ({F(tap[1])} s); apoio duplo {F(100f * duplo / NA, "F0")} %; VOO {F(100f * voo / NA, "F0")} %\n");
        sb.Append($"   N1 (mediana da velocidade para trás do ponto de contato no apoio): esquerdo {F(n1[0])}, direito {F(n1[1])} -> {F(N1)} m/s — " + (concordam ? "os pés concordam (±10 %)" : "OS PÉS NÃO CONCORDAM (> 10 %): SEM VEREDITO") + "\n");
        sb.Append($"   N2 (conferência: 2 × (excursão no apoio + N1 × voo do passo) ÷ ciclo): esquerdo {F(n2[0])}, direito {F(n2[1])} -> {F(N2)} m/s; excursão do ponto de contato no apoio {F(exc[0])} / {F(exc[1])} m\n\n");
        if (nome == "andar_jogador") nAndar = N1; else { nCorrer = N1; durCorrer = len; correrOk = concordam; }
        resumo += $"{nome}: N1 {F(N1, "F2")} N2 {F(N2, "F2")} (apoio {F(100f * compr[0] / NA, "F0")}/{F(100f * compr[1] / NA, "F0")} %, voo {F(100f * voo / NA, "F0")} %{(concordam ? "" : ", PÉS NÃO CONCORDAM")}); "; }
      bool valido = nAndar >= 2.1f && nAndar <= 2.7f;
      sb.Append("VALIDAÇÃO pelo andar_jogador (o código usa 2,6; a 1ª rodada deu 2,320; o Play mede 1–3 % de deslize): N1 = " + F(nAndar) + (valido ? " — dentro de 2,1–2,7: MÉTODO VÁLIDO\n\n" : " — fora de 2,1–2,7: MÉTODO REPROVADO; a conta do correr abaixo NÃO deve ser usada\n\n"));
      if (!float.IsNaN(nCorrer) && nCorrer > 0.1f) { const float COD = 2.12f, TETO = 2.2f;
        sb.Append($"CONTA FECHADA DO CORRER (N = N1 = {F(nCorrer)}{(correrOk ? "" : " — SEM VEREDITO: os pés não concordam")}; o código usa NaturalGenies[\"correr\"] = 2,12, Personagem.cs:115; teto do ritmo 2,2, Jogador.cs:771 e PersonagemMovel.RITMO_CORRER_MAX)\n");
        foreach (var c in new[] { ("JOGADOR a 5,5 m/s, escala 1,00", 5.5f, 1f), ("NPC a 5,0 m/s, escala 0,89", 5.0f, 0.89f), ("abaixo do teto: 3,5 m/s, escala 1,00 (o correr entra acima de 3,1–3,2 m/s)", 3.5f, 1f) }) { float v = c.Item2, e = c.Item3;
          float pedido = v / (COD * e), usado = Mathf.Min(pedido, TETO), pe = usado * nCorrer * e, des = pe - v;
          float pedidoN = v / (nCorrer * e), usadoN = Mathf.Min(pedidoN, TETO), peN = usadoN * nCorrer * e, desN = peN - v;
          sb.Append($"   {c.Item1}:\n      HOJE: ritmo pedido {F(pedido, "F2")}, depois do teto {F(usado, "F2")} ({F(usado * 2f / durCorrer, "F1")} passos/s); pé no apoio {F(pe, "F2")} m/s; deslize {F(des, "F2")} m/s = {F(100f * des / v, "F0")} % (+ = o pé corre mais que o corpo)\n");
          sb.Append($"      COM NaturalGenies[\"correr\"] = {F(nCorrer, "F2")}: ritmo pedido {F(pedidoN, "F2")}, depois do teto {F(usadoN, "F2")} ({F(usadoN * 2f / durCorrer, "F1")} passos/s); pé {F(peN, "F2")} m/s; deslize {F(desN, "F2")} m/s = {F(100f * desN / v, "F0")} %" + (pedidoN > TETO ? $"; o ritmo ainda bate no teto: o teto que zera o deslize é {F(pedidoN, "F2")} ({F(pedidoN * 2f / durCorrer, "F1")} passos/s)" : "") + "\n"); }
        sb.Append($"   velocidade em que o teto 2,2 passa a valer HOJE: {F(TETO * COD, "F2")} m/s × escala; entre o limiar do correr e ela o ritmo é velocidade ÷ 2,12 e o pé anda N ÷ 2,12 = {F(nCorrer / COD, "F2")}× o corpo\n");
        resumo += valido ? (correrOk ? "conta do correr no arquivo" : "correr SEM VEREDITO (pés não concordam)") : "MÉTODO REPROVADO pela validação do andar"; }
    } finally { Object.DestroyImmediate(go); }
    System.IO.File.WriteAllText(SAIDA, sb.ToString());
    return "natural_clipes v2: " + resumo;
  }
}
