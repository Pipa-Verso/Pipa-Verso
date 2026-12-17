using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var cam = Camera.main; var sk = cam.GetComponent<Skybox>();
  var filhos = cam.GetComponentsInChildren<Renderer>(true).Select(r => r.name + ":" + r.sharedMaterial?.shader.name);
  var perto = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.bounds.Contains(cam.transform.position) && r.bounds.size.magnitude > 100f).Select(r => $"{r.name}[{r.sharedMaterial?.shader.name}:{r.sharedMaterial?.name} {r.bounds.size.magnitude:F0}m]");
  return $"clear {cam.clearFlags} skyboxComp {(sk ? sk.material?.name : "nenhum")} RenderSettings.sky {RenderSettings.skybox?.name} | filhos: {string.Join(",", filhos)} | envolvem a câmera: {string.Join(", ", perto.Take(10))}".Replace("\"", "'"); } }
