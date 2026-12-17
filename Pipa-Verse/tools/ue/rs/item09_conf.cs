// 29/10/2026 (item 9): confere (modo de edição) que o código novo compilou e mede o "plim" sintetizado
public static class Script { public static string Run() {
  var a = PipaVerse.Audio.SomPlim.Amostras(); float pk = 0; foreach (var x in a) pk = UnityEngine.Mathf.Max(pk, UnityEngine.Mathf.Abs(x));
  var t = typeof(PipaVerse.Pipa);
  return $"plim {a.Length} amostras ({a.Length / (float)PipaVerse.Audio.SomPlim.TAXA:0.00} s) pico {pk:0.00}; Pipa.Embolar={t.GetMethod("Embolar") != null} AoAparar={t.GetEvent("AoAparar") != null} CaudaFisica.PrepararPrender={typeof(PipaVerse.CaudaFisica).GetMethod("PrepararPrender") != null} Jogo.AoApararPipa={typeof(PipaVerse.Jogo).GetMethod("AoApararPipa", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic) != null}";
} }
