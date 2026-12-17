// Pedido 11/12 item 9 (investigação dos entalhes): ARG = "px,py;px,py;..." em pixels da foto 1920x1080. Para cada pixel: raio da câmera do jogo até
// y = 0,15 (topo da guia) e até y = 0, e o raycast físico (collider atingido).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var cam = Camera.main; string r = $"tela {Screen.width}x{Screen.height} cam {cam.transform.position} | ";
  foreach (var s in "@ARG@".Split(';')) { var a = s.Split(','); float px = float.Parse(a[0]) * Screen.width / 1920f, py = (1080f - float.Parse(a[1])) * Screen.height / 1080f;
    var ray = cam.ScreenPointToRay(new Vector3(px, py, 0)); string Pl(float y) { float t = (y - ray.origin.y) / ray.direction.y; var p = ray.origin + ray.direction * t; return $"({p.x:F2};{p.z:F2})"; }
    string hit = Physics.Raycast(ray, out var h, 200f) ? $"{h.collider.name} {h.point.x:F2};{h.point.y:F3};{h.point.z:F2}" : "nada";
    r += $"[{s}] y0,15 {Pl(0.15f)} y0 {Pl(0f)} colisor {hit}; "; }
  return r; } }
