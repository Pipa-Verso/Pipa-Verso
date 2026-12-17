var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var p = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", fl).GetValue(j); var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var cam = UnityEngine.Camera.main.transform; var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", fl).GetValue(j);
float pitch = (float)typeof(PipaVerse.CameraRig).GetField("pitch", fl).GetValue(rig);
var rel = p.position - jog.transform.position;
return $"pipa alt={rel.y:F1} elev={UnityEngine.Mathf.Atan2(rel.y, new UnityEngine.Vector2(rel.x, rel.z).magnitude) * UnityEngine.Mathf.Rad2Deg:F0}° linha={p.lineLength:F1}/{p.maxLine:F0} estado={p.state} engate={(p.EngateEm != null ? p.EngateEm.owner : "-")} | cam acima do pé={cam.position.y - jog.transform.position.y:F2} m pitch={pitch:F2}";
