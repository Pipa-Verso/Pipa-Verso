var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); var de = j.Posicao; var para = new UnityEngine.Vector3(371f, 0f, 371.5f);
bool a = UnityEngine.AI.NavMesh.SamplePosition(de, out var ha, 30f, UnityEngine.AI.NavMesh.AllAreas); bool b = UnityEngine.AI.NavMesh.SamplePosition(para, out var hb, 60f, UnityEngine.AI.NavMesh.AllAreas);
var p = new UnityEngine.AI.NavMeshPath(); bool c = a && b && UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, UnityEngine.AI.NavMesh.AllAreas, p);
return $"amostraA {a} {ha.position} amostraB {b} {hb.position} calc {c} status {p.status} cantos {p.corners.Length}";
