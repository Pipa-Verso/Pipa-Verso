// item 11 (29/10): prova do "salvo entre sessões": grava o pref @ARG@, roda o Awake do ciclo (o que roda ao abrir o jogo)
// e devolve modo/hora; depois devolve o pref como estava (apaga se não existia).
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  const string K = "pipaverse.diaNoite"; bool tinha = PlayerPrefs.HasKey(K); int antes = PlayerPrefs.GetInt(K, 0);
  var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem ciclo";
  PlayerPrefs.SetInt(K, @ARG@);
  typeof(PipaVerse.CicloDiaNoite).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ci, null);
  string r = $"pref=@ARG@ -> modo={PipaVerse.CicloDiaNoite.Modo} hora={PipaVerse.CicloDiaNoite.Hora:0.00}";
  if (tinha) PlayerPrefs.SetInt(K, antes); else PlayerPrefs.DeleteKey(K); PlayerPrefs.Save();
  return r + $" | pref devolvido: {(PlayerPrefs.HasKey(K) ? PlayerPrefs.GetInt(K).ToString() : "(nenhum)")}";
} }
