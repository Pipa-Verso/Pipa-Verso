int g = 0, c = 0; var r = UnityEngine.GameObject.Find("EscadasLaje"); foreach (var t in r.GetComponentsInChildren<UnityEngine.Transform>()) if (t.name == "guia") g++;
float esp = 0; foreach (var t in UnityEngine.GameObject.Find("EscadasFerro").GetComponentsInChildren<UnityEngine.BoxCollider>()) if (t.name == "c") { c++; esp = UnityEngine.Mathf.Max(esp, t.size.y); }
return "guias=" + g + " degraus_ferro=" + c + " maior_altura=" + esp;
