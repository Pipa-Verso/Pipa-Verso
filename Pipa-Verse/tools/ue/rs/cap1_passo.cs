// 16/10/2026: um passo do Capítulo 1 para as fotos. Devolve FOTO:<nome> quando há cena nova para fotografar.
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script {
  static GameObject guarda;
  static string ultimo { get { G(); return guarda.transform.GetChild(0).name; } set { G(); guarda.transform.GetChild(0).name = value; } }
  static void G() { guarda = GameObject.Find("teste_cap1_ultimo"); if (guarda == null) { guarda = new GameObject("teste_cap1_ultimo"); new GameObject("").transform.SetParent(guarda.transform); } }
  public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "FIM sem jogo";
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j);
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", F).GetValue(j);
  var c = est.campanha; string onde = $"{c.missao}/{c.passo}";
  if (c.capitulosConcluidos.Contains("cap01")) return "FIM capítulo concluído";
  var TD = typeof(PipaVerse.Demo.Dialogo);
  var esc = Object.FindObjectsByType<PipaVerse.Historia.EscolhaUI>(FindObjectsSortMode.None).FirstOrDefault(e => e.Ativa);
  if (esc != null) {
    var chave = "esc" + onde; if (ultimo != chave) { ultimo = chave; return "FOTO:" + onde.Replace("/", "_") + "_escolha"; }
    typeof(PipaVerse.Historia.EscolhaUI).GetMethod("Escolher", F).Invoke(esc, new object[] { 0 }); return "escolheu 1ª " + onde; }
  if (dlg.Ativo) {
    var txt = (string)TD.GetField("textoCompleto", F).GetValue(dlg);
    if (dlg.Perguntando) { if (ultimo != "p" + txt) { ultimo = "p" + txt; return "FOTO:" + onde.Replace("/", "_") + "_pergunta"; } TD.GetMethod("Escolher", F).Invoke(dlg, new object[] { 1 }); return "pergunta 1"; }
    if (ultimo != txt) { ultimo = txt; return "FOTO:" + onde.Replace("/", "_") + "_fala"; }
    TD.GetMethod("Avancar", F).Invoke(dlg, null); TD.GetMethod("Avancar", F).Invoke(dlg, null); return "fala: " + txt.Replace("\"", "'");
  }
  // interativos da missão (conversar, assobiar, ler o vento, interagir)
  var it = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None)
    .Where(i => i.ativo && i.aoInteragir != null && (i.name.Contains("cap1_") || i.name.Contains("historia")) && !string.IsNullOrEmpty(i.rotulo)).OrderBy(i => i.name).FirstOrDefault();
  if (it != null) {
    var alvo = it.transform.position; var d = jog.Posicao - alvo; d.y = 0; if (d.magnitude > 1.6f) jog.Teleportar(alvo + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back) * 1.4f);
    var chave = "it" + it.name; if (ultimo != chave) { ultimo = chave; return "FOTO:" + onde.Replace("/", "_") + "_" + it.name; }
    it.aoInteragir(); return "interagiu " + it.name + " (" + it.rotulo + ")";
  }
  // ir / seguir o Digo: vai ao ponto do GPS (perto do Digo, que espera o jogador)
  var gps = (PipaVerse.UI.GpsMapa)T.GetField("gps", F).GetValue(j);
  if (gps.waypoints.Count > 0) {
    var w = gps.waypoints[0]; var mis = (PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j);
    var dg = mis.digo; var pos = w;
    if (dg != null && dg.gameObject.activeInHierarchy && (dg.transform.position - w).magnitude > 3f) pos = dg.transform.position + (w - dg.transform.position).normalized * -2f;
    if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) pos = hit.position;
    jog.Teleportar(pos + Vector3.up * 0.05f);
    var chave = "ir" + onde; if (ultimo != chave) { ultimo = chave; return "FOTO:" + onde.Replace("/", "_") + "_caminho"; }
    return "andando " + onde + " para " + w;
  }
  return "esperando " + onde;
} }
