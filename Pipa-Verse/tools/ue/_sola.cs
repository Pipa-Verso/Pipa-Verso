var a = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); var jog = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
float chao = UnityEngine.Physics.Raycast(jog.transform.position + UnityEngine.Vector3.up, UnityEngine.Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario) ? h.point.y : float.NaN;
string s = ""; foreach (var r in a.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>()) { var n = r.name.ToLower(); if (!(n.Contains("shoe") || n.Contains("tenis") || n.Contains("sapato") || n.Contains("feet") || n.Contains("sneaker"))) continue;
 var m = new UnityEngine.Mesh(); r.BakeMesh(m, true); float min = float.MaxValue; foreach (var v in m.vertices) { var w = r.transform.TransformPoint(v); if (w.y < min) min = w.y; } s += r.name + ": sola " + ((min - chao) * 1000f).ToString("F1") + " mm do chão, tamanho " + r.bounds.size.ToString("F3") + "; "; UnityEngine.Object.Destroy(m); }
return s == "" ? "nenhum calçado achado pelo nome" : s;
