// 29/10/2026 (gari da praça): mede e fotografa no Play. ARG:
//  "estado"                       -> quem toca os clipes, avatar visível, escala, mão×cabo na MALHA (mm)
//  "fotos <prefixo> <clipe> <vista> <q1,q2,..>" -> clipe = varrer|andar|atual; vista = frente|lado|cima|costas|corpo;
//                                    1ª pessoa colada nas mãos; print em cada quadro pedido do clipe + medida no .txt
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string ARG = "estado";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/fotos/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { o.GetType().GetField(n, F).SetValue(o, v); }

  static PipaVerse.VarredorPraca vp; static PipaVerse.Morador gari; static PipaVerse.Avatares.AvatarJogador av;
  static bool Achar() {
    gari = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(m => m.name.Contains("Gari varrendo"));
    if (gari == null) return false;
    vp = gari.GetComponent<PipaVerse.VarredorPraca>(); av = gari.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    return vp != null;
  }
  static Animator Visivel() => av != null ? av.AnimatorVisivel : null;

  // --- mão × cabo na malha
  class Parte { public SkinnedMeshRenderer smr; public List<int> vE = new List<int>(), vD = new List<int>(); public Mesh m = new Mesh(); }
  static List<Parte> partes; static float raioCabo; static Vector3 centroCaboLocal; static float yMinCabo, yMaxCabo;
  static void PrepararMalha() {
    var a = Visivel(); if (a == null) return; partes = new List<Parte>();
    foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      if (r.sharedMesh == null || !r.enabled) continue; var ossos = r.bones; var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue;
      var pa = new Parte { smr = r };
      bool Mao(int i, string lado) { var b = i >= 0 && i < ossos.Length ? ossos[i] : null; return b != null && b.name.StartsWith(lado + "Hand"); }
      for (int i = 0; i < bw.Length; i++) {
        var w = bw[i]; float e = 0, d = 0;
        void Soma(int bi, float ww) { if (Mao(bi, "Left")) e += ww; if (Mao(bi, "Right")) d += ww; }
        Soma(w.boneIndex0, w.weight0); Soma(w.boneIndex1, w.weight1); Soma(w.boneIndex2, w.weight2); Soma(w.boneIndex3, w.weight3);
        if (e > 0.3f) pa.vE.Add(i); if (d > 0.3f) pa.vD.Add(i);
      }
      if (pa.vE.Count + pa.vD.Count > 0) partes.Add(pa);
    }
  }
  static Transform malhaCabo;
  static void PrepararCabo(Transform vas) {
    // malha da vassoura (Object_2): o cabo é o eixo Z da própria malha, centro (-0,3668; 0,3916), de z=64,48 a 195,66, raio 2,3683 (unidades da malha)
    malhaCabo = vas.GetComponentsInChildren<MeshFilter>()[0].transform;
    centroCaboLocal = new Vector3(-0.3668f, 0.3916f, 0f); yMinCabo = 64.48f; yMaxCabo = 195.66f;
    raioCabo = (malhaCabo.TransformPoint(centroCaboLocal + new Vector3(2.3683f, 0, 0)) - malhaCabo.TransformPoint(centroCaboLocal)).magnitude;
  }
  // retorna (mais perto da superfície mm [neg = dentro], nº vértices >2 mm dentro, mais fundo mm)
  static Dictionary<string,float> porOsso = new Dictionary<string,float>();
  static string MaoCabo(bool esquerda, Transform vas, out float perto) {
    perto = 9f; int dentro = 0; float fundo = 0f; int n = 0;
    var a0 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMinCabo)); var a1 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMaxCabo));
    var ax = (a1 - a0); float La = ax.magnitude; ax /= La;
    foreach (var pa in partes) {
      var m = pa.smr.transform; var tr = m.localToWorldMatrix; var vv = pa.m.vertices;
      foreach (var i in esquerda ? pa.vE : pa.vD) {
        var p = tr.MultiplyPoint3x4(vv[i]); var d = p - a0; float t = Vector3.Dot(d, ax); if (t < 0 || t > La) continue; n++;
        float r = (d - ax * t).magnitude - raioCabo; if (r < perto) perto = r; if (r < -0.002f) { dentro++; if (-r > fundo) fundo = -r; var w = pa.smr.sharedMesh.boneWeights[i]; var bn = pa.smr.bones[w.boneIndex0].name.Replace("Bind",""); porOsso.TryGetValue(bn, out var o); porOsso[bn] = Mathf.Max(o, -r); }
      }
    }
    var rel = string.Join(",", porOsso.Select(kv => kv.Key + ":" + (kv.Value*1000).ToString("F0"))); porOsso.Clear(); return $"perto={perto * 1000:F1}mm dentro={dentro}/{n} fundo={fundo * 1000:F1}mm [{rel}]";
  }
  static string Medir() {
    var vas = (Transform)G(vp, "vassoura"); if (vas == null) return "sem vassoura";
    if (partes == null) PrepararMalha(); if (partes == null || partes.Count == 0) return "sem avatar visível";
    PrepararCabo(vas);
    foreach (var pa in partes) pa.smr.BakeMesh(pa.m, true);
    var e = MaoCabo(true, vas, out var pe); var d = MaoCabo(false, vas, out var pd);
    var atual = G(vp, "atual"); var nome = atual != null ? (string)G(atual, "recurso") : "?";
    float t = (float)G(vp, "tAtual");
    var a0 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMinCabo)); var a1 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMaxCabo));
    float ang = Vector3.Angle(a1 - a0, vas.up);
    return $"{nome} q{t * 30f:F1} | E {e} | D {d} | raioCabo={raioCabo * 1000:F1}mm cabo×Ypivô={ang:F1}° comprCabo={(a1-a0).magnitude:F3}";
  }

  static string Estado() {
    var sb = new StringBuilder();
    var anim = (Animator)G(vp, "anim"); var mao = (Animator)G(vp, "maoAnim"); var vis = Visivel();
    sb.Append($"gari={gari.name} pos={gari.transform.position} | anim(clipes)={(anim ? anim.name + " avatar=" + (anim.avatar ? anim.avatar.name : "-") + " enabled=" + anim.enabled : "null")}");
    sb.Append($" | maoAnim={(mao ? mao.name : "null")} | visivel={(vis ? vis.name + " avatar=" + (vis.avatar ? vis.avatar.name : "-") + " enabled=" + vis.enabled : "null")}");
    sb.Append($" | clipesNoVisivel={(anim != null && anim == vis)} escala={(float)G(vp, "escala"):F3}");
    var p = gari.GetComponent<PipaVerse.Personagem>(); sb.Append($" | Personagem.enabled={p.enabled} anima={(p.Animator ? p.Animator.name : "-")} clipe={p.Animacao}");
    // meshy visível?
    int meshy = 0; foreach (var r in gari.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled && (vis == null || !r.transform.IsChildOf(vis.transform))) meshy++;
    sb.Append($" | SMR fora do Genies ligados={meshy}");
    if (vis != null) { var q = vis.GetBoneTransform(HumanBodyBones.Hips); sb.Append($" | quadril={q.position.y - gari.transform.position.y:F3} raizEsc={vis.transform.lossyScale.x:F3}"); }
    sb.Append(" | " + Medir());
    return sb.ToString();
  }

  // --- fotos
  static string prefixo, vista; static List<int> quadros; static int iq; static double t0; static StringBuilder log; static int ultimoQ = -99; static int esperar;
  static PipaVerse.Jogador jog; static PipaVerse.CameraRig rig;
  static void Tick() {
    try {
      if (!Application.isPlaying || vp == null) { EditorApplication.update -= Tick; return; }
      var a = Visivel(); if (a == null) return;
      var mE = a.GetBoneTransform(HumanBodyBones.LeftHand).position; var mD = a.GetBoneTransform(HumanBodyBones.RightHand).position;
      var atual = G(vp, "atual"); bool varrendo = atual == G(vp, "varrer");
      var M = varrendo ? (mE + mD) * 0.5f : mD;
      var f = gari.transform.forward; var r = gari.transform.right; var up = Vector3.up;
      Vector3 olho = vista switch {
        "frente" => M + f * 0.55f - r * 0.05f + up * 0.30f,
        "lado"   => M - r * 0.60f + f * 0.20f + up * 0.25f,
        "cima"   => M + f * 0.25f - r * 0.20f + up * 0.55f,
        "costas" => M - f * 0.45f + r * 0.35f + up * 0.30f,
        "direita"=> M + r * 0.60f + f * 0.15f + up * 0.20f,
        _        => M + f * 2.4f - r * 0.6f + up * 0.6f,   // corpo inteiro
      };
      jog.Teleportar(olho - up * 1.62f);
      var dir = M - olho; rig.primeiraPessoa = true; rig.yaw = Mathf.Atan2(dir.x, -dir.z); rig.pitch = Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude);
      if (EditorApplication.timeSinceStartup - t0 < 1.5) return;
      if (esperar > 0) { esperar--; return; }
      float t = (float)G(vp, "tAtual"); int q = Mathf.RoundToInt(t * 30f);
      if (iq >= quadros.Count) { EditorApplication.update -= Tick; System.IO.File.WriteAllText(SAI + prefixo + ".txt", log.ToString()); return; }
      if (EditorApplication.timeSinceStartup - t0 > 90) { log.AppendLine("tempo esgotado"); EditorApplication.update -= Tick; System.IO.File.WriteAllText(SAI + prefixo + ".txt", log.ToString()); return; }
      if (Mathf.Abs(q - quadros[iq]) <= 1 && q != ultimoQ) {
        var nome = $"{prefixo}_{vista}_q{quadros[iq]:00}";
        ScreenCapture.CaptureScreenshot(SAI + nome + ".png");
        log.AppendLine(nome + " | " + Medir());
        ultimoQ = q; iq++; esperar = 2;
      }
    } catch (System.Exception e) { log?.AppendLine("ERRO " + e); EditorApplication.update -= Tick; System.IO.File.WriteAllText(SAI + prefixo + ".txt", log.ToString()); }
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (!Achar()) return "gari não achado";
    if (ARG == "estado") return Estado();
    if (ARG.StartsWith("fotos ")) {
      var a = ARG.Split(' '); prefixo = a[1]; var clipe = a[2]; vista = a[3]; quadros = a[4].Split(',').Select(int.Parse).ToList();
      var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); jog = (PipaVerse.Jogador)G(j, "jogador"); rig = (PipaVerse.CameraRig)G(j, "rig");
      if (clipe == "varrer" || clipe == "andar") {
        // trecho de teste: 0 = varrer (mureta leste), 2 = andar com a vassoura (abertura da escada)
        int tr = clipe == "varrer" ? 0 : 2; var rota = (System.Array)typeof(PipaVerse.VarredorPraca).GetField("Rota", F).GetValue(null);
        if ((int)G(vp, "trecho") != tr) {
          S(vp, "trecho", tr); var ini = (Vector3)G(rota.GetValue(tr), "a");
          typeof(PipaVerse.VarredorPraca).GetMethod("ComecarTrecho", F).Invoke(vp, new object[] { ini, true });
        }
      }
      iq = 0; ultimoQ = -99; esperar = 0; log = new StringBuilder(); t0 = EditorApplication.timeSinceStartup;
      EditorApplication.update -= Tick; EditorApplication.update += Tick;
      return "fotos " + prefixo + " " + vista + " " + string.Join(",", quadros);
    }
    return "ARG?";
  }
}
