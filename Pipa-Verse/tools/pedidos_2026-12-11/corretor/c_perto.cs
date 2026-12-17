// ARG "x;y;z;r": renderizadores cujo bounds fica a menos de r do ponto (nome, pai, materiais, centro)
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray(); var p = new Vector3(a[0], a[1], a[2]);
  return string.Join(" | ", Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.SqrDistance(p) < a[3] * a[3] && r.bounds.size.magnitude < 80f)
    .Select(r => $"{r.name}<{r.transform.parent?.name}> c={r.bounds.center:F1} s={r.bounds.size:F1} [{string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))}]")); } }
