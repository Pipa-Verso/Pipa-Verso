var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
return "play=" + UnityEditor.EditorApplication.isPlaying + " jogador=" + (j != null) + (j != null ? " pos=" + j.Posicao : "");
