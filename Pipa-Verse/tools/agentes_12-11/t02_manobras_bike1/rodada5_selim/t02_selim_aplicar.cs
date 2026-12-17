// t02 rodada5-selim (13/11/2026) — sobe selim (Seat) + canote (Iron Bar) das 4 BMX para o selim novo (bike_genies_selim_APROVAR_2026-11-13.blend:
// selim 13,5 cm acima do original do Bike.blend pelo eixo do tubo = +5,5 cm sobre o atual; canote esticado no próprio eixo a partir da base).
// Valores = matriz do Blender convertida para o Unity (x→-x, y→-z, z→y), TRS exato (erro 0 mm). Só mexe nos 4 prefabs Objetos/BMX/BMX_<cor>.prefab
// (as cenas não têm override de Seat/Iron Bar: conferido em Cenas/ReeloCity.unity e Gerado/Cidade/ReeloCity.unity). SÓ com a trava e fora do Play.
using UnityEditor; using UnityEngine; using System.Text;
public static class Script {
    static readonly (string cor, string peca, Vector3 pos, Quaternion rot, Vector3 esc)[] NOVO = {
        ("Azul", "Seat", new Vector3(0.0008278f, 0.8052865f, -0.1853756f), new Quaternion(-0.0395670f, 0.0000000f, 0.0000000f, 0.9992169f), new Vector3(0.0666536f, 0.0225725f, 0.1248823f)),
        ("Azul", "Iron Bar", new Vector3(0.0011224f, 0.4036148f, -0.0330845f), new Quaternion(-0.1653957f, 0.0014854f, 0.0041277f, 0.9862176f), new Vector3(0.0245543f, 0.6581572f, 0.0245543f)),
        ("Vermelha", "Seat.001", new Vector3(0.0003264f, 0.8052865f, -0.1853756f), new Quaternion(-0.0395670f, 0.0000000f, 0.0000000f, 0.9992169f), new Vector3(0.0666536f, 0.0225725f, 0.1248823f)),
        ("Vermelha", "Iron Bar.001", new Vector3(0.0006213f, 0.4036148f, -0.0330845f), new Quaternion(-0.1653957f, 0.0014854f, 0.0041277f, 0.9862176f), new Vector3(0.0245543f, 0.6581572f, 0.0245543f)),
        ("Lilas", "Seat.002", new Vector3(0.0017145f, 0.8052865f, -0.1853756f), new Quaternion(-0.0395670f, 0.0000000f, 0.0000000f, 0.9992169f), new Vector3(0.0666536f, 0.0225725f, 0.1248823f)),
        ("Lilas", "Iron Bar.002", new Vector3(0.0020091f, 0.4036148f, -0.0330845f), new Quaternion(-0.1653957f, 0.0014854f, 0.0041277f, 0.9862176f), new Vector3(0.0245543f, 0.6581572f, 0.0245543f)),
        ("Preta", "Seat.003", new Vector3(0.0021796f, 0.8052865f, -0.1853756f), new Quaternion(-0.0395670f, 0.0000000f, 0.0000000f, 0.9992169f), new Vector3(0.0666536f, 0.0225725f, 0.1248823f)),
        ("Preta", "Iron Bar.003", new Vector3(0.0024740f, 0.4036148f, -0.0330845f), new Quaternion(-0.1653957f, 0.0014854f, 0.0041277f, 0.9862176f), new Vector3(0.0245543f, 0.6581572f, 0.0245543f)),
    };
    static Transform Achar(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var r = Achar(c, n); if (r) return r; } return null; }
    public static string Run() {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "NAO: play/compilando";
        var sb = new StringBuilder();
        foreach (var cor in new[] { "Azul", "Vermelha", "Lilas", "Preta" }) {
            string p = $"Assets/PipaVerse/Objetos/BMX/BMX_{cor}.prefab"; var raiz = PrefabUtility.LoadPrefabContents(p);
            try {
                foreach (var n in NOVO) {
                    if (n.cor != cor) continue; var t = Achar(raiz.transform, n.peca);
                    if (t == null) { sb.Append($"FALTA {cor}/{n.peca}; "); continue; }
                    sb.Append($"{cor}/{n.peca}: y {t.localPosition.y:F4}->{n.pos.y:F4} esc.y {t.localScale.y:F4}->{n.esc.y:F4}; ");
                    t.localPosition = n.pos; t.localRotation = n.rot; t.localScale = n.esc;
                }
                PrefabUtility.SaveAsPrefabAsset(raiz, p);
            } finally { PrefabUtility.UnloadPrefabContents(raiz); }
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}
