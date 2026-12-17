var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var m = typeof(PipaVerse.Jogo).GetMethod("PercursoPausa", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
m.Invoke(j, new object[] { false }); return "pausa fechar";
