// 11/11/2026 item4: diagnóstico da desmontagem do morador sentado (por que não sai) — SÓ LEITURA
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections;
public static class Script { public static string Run() { var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  var ng = Object.FindFirstObjectByType<PipaVerse.Avatares.NpcsGenies>(); if (ng == null) return "sem NpcsGenies";
  var t = typeof(PipaVerse.Avatares.NpcsGenies); var mo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(m => m.name == "Morador sentado");
  var montados = (IList)t.GetField("montados", bf).GetValue(ng); var fora = (IDictionary)t.GetField("foraDesde", bf).GetValue(ng); var fichas = (IDictionary)t.GetField("fichaDe", bf).GetValue(ng);
  bool emUso = (bool)t.GetMethod("EmUso", bf).Invoke(null, new object[] { mo, Camera.main });
  return $"Desmontar {PipaVerse.Avatares.NpcsGenies.Desmontar} montados {montados.Count} contém {montados.Contains(mo)} foraDesde {(fora.Contains(mo) ? fora[mo] : "-")} agora {Time.time:F0} ficha {fichas.Contains(mo)} emUso {emUso} desmontavel {t.GetMethod("Desmontavel", bf).Invoke(null, new object[] { mo.gameObject })} | comps: {string.Join(",", mo.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name))}"; } }
