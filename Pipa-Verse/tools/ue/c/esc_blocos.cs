// desliga as caixas do mapa antigo que ficam sob as escadarias modeladas (EscadasBlender/Escada_*)
var sb = new System.Text.StringBuilder(); int n = 0;
var raiz = UnityEngine.GameObject.Find("EscadasBlender");
var cols = UnityEngine.GameObject.Find("Colisao").GetComponentsInChildren<UnityEngine.BoxCollider>(true);
foreach (var mc in raiz.GetComponentsInChildren<UnityEngine.MeshCollider>(true))
{
  if (!mc.name.StartsWith("Escada_")) continue;
  var b = mc.bounds; b.Expand(new UnityEngine.Vector3(0.1f, 0.2f, 0.1f));
  int k = 0;
  foreach (var c in cols)
  {
    var cb = c.bounds;
    if (cb.size.x > 20f || cb.size.z > 20f) continue;
    if (UnityEngine.Mathf.Min(cb.size.x, cb.size.z) > 0.75f) continue;          // degrau de bloco (fino na direção do lance)
    if (!(b.Contains(cb.min) && b.Contains(cb.max))) continue;
    if (c.enabled) { c.enabled = false; k++; n++; }
  }
  sb.Append($"{mc.name}:{k} ");
}
UnityEngine.Physics.SyncTransforms();
return $"desligados={n} {sb}";
