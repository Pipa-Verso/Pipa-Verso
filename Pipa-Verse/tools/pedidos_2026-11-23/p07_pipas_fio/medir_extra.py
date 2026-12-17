# P07: acrescenta ao tools/ue/rs/p07_medir.cs a medida da pose de quem puxa (juntas + malha) e o enquadramento da rua.
import io
p = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/p07_medir.cs"
t = io.open(p, encoding="utf-8").read()
if "MedirPose" in t:
    raise SystemExit("já aplicado")

def tr(velho, novo):
    global t
    assert t.count(velho) == 1, velho[:80]
    t = t.replace(velho, novo)

tr("  static string fotoPuxando; static object rivalFoto; static double tFoto; static int fotosPuxando;\n",
"""  static string fotoPuxando; static object rivalFoto; static double tFoto; static int fotosPuxando;
  static double ultPose; static bool pularDt; static StringBuilder pose = new StringBuilder(); static int nPose, nPoseFora;
  static Dictionary<string, float> piorJunta = new Dictionary<string, float>(); static float piorBracoTronco, piorMaoCarretel;
""")
tr("log.Clear(); csv.Clear(); ev.Clear();",
   "log.Clear(); csv.Clear(); ev.Clear(); pose.Clear(); piorJunta.Clear(); nPose = nPoseFora = 0; piorBracoTronco = piorMaoCarretel = 0f; ultPose = 0;")
tr("float dt = Time.unscaledDeltaTime; if (t > 5) {",
   "float dt = Time.unscaledDeltaTime; if (pularDt) pularDt = false; else if (t > 5) {")
tr("""        string nm = (string)G(rivalFoto, "nome") + "_" + fotosPuxando;""",
"""        string nm = (string)G(rivalFoto, "nome") + "_" + fotosPuxando;
        var pux2 = G(b, "PuxandoDoFio"); if (pux2 is bool pb2 && pb2 && t - ultPose >= 0.25) { ultPose = t; MedirPose(rivalFoto, t); pularDt = true; }""")
tr("""          var de = pn.position - go.transform.position; de.y = 0; de = de.sqrMagnitude > 1 ? de.normalized : Vector3.forward;
          var ond = go.transform.position - de * 9f + Vector3.Cross(Vector3.up, de) * 5f;
          if (Physics.Raycast(ond + Vector3.up * 40f, Vector3.down, out var hh, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ond = hh.point + Vector3.up * 0.05f;
          jog.Teleportar(ond);""",
"""          var ond = PontoDaRua(pn.PontoPreso ?? pn.position, go.transform.position + Vector3.up * 1.2f, go.transform.position, 8f, 20f);
          jog.Teleportar(ond);""")
tr("""        var de = alvoF - jog.Posicao; de.y = 0; float dd = de.magnitude; de = dd > 1 ? de / dd : Vector3.forward;
        var ond = new Vector3(alvoF.x, 0, alvoF.z) - de * 16f;
        if (Physics.Raycast(ond + Vector3.up * 40f, Vector3.down, out var hh, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ond = hh.point + Vector3.up * 0.05f;
        jog.Teleportar(ond); log.AppendLine($"fim: jogador a 16 m do""",
"""        var ond = PontoDaRua(alvoF, null, alvoF, 6f, 22f);
        jog.Teleportar(ond); log.AppendLine($"fim: jogador na rua embaixo do""")
tr("""    sb.AppendLine("-- eventos:"); sb.Append(ev);""",
"""    sb.AppendLine($"-- pose de quem puxa a pipa do fio (geometria dos ossos, limites de tools/animacao/biomecanica.py): {nPose} amostras, {nPoseFora} com algo fora");
    foreach (var kv in piorJunta) sb.AppendLine($"   pior {kv.Key} = {kv.Value:F1}");
    sb.AppendLine($"   braço dentro do tronco (malha, pior) = {piorBracoTronco * 1000f:F1} mm; mão dentro do carretel (malha, pior) = {piorMaoCarretel * 1000f:F1} mm");
    sb.Append(pose);
    sb.AppendLine("-- eventos:"); sb.Append(ev);""")

EXTRA = io.open(r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medir_extra.cs.txt", encoding="utf-8").read()
t = t.rstrip()
assert t.endswith("}")
t = t[:-1] + EXTRA + "}\n"
io.open(p, "w", encoding="utf-8").write(t)
print("ok")
