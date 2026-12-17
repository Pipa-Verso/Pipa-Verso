PipaVerse.CicloDiaNoite.DefinirHora(22f);
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var m = typeof(PipaVerse.Jogo).GetMethod("AbrirNaCasa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
if (m == null) return "SEM AbrirNaCasa";
m.Invoke(j, new object[] { true }); return "guarda-roupa aberto";
