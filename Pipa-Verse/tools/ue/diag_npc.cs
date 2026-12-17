var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var f = typeof(PipaVerse.Jogo).GetField("moradores", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var lista = f.GetValue(jogo) as System.Collections.IList;
var infos = UnityEngine.Object.FindObjectsByType<PipaVerse.MoradorInfo>(UnityEngine.FindObjectsSortMode.None);
int comM = 0; foreach (var i in infos) if (i.GetComponent<PipaVerse.Morador>() != null) comM++;
return $"lista {lista.Count} infos {infos.Length} comMorador {comM} ligados={jogo.moradoresLigados} play={UnityEditor.EditorApplication.isPlaying}";
