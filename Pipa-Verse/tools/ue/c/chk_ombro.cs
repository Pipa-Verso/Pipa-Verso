var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var an = j.personagem.Animator;
var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var av = (PipaVerse.Avatares.AvatarJogador)typeof(PipaVerse.Jogo).GetField("avatarJogador", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(jogo);
var c = an.GetBoneTransform(UnityEngine.HumanBodyBones.LeftShoulder);
var car = UnityEngine.Object.FindFirstObjectByType<PipaVerse.CarretelNaMao>();
return "animIgualVisivel=" + (an == av.AnimatorVisivel) + " clav=" + (c != null ? c.name : "NULO") + " carretel.jogador=" + (car != null && car.jogador != null) + " cars=" + UnityEngine.Object.FindObjectsByType<PipaVerse.CarretelNaMao>(UnityEngine.FindObjectsSortMode.None).Length;
