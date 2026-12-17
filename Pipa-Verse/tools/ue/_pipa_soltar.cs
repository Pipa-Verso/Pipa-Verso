var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.GetComponent<UnityEngine.CharacterController>();
cc.enabled = false; jog.transform.position = new UnityEngine.Vector3(4f, 0.2f, 56.5f); cc.enabled = true;
var p = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", fl).GetValue(j);
p.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando", fl).SetValue(j, true);
return "lancada estado=" + p.state;
