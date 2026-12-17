// 29/10/2026 — T08/T09/T18/T21/T22: provas NO PLAY (câmera do jogo, ScreenCapture; sem câmera nova, sem RenderTexture). ARG (separador ';'):
//  tp x;y;z;dx;dz | vista yawGraus;pitch;dist | foto caminho.png | hora h | andar dx;dz;seg | seq prefixo;n;intervalo | barb | estado
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
  static object G(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
  static float P(string s) => float.Parse(s.Trim(), IC);
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static PipaVerse.Jogador Jog => (PipaVerse.Jogador)G(J, "jogador");
  static string pre; static int n, i; static float dt; static double prox, fimAndar;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = ARG.Split(new[]{' '}, 2); string cmd = a[0], resto = a.Length > 1 ? a[1] : ""; var ps = resto.Split(';'); var jog = Jog;
    switch (cmd) {
      case "tp": { jog.Teleportar(new Vector3(P(ps[0]), P(ps[1]), P(ps[2]))); var d = new Vector3(P(ps[3]), 0, P(ps[4])); if (d.sqrMagnitude > 0) { d.Normalize(); jog.Virar(PipaVerse.Tri.YawDe(d)); S(G(J, "rig"), "yaw", Mathf.Atan2(d.x, -d.z)); } return "jogador em " + jog.Posicao.ToString("F2"); }
      case "tploja": { var T = GameObject.Find(ps[0]).transform; var w = T.TransformPoint(new Vector3(P(ps[1]), 0, P(ps[2])));
        if (Physics.Raycast(w + Vector3.up * 2f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) w = h.point;
        jog.Teleportar(w); var d = T.TransformDirection(new Vector3(P(ps[3]), 0, P(ps[4]))); d.y = 0; d.Normalize(); jog.Virar(PipaVerse.Tri.YawDe(d)); S(G(J, "rig"), "yaw", Mathf.Atan2(d.x, -d.z)); return "jogador em " + jog.Posicao.ToString("F2"); }
      case "limpa": { foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) d.Cancelar(); foreach (var hu in Object.FindObjectsByType<PipaVerse.UI.HudUI>(FindObjectsSortMode.None)) hu.EsconderInicio = true; return "limpo"; }
      case "grama": { var g = GameObject.Find("ReeloCityBairros/Bairro_Praca/GramaCurta_Campao"); if (!g) { foreach (var t in Resources.FindObjectsOfTypeAll<PipaVerse.VegetacaoChao>()) if (t.name == "GramaCurta_Campao") g = t.gameObject; } if (!g) return "sem grama"; g.SetActive(ps[0] == "on"); return "grama " + ps[0]; }
      case "ms": { descartados = 0; amostras = 0; somaMs = 0; maxMs = 0; lista.Clear(); EditorApplication.update -= Medir; EditorApplication.update += Medir; return "medindo"; }
      case "msres": return $"frames {amostras} media {somaMs / Mathf.Max(1, amostras):F2} ms max {maxMs:F1} ms | veg inst {PipaVerse.VegetacaoChao.UltInstancias} tris {PipaVerse.VegetacaoChao.UltTriangulos} lotes {PipaVerse.VegetacaoChao.UltLotes}";
      case "luz": { var sol = RenderSettings.sun; var o = new Vector3(P(ps[0]), 1f, P(ps[1])); string hit = "nada"; if (sol && Physics.Raycast(o, -sol.transform.forward, out var h, 500f, ~0, QueryTriggerInteraction.Ignore)) hit = h.collider.name + " a " + h.distance.ToString("F1") + " m";
        return $"sol {(sol ? sol.intensity.ToString("F2") + " cor " + sol.color + " sombra " + sol.shadows + " dir " + sol.transform.forward.ToString("F2") : "nenhum")} ambiente {RenderSettings.ambientMode} {RenderSettings.ambientLight} {RenderSettings.ambientIntensity:F2} fog {RenderSettings.fog} {RenderSettings.fogDensity:F4} | colisor entre o chão e o sol: {hit}"; }
      case "sairbarb": { var cg = Object.FindFirstObjectByType<PipaVerse.Demo.CriacaoGenies>(); if (!cg) return "sem tela"; typeof(PipaVerse.Demo.CriacaoGenies).GetMethod("AcaoBotaoSecundario", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(cg, null); return "sair"; }
      case "cadeira": { var c = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t => t.name == "cadeira_barbeiro" && t.parent && t.parent.name == "Interior_barbearia" && t.parent.parent && t.parent.parent.name == "Interiores"); return c ? "cadeira yaw " + c.eulerAngles.ToString("F1") + " jogador " + jog.Posicao.ToString("F2") : "sem cadeira"; }
      case "vista": { var rig = G(J, "rig"); S(rig, "yaw", P(ps[0]) * Mathf.Deg2Rad); S(rig, "pitch", P(ps[1])); S(rig, "distancia", P(ps[2])); return "vista ok"; }
      case "foto": ScreenCapture.CaptureScreenshot(resto.Trim()); return "print " + resto;
      case "hora": PipaVerse.CicloDiaNoite.DefinirHora(P(ps[0])); return "hora " + ps[0];
      case "andar": { PipaVerse.Jogo.DirTeste = new Vector3(P(ps[0]), 0, P(ps[1])).normalized * 0.6f; PipaVerse.Jogo.CorrerTeste = false; fimAndar = EditorApplication.timeSinceStartup + P(ps[2]); EditorApplication.update -= Parar; EditorApplication.update += Parar; return "andando"; }
      case "seq": { pre = ps[0]; n = int.Parse(ps[1]); dt = P(ps[2]); i = 0; prox = EditorApplication.timeSinceStartup; EditorApplication.update -= Seq; EditorApplication.update += Seq; return "sequência " + n; }
      case "barb": { var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", bf).Invoke(J, new object[] { "barbearia" }); typeof(PipaVerse.Jogo).GetMethod("AbrirLoja", bf).Invoke(J, new object[] { "barbearia" }); return "barbearia"; }
      case "estado": { var capa = GameObject.Find("CapaBarbeiro"); var c = capa ? capa.GetComponent<PipaVerse.Demo.CapaBarbeiroGravada>() : null; var rc = capa ? capa.GetComponentsInChildren<Renderer>().Count(r => r.enabled) : 0;
        return $"t={Time.time:F1} hora={PipaVerse.CicloDiaNoite.Hora:F2} pos={jog.Posicao:F2} pose={jog.PoseClipe} capa={(capa != null)} renderers_capa_ligados={rc} quadro={(c != null ? c.Quadro : -1):F1} fps~{1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):F0}"; }
    }
    return "comando?"; }
  static int descartados; static int amostras; static float somaMs, maxMs; static int ultFrame; static System.Collections.Generic.List<float> lista = new System.Collections.Generic.List<float>();
  static void Medir() { if (!Application.isPlaying || amostras >= 150) { EditorApplication.update -= Medir; bool ga = GameObject.Find("ReeloCityBairros/Bairro_Praca/GramaCurta_Campao") != null; System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T09/play/ms_log.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + ARG + " -> quadros " + amostras + " média " + (somaMs / Mathf.Max(1, amostras)).ToString("F2") + " ms máx " + maxMs.ToString("F1") + " ms mediana " + Mediana().ToString("F2") + " ms | descartados (grama no estado errado) " + descartados + " | grama ativa no fim=" + ga + "\n"); return; } if (Time.frameCount == ultFrame) return; ultFrame = Time.frameCount; bool atv = GameObject.Find("ReeloCityBairros/Bairro_Praca/GramaCurta_Campao") != null; if (atv != ARG.Contains("com")) { descartados++; return; } float ms = Time.unscaledDeltaTime * 1000f; lista.Add(ms); somaMs += ms; maxMs = Mathf.Max(maxMs, ms); amostras++; }
  static float Mediana() { if (lista.Count == 0) return 0; var c = new System.Collections.Generic.List<float>(lista); c.Sort(); return c[c.Count / 2]; }
  static void Parar() { if (Application.isPlaying && EditorApplication.timeSinceStartup < fimAndar) return; EditorApplication.update -= Parar; PipaVerse.Jogo.DirTeste = null; }
  static void Seq() { if (!Application.isPlaying) { EditorApplication.update -= Seq; return; } if (EditorApplication.timeSinceStartup < prox) return;
    var capa = GameObject.Find("CapaBarbeiro"); var c = capa ? capa.GetComponent<PipaVerse.Demo.CapaBarbeiroGravada>() : null; int rc = capa ? capa.GetComponentsInChildren<Renderer>().Count(r => r.enabled) : 0;
    ScreenCapture.CaptureScreenshot($"{pre}_{i:00}.png");
    System.IO.File.AppendAllText(pre + "_log.txt", $"{i:00} t={Time.time:F2} capa={(capa != null)} renderers_ligados={rc} quadro_capa={(c != null ? c.Quadro : -1):F1} quadro_pose={Jog.PoseQuadro:F1}\n");
    i++; prox = EditorApplication.timeSinceStartup + dt; if (i >= n) EditorApplication.update -= Seq; } }
