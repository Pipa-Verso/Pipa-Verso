int n = 0, s = 0; string ex = "";
foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.Morador>(UnityEngine.FindObjectsSortMode.None)) { n++; var p = m.GetComponentInChildren<PipaVerse.Personagem>(); if (p != null && p.Animacao != null && p.Animacao.Contains("sentad")) { s++; if (ex.Length < 200) ex += m.name + "@" + m.transform.position.ToString("F0") + " "; } }
return "moradores " + n + ", sentados " + s + ": " + ex;
