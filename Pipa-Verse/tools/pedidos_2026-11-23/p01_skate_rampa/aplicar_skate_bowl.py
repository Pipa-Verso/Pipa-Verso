# P01 25/11/2026 ~11:00 — SÓ SKATE (ordem do Eduardo: o pedido 1 é o skate; nada da bike). Correção do skate no BOWL, isolada da V8:
#  S2 (shape 6,3 mm no lábio do bowl, t=14,745/14,850): no quadro em que passa do lábio e no vert o Skate não confere o shape; o baixo do
#     shape (3 cm da parede) passa por baixo do coping (3,5 cm para fora). Prova offline: sim_v8_bowl_skate.py com a geometria exata do
#     gerador — V3 12,4 mm no quadro (102,6 mm pior na janela de 961 posições do vert) → varredura exata do baixo do shape (BoxCast por trecho,
#     até 4 passadas) 0,0 mm no quadro e 0,0 mm na janela.
#  S1 (roda enterrada 1,0–1,6 mm, 3 casos): os 4 quadros com roda enterrada são TODOS o quadro em que sai do modo rampa (CSV rampa 1 → 0);
#     nesse quadro a conferência das rodas depois do Move (Skate.AssentarDepoisDoMove, a mesma que zerou a funbox) não roda. Agora roda.
#  O que muda, e só isso:
#   - RampaSuperficie.TirarRodasDaMalha ganha o parâmetro opcional baixoTabua (padrão −1 = como antes; a bike não passa o parâmetro e
#     NÃO muda) e, com ele, a varredura exata do baixo do shape;
#   - Skate: no vert, o corpo passa por TirarRodasDaMalha com o baixo do shape (3 cm); ao sair da rampa, AssentarDepoisDoMove.
#  Nada em Pedalar.cs nem Bicicleta.cs. Desfazer: --desfazer (devolve a cópia guardada por esta aplicação).
import sys, shutil, datetime, os, glob
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
args = [a for a in sys.argv[1:] if a != "--desfazer"]
if len(args) >= 2: S, A = args[0], args[1]
if "--desfazer" in sys.argv:
    for nome in ("Skate.cs", "RampaSuperficie.cs"):
        cs = sorted(glob.glob(os.path.join(A, nome.replace(".cs", "_*_skbowl.cs"))))
        if not cs: sys.exit(f"ERRO: sem cópia de {nome}")
        shutil.copy(cs[-1], os.path.join(S, nome)); print("devolvido", nome, "←", os.path.basename(cs[-1]))
    sys.exit(0)
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M%S")

def editar(nome, trocas):
    F = os.path.join(S, nome); t = open(F, encoding="utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in t else "\n"
    for a, b in trocas:
        a = a.replace("\n", nl); b = b.replace("\n", nl)
        if t.count(a) != 1: sys.exit(f"ERRO {nome}: {t.count(a)}x {a[:80]!r}")
        t = t.replace(a, b)
    return F, t

F1, t1 = editar("RampaSuperficie.cs", [
 ("        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r)\n",
  "        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r, float baixoTabua = -1f)\n"),
 ("                if (desl.sqrMagnitude < 1e-8f) break;\n                origem += desl;\n            }\n            return origem;\n        }\n",
  "                if (desl.sqrMagnitude < 1e-8f) break;\n                origem += desl;\n            }\n"
  "            if (baixoTabua > 0f)                                                                // P01 skate/bowl: baixo do shape varrido EXATO (BoxCast por trecho: tail, meio, nose)\n"
  "            {\n"
  "                for (int pas = 0; pas < 4; pas++)\n"
  "                {\n"
  "                    float sobe = 0f;\n"
  "                    for (int s = 0; s < 3; s++)\n"
  "                    {\n"
  "                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;\n"
  "                        var pa = origem + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));\n"
  "                        var pb = origem + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));\n"
  "                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;\n"
  "                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);\n"
  "                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n"
  "                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }\n"
  "                    }\n"
  "                    if (sobe <= 0.0005f) break;\n"
  "                    origem += up * (sobe + 0.0005f);\n"
  "                }\n"
  "            }\n"
  "            return origem;\n        }\n"),
])
F2, t2 = editar("Skate.cs", [
 ("                    MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return;",
  "                    { float czV = board.CentroRodas.z, meV = board.EntreEixos * 0.5f; var baseV = lipRaiz + Vector3.up * rH - normalSolo * board.AlturaShape;   // P01 skate/bowl: no vert o shape sai da malha (coping)\n"
  "                      baseV = RampaSuperficie.TirarRodasDaMalha(baseV, rotSolo, czV - meV, czV + meV, board.RaioRoda, 0.03f); MoverJogador(baseV + normalSolo * board.AlturaShape); }\n"
  "                    dtAnim = dt; Colocar(); return;"),
 ("                naRampa = false;                                                              // de volta ao chão (e sem rampa logo à frente): física de sempre",
  "            { naRampa = false; planoDestino = false; AssentarDepoisDoMove(); }                    // de volta ao chão (P01 skate/bowl: rodas conferidas já neste quadro)"),
])
for F in (F1, F2): shutil.copy(F, os.path.join(A, os.path.basename(F).replace(".cs", "_" + H + "_skbowl.cs")))
open(F1, "w", encoding="utf-8", newline="").write(t1); open(F2, "w", encoding="utf-8", newline="").write(t2)
print("ok RampaSuperficie.cs + Skate.cs (skate no bowl)")
