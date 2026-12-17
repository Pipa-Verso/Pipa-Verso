// T17 (29/10/2026): Play de teste. ARG "x;z;raio;pitch;recuo": põe o jogador no chão em x;z (recuo m para trás, contra as pipas) e
// vira a câmera do jogo para o meio das pipas voando a até "raio" m. Sem câmera nova, sem RenderTexture.
using UnityEngine; using System.Reflection; using System.Collections; using System.Globalization;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(';'); var c = new Vector3(P(a[0]), 0, P(a[1])); float raio = P(a[2]), pitch = P(a[3]), recuo = a.Length > 4 ? P(a[4]) : 0f; int grupo = a.Length > 5 ? int.Parse(a[5]) : -1;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) d.Cancelar();
    foreach (var hu in Object.FindObjectsByType<PipaVerse.UI.HudUI>(FindObjectsSortMode.None)) hu.EsconderInicio = true;
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", F).GetValue(m);
    if (grupo >= 0) { Vector3 sm = Vector3.zero; int q = 0; foreach (var e in lista) { if ((int)e.GetType().GetField("grupo").GetValue(e) != grupo) continue;
        var go = (GameObject)e.GetType().GetField("go").GetValue(e); if (go == null) continue; sm += go.transform.position; q++; } if (q > 0) { c = sm / q; c.y = 0; raio = 9999f; } }
    Vector3 soma = Vector3.zero; int n = 0;
    foreach (var e in lista) { var k = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e);
      if (k == null || k.state != PipaVerse.EstadoPipa.Voando) continue; if (grupo >= 0 && (int)e.GetType().GetField("grupo").GetValue(e) != grupo) continue;
      if (Vector2.Distance(new Vector2(k.position.x, k.position.z), new Vector2(c.x, c.z)) > raio) continue; soma += k.position; n++; }
    if (n == 0) return "nenhuma pipa no raio";
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fe = typeof(PipaVerse.Jogo).GetField("everLocked", F); if (fe != null) fe.SetValue(jg, true);   // tira o cartão "Clique para jogar" (só no teste)
    var centro = soma / n; var fr = centro - c; fr.y = 0; fr.Normalize();
    var p = c - fr * recuo;
    if (grupo >= 0) { float md = float.MaxValue; foreach (var e in lista) { if ((int)e.GetType().GetField("grupo").GetValue(e) != grupo) continue;
        var go = (GameObject)e.GetType().GetField("go").GetValue(e); if (go == null) continue; float dd = Vector3.Dot(go.transform.position - c, fr);
        if (dd < md) { md = dd; p = go.transform.position - fr * recuo + new Vector3(-fr.z, 0, fr.x) * 1.5f; } } }   // atrás da criança mais contra o vento (onde a molecada está = céu aberto)
    if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out var hh, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p = hh.point + Vector3.up * 0.05f;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j);
    jog.Teleportar(p); jog.Virar(PipaVerse.Tri.YawDe(fr));
    var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(fr.x, -fr.z)); rig.GetType().GetField("pitch", F).SetValue(rig, pitch);
    return $"jogador em {p:F1}, {n} pipas, meio delas {centro:F0} (altura {centro.y - p.y:F0} m acima)"; } }
