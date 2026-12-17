if (!UnityEditor.EditorApplication.isPlaying) return "parado";
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var a = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
return "jogador=" + (j != null) + " avatar=" + (a != null && a.Pronto) + " anim=" + (j != null && j.personagem != null ? j.personagem.Animacao : "-") + " pos=" + (j != null ? j.Posicao.ToString() : "");
