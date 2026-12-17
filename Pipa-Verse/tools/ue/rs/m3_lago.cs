using UnityEngine; using System.Reflection;
// Jogador nadando na superfície, 4 m ao sul do carretel, de frente para ele.
public static class Script { public static string Run() {
    var c = GameObject.Find("CarretelLago_Missao3"); if (c == null) return "sem carretel";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    j.Teleportar(new Vector3(c.transform.position.x, 0.2f, c.transform.position.z - 4f));
    return "no lago; carretel em " + c.transform.position;
} }
