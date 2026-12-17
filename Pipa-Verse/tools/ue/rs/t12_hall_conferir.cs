using UnityEngine; using System.Text;
// T12 (21/10/2026): só leitura — a porta segura o jogador? raios e cápsula do tamanho do jogador nas 3 portas, nas alturas 0,5..2,3 m
public static class Script { public static string Run() { var s = new StringBuilder(); Physics.SyncTransforms();
  foreach (var x in new[]{766.3f,767.0f,767.7f,769.3f,770.0f,770.7f,772.3f,773.0f,773.7f}) {
    s.Append($"x{x}: ");
    foreach (var y in new[]{0.45f,1.0f,1.6f,2.3f,2.6f}) { if (Physics.Raycast(new Vector3(x, y, 100.2f), Vector3.forward, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) s.Append($"y{y}->{h.collider.name.Replace("Hall_porta_vidro_","porta")}@{h.point.z:F2} "); else s.Append($"y{y}->LIVRE "); }
    s.Append("\n"); }
  // cápsula do jogador (raio 0,35, 1,8 m) varrida de fora para dentro em cada porta
  foreach (var x in new[]{767.0f,770.0f,773.0f}) {
    var p1 = new Vector3(x, 0.29f + 0.36f, 100.0f); var p2 = new Vector3(x, 0.29f + 1.8f - 0.36f, 100.0f);
    if (Physics.CapsuleCast(p1, p2, 0.35f, Vector3.forward, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) s.Append($"cápsula x{x}: para em z={100f + h.distance:F2} ({h.collider.name})\n"); else s.Append($"cápsula x{x}: ATRAVESSA\n");
  }
  // pontos de entrada/saída livres?
  foreach (var x in new[]{767.0f,770.0f,773.0f}) foreach (var z in new[]{100.6f,102.7f}) {
    bool livre = !Physics.CheckCapsule(new Vector3(x, 0.29f + 0.40f, z), new Vector3(x, 0.29f + 1.45f, z), 0.35f, ~0, QueryTriggerInteraction.Ignore);
    float chao = Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var hc, 3f, ~0, QueryTriggerInteraction.Ignore) ? hc.point.y : -99f;
    s.Append($"ponto ({x},{z}): livre={livre} chão={chao:F3}\n"); }
  return s.ToString(); } }
