// [17/10/2026] só lê: cena ativa, menu inicial, cidade e CasasNovas presentes em Play
using UnityEngine;
public static class Script { public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
  var c = GameObject.Find("ReeloCityBairros");
  return $"cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} menu={(m ? m.isActiveAndEnabled.ToString() : "-")} cidade={(c != null)} casas={(c && c.transform.Find("CasasNovas") ? c.transform.Find("CasasNovas").childCount : -1)} cam={(Camera.main ? Camera.main.transform.position.ToString() : "-")} t={Time.time:0}"; } }
