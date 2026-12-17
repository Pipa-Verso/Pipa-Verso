var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pl = j.GetComponent<PipaVerse.Planador>();
var v = (UnityEngine.Vector3)typeof(PipaVerse.Jogador).GetField("velH", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(j);
return $"y={j.transform.position.y:F2} ativo={pl.Ativo} anim={j.personagem.Animacao} vH={v.magnitude:F2} folgaE={pl.FolgaMaos[0]*1000:F1}mm folgaD={pl.FolgaMaos[1]*1000:F1}mm porOsso={pl.MaosPorOsso}";
