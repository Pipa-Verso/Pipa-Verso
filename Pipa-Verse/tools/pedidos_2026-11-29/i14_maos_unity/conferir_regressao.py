# -*- coding: utf-8 -*-
"""Conferência de regressão POR CÓDIGO do item 14 (sem Unity, sem Play). Lê os .cs e os Resources do projeto e confere que:
 1. as 8 animações existem em Resources/pose_i14_*.json com os quadros da faixa NLA (61/31/17/49/31/37/37/121), 24 q/s, 58 ossos
    (52 + 6 ForeArmTwist) e são idênticas às convertidas do FBX aprovado (converter_poses.py);
 2. o carretel animado (Resources/Pipa/i14_carretel.json) tem os 8 takes com os mesmos quadros;
 3. as poses antigas substituídas foram APAGADAS (pose_empinar_lados, pose_recolher_pipa) e nenhum .cs as cita;
 4. o código liga cada animação ao momento da pipa (Jogo.PosePipa e EmpinarComoJogador) e não sobrou a varredura/toque/manivela;
 5. a torção por junta da cadeia antebraço → Twist1/2/3 é ≤ 36° (lei) e a biomecânica passa em todos os quadros (juntas_i14.json).
Saída: PASSA/FALHA por item."""
import os, re, json, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
QUADROS = {"pinca": 61, "recolher": 31, "puxada": 17, "girar": 49, "pegar_fio": 31, "lancamento": 37, "chegada": 37, "emenda": 121}
res = []


def ok(nome, cond, det=""):
    res.append((nome, bool(cond), det)); print(("PASSA " if cond else "FALHA ") + nome + (f" — {det}" if det else ""))


for tk, n in QUADROS.items():
    c = P + f"Resources/pose_i14_{tk}.json"
    if not os.path.exists(c): ok(f"pose_i14_{tk} existe", False); continue
    d = json.load(open(c)); ref = json.load(open(os.path.join(AQUI, "poses", f"pose_i14_{tk}.json")))
    ok(f"pose_i14_{tk}: {n} quadros, 24 q/s, 58 ossos, igual à conversão", d["quadros"] == n and d["fps"] == 24 and len(d["ossos"]) == 58 and d == ref)
car = json.load(open(P + "Resources/Pipa/i14_carretel.json"))
ok("carretel animado: 8 takes com os quadros certos", {t["nome"]: t["quadros"] for t in car["takes"]} == {"pose_i14_" + k: v for k, v in QUADROS.items()})
for velho in ("pose_empinar_lados", "pose_recolher_pipa"):
    ok(f"{velho}.json APAGADO", not os.path.exists(P + f"Resources/{velho}.json") and not os.path.exists(P + f"Resources/{velho}.json.meta"))
citacoes = []
for raiz, _, arqs in os.walk(P + "Scripts"):
    for a in arqs:
        if a.endswith(".cs"):
            t = open(os.path.join(raiz, a), encoding="utf-8-sig", errors="replace").read()
            if re.search(r'"pose_(empinar_lados|recolher_pipa)"', t): citacoes.append(a)
ok("nenhum .cs cita as poses antigas", not citacoes, ", ".join(citacoes))
car_cs = open(P + "Scripts/CarretelNaMao.cs", encoding="utf-8-sig").read()
jogo = open(P + "Scripts/Jogo.cs", encoding="utf-8-sig").read()
npc = open(P + "Scripts/EmpinarComoJogador.cs", encoding="utf-8-sig").read()
maos = open(P + "Scripts/MaosPipaPrimeiraPessoa.cs", encoding="utf-8-sig").read()
for k in ("ClipeEmpinar = \"pose_i14_pinca\"", "ClipeRecolher = \"pose_i14_recolher\"", "ClipePuxada = \"pose_i14_puxada\"", "ClipeGirar = \"pose_i14_girar\"",
          "ClipeLancamento = \"pose_i14_lancamento\"", "ClipeChegada = \"pose_i14_chegada\"", "ClipePegarFio = \"pose_i14_pegar_fio\"", "ClipeEmenda = \"pose_i14_emenda\""):
    ok("constante " + k.split(" =")[0], k in car_cs)
ok("jogador: lançamento/chegada/pegar fio+emenda pelo estado da pipa",
   "EstadoPipa.Guardada && est == EstadoPipa.Voando) MaosUmaVez(CarretelNaMao.ClipeLancamento)" in jogo
   and "EstadoPipa.Recolhendo && est == EstadoPipa.Guardada) MaosUmaVez(CarretelNaMao.ClipeChegada)" in jogo
   and "MaosUmaVez(CarretelNaMao.ClipePegarFio, CarretelNaMao.ClipeEmenda)" in jogo)
ok("jogador: recolher / puxada (clique) / girar (Z) / pinça",
   "clipe = CarretelNaMao.ClipeRecolher" in jogo and "controles.baixar ? CarretelNaMao.ClipePuxada : controles.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar" in jogo)
ok("NPC: as mesmas (lançamento, chegada, recolher, puxada, girar, pinça)",
   "CarretelNaMao.ClipeLancamento" in npc and "CarretelNaMao.ClipeChegada" in npc and "alvo = CarretelNaMao.ClipeRecolher" in npc
   and "bot.controls.baixar ? CarretelNaMao.ClipePuxada : bot.controls.pull ? CarretelNaMao.ClipeGirar : CarretelNaMao.ClipeEmpinar" in npc)
ok("24 q/s nas duas fontes", jogo.count("CarretelNaMao.QPS_I14") >= 2 and npc.count("CarretelNaMao.QPS_I14") >= 2)
ok("sem varredura empinar_lados (15 − 15·mão) no jogador e no NPC", "15f - 15f *" not in jogo and "15f - 15f *" not in npc)
ok("sem toque de 6 cm calculado (PuxarLinha/Toque/puxadaNpc)", "void PuxarLinha" not in car_cs and "puxadaNpc" not in car_cs and "static float Toque" not in jogo and "static float Toque" not in npc)
ok("sem manivela girando na frente do umbigo (FrenteTambor/AlturaTambor/QuadrosVolta)", not re.search(r"FrenteTambor|AlturaTambor|QuadrosVolta", car_cs))
ok("carretel segue a animação dele (CarretelDoClipe) e o carretel novo usa a rotação dela",
   "CarretelDoClipe(F.PoseClipe, F.PoseQuadro" in car_cs and car_cs.count("SetPositionAndRotation(manivela.position, manivela.rotation)") == 2)
ok("1ª pessoa: sem braço calculado por cima (Aplicar do empinar apagado) e câmera alimentada pelos pontos da animação",
   "public bool Aplicar(" not in maos and "maosFP.Aplicar(" not in car_cs and "PublicarPontosDoClipe" in maos and "maosFP.PublicarPontosDoClipe(" in car_cs)
tw = json.load(open(os.path.join(AQUI, "twist_i14.json")))
ok("torção por junta (antebraço→Twist1→2→3) ≤ 36°", max(tw.values()) <= 36.0, f"máx {max(tw.values())}°")
ju = json.load(open(os.path.join(AQUI, "juntas_i14.json")))
ok("biomecânica: 0 juntas fora em todos os quadros das 8", all(len(v["fora"]) == 0 for k, v in ju.items() if not k.startswith("_")))
fal = [r for r in res if not r[1]]
print(f"\n{'PASSA' if not fal else 'FALHA'} ({len(res) - len(fal)}/{len(res)})")
sys.exit(1 if fal else 0)
