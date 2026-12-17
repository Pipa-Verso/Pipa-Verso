using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  return $"play={Application.isPlaying} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} menu={PipaVerse.Demo.TelaAbertura.MenuAberto} jogo={(j!=null)} prologo={(j!=null&&j.EmPrologo)} lock={Cursor.lockState} visible={Cursor.visible} foco={Application.isFocused} t={Time.time:F1}"; } }
