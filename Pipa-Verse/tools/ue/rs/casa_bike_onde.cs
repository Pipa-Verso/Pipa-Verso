using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "BMX_Azul_inicio");
  var sala = GameObject.Find("Interiores").transform.Find("Interior_casa");
  var r = b.GetComponentsInChildren<Renderer>(); 
  return $"bike {b.transform.position} local {sala.InverseTransformPoint(b.transform.position)} ativa={b.gameObject.activeInHierarchy} renderers={r.Length} visiveis={r.Count(x => x.enabled)} escala={b.transform.lossyScale}"; } }
