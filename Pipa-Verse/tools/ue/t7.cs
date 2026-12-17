var raiz = UnityEngine.GameObject.Find("ChaoIrregular");
var orig = new System.Collections.Generic.List<UnityEngine.MeshRenderer>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("ReeloCity").transform) { var r = t.GetComponent<UnityEngine.MeshRenderer>(); if (r != null && !r.enabled) orig.Add(r); }
raiz.SetActive(false); foreach (var r in orig) r.enabled = true;
Foto("antes_grama", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105));
Foto("antes_patamar", new UnityEngine.Vector3(-20, 7.4f, -20), new UnityEngine.Vector3(-26, 6, -28));
raiz.SetActive(true); foreach (var r in orig) r.enabled = false;
return "ok " + orig.Count;
