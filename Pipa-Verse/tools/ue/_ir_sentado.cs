var m = System.Array.Find(UnityEngine.Object.FindObjectsByType<PipaVerse.Morador>(UnityEngine.FindObjectsSortMode.None), x => x.name == "Morador sentado");
var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.GetComponent<UnityEngine.CharacterController>();
var alvo = m.transform.position + m.transform.forward * 2.5f + UnityEngine.Vector3.up * 0.3f;
cc.enabled = false; jog.transform.position = alvo; cc.enabled = true;
return "jogador em " + alvo.ToString("F1");
