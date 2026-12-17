// 19/11/2026 (T21): SÓ TESTE em Play, só memória — põe o chute no chão (aguardando aprovação, tools/pedidos_2026-11-19/t21_lutas/
// aguardando_aprovacao/pose_kb_chute_chao.json) no cache da PoseCalculadaGenies para provar a mecânica (alvo deitado + contato).
// Nada é gravado em Assets. @ARG@ = "por" ou "tirar" (tirar SEMPRE no fim: o cache é estático).
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { public static string Run() {
  const string NOME = "pose_kb_chute_chao"; var T = typeof(PipaVerse.PoseCalculadaGenies); var F = BindingFlags.NonPublic | BindingFlags.Static;
  var brutos = (IDictionary)T.GetField("brutos", F).GetValue(null); var cabs = (IDictionary)T.GetField("cabecalhos", F).GetValue(null);
  if ("@ARG@" == "tirar") { brutos.Remove(NOME); cabs.Remove(NOME); return "tirado; Quadros=" + PipaVerse.PoseCalculadaGenies.Quadros(NOME) + " (0 = sem o clipe)"; }
  if (!Application.isPlaying) return "fora do Play";
  var txt = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t21_lutas/aguardando_aprovacao/" + NOME + ".json");
  var tDados = T.GetNestedType("Dados", BindingFlags.NonPublic); var tCab = T.GetNestedType("Cabecalho", BindingFlags.NonPublic);
  var dados = JsonUtility.FromJson(txt, tDados); var cab = JsonUtility.FromJson(txt, tCab);
  var bruto = T.GetMethod("Converter", F).Invoke(null, new[] { dados });
  brutos[NOME] = bruto; cabs[NOME] = cab;
  foreach (var pc in Object.FindObjectsByType<PipaVerse.PoseCalculadaGenies>(FindObjectsSortMode.None)) { var c = (IDictionary)T.GetField("cache", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pc); c.Remove(NOME); }
  return "posto na memória; Quadros=" + PipaVerse.PoseCalculadaGenies.Quadros(NOME);
} }
