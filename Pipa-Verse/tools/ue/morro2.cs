var sb = new System.Text.StringBuilder(); var cont = new System.Collections.Generic.Dictionary<string, int>(); var parcial = new System.Collections.Generic.Dictionary<string, string>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var b = r.bounds; string caminho = r.transform.parent ? r.transform.parent.name : "(raiz)"; string raiz = r.transform.root.name;
    string chave = raiz + "/" + caminho;
    if (b.max.z < -105f) cont[chave] = (cont.TryGetValue(chave, out var v) ? v : 0) + 1;
    else if (b.min.z < -105f) parcial[r.name] = raiz + " c=" + b.center.ToString("F0") + " t=" + b.size.ToString("F0");
}
foreach (var kv in cont) sb.Append(kv.Key + " x" + kv.Value + " ; ");
sb.Append(" || CRUZAM A FRONTEIRA (z=-100): ");
int n = 0; foreach (var kv in parcial) { if (n++ < 25) sb.Append(kv.Key + " [" + kv.Value + "] ; "); }
sb.Append(" total cruzam=" + parcial.Count);
var colis = 0; foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) { var bc = t.GetComponent<UnityEngine.Collider>(); if (bc && bc.bounds.max.z < -100f) colis++; }
sb.Append(" || colisores (Colisao) além de z=-100: " + colis);
return sb.ToString();
