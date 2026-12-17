using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  return $"cena {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} | menu {PipaVerse.Demo.TelaAbertura.MenuAberto} | jogo {(j!=null)} prologo {(j!=null && j.EmPrologo)}"; } }
