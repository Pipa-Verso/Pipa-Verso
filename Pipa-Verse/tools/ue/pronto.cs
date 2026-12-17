var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var pc = UnityEngine.Object.FindFirstObjectByType<PipaVerse.PoseCalculadaGenies>();
return "play=" + UnityEditor.EditorApplication.isPlaying + " jogador=" + (j != null) + " avatarGenies=" + (pc != null) + " t=" + UnityEngine.Time.time;
