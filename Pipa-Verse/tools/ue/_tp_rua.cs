var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.GetComponent<UnityEngine.CharacterController>();
cc.enabled = false; jog.transform.position = new UnityEngine.Vector3(4f, 0.2f, 56.5f); cc.enabled = true; return "ok";
