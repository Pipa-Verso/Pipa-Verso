using UnityEngine;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "ERRO: fora do Play";
    var c = new Vector3(-112f, 0f, -232f); float ag = PipaVerse.AguaMundo.Nivel(c).Value;
    var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "TESTE_plataforma_mergulho";
    b.transform.localScale = new Vector3(2f, 1f, 2f); b.transform.position = new Vector3(c.x, ag + 0.30f - 0.5f, c.z);
    Physics.SyncTransforms();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var pe = new Vector3(c.x, ag + 0.30f, c.z + 0.6f);                         // 0,4 m da quina norte, olhando para o norte (+z)
    j.Teleportar(pe); j.facing = PipaVerse.Tri.YawDe(Vector3.forward); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    Physics.SyncTransforms();
    bool ok = j.GetComponent<PipaVerse.Mergulho>().PodeDaBorda(out var o, out var a2);
    return $"plataforma topo {ag + 0.3f:F2} agua {ag:F2}; pode={ok} origem={o:F2}";
} }
