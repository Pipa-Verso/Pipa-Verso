# -*- coding: utf-8 -*-
"""P07 / pedido 7 (25/11): ENROSCO EM LAÇO (Arthur: 11 enroscos no MESMO gancho em ~99 s; Enroscos=50/Soltas=49 em ~9 min de Play).
Causa (código + log):
  • o lugar da pipa no céu é planejado a partir da mão do POSTO (Missao: pipasNoCeu[i].mao, Rival.ancoraCeu = maoPlano — "passeando,
    a pipa fica no lugar"); o planejamento e o ReplanejarLongeDoFio testam o céu livre e a distância ao gancho DESSA mão;
  • o relançamento (Rival.Update, ramo !k.InWorld → k.Lancar(hand)) solta a pipa da MÃO ATUAL, onde a criança estiver;
  • o Arthur estava a 30,2 m do posto (log: mao_fora_do_posto=30,24m, fase=0, linha 9,7 m, gancho 13 m acima): a linha real (da mão
    atual ao céu planejado para o posto) passa pelo fio que o planejamento nunca testou → prende subindo; ele tira (Soltas++), o
    replanejar testa de novo a partir do posto (passa), relança do mesmo lugar → prende de novo, a cada ~10 s.
  • quem está no posto não entra em laço (a linha testada é a linha real). O aplicar10 (tempo-limite da volta ao posto, só nesta
    sessão B9) termina a volta ONDE a criança está e relança ali — foi a sessão em que o laço apareceu (nas rodadas sem o aplicar10
    o Arthur tinha 0–1 enrosco). Por isso o aplicar10 só entra junto com esta correção.
Correção:
  (1) Rival: antes de relançar, PodeLancarAqui(): não relança (a) a > 6 m do posto (a linha planejada sai do posto), (b) a < 12 m
      (no chão) do último gancho nos últimos 60 s, (c) com a linha reta da mão ao céu planejado passando a < 2 m de um fio/poste
      (ObstaculosPipa.Toca), (d) depois de 2 enroscos no MESMO gancho em 60 s. Aí chama AoForaDoLugar (a Missao leva a criança).
  (2) Missao.LevarAoLugar: anda (PersonagemMovel.Ir, com animação, sem teleporte) até o posto; se o posto está a < 12 m do gancho
      ou foram 2 enroscos no mesmo gancho em 60 s, o POSTO MUDA para um ponto da malha de navegação a 15 m do gancho, do lado
      oposto, e a âncora do céu vai junto; chegando, replaneja o céu longe do fio. Sem malha/sem chegar em 40 s: o posto passa a ser
      onde ela está, se estiver a ≥ 12 m do gancho.
Reversível: --desfazer. SÓ com a trava do código, fora do Play."""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
ALVO = os.environ.get("ALVO12")   # para compilar a seco em cópias (pasta)
def caminho(rel): return os.path.join(ALVO, os.path.basename(rel)) if ALVO else S + rel
RIVAL = [
 ("        public Vector3? UltimoGancho;\n",
  "        public Vector3? UltimoGancho;\n"
  "        /// <summary>25/11 (P07, laço): quando foi o último enrosco, quantas vezes seguidas no MESMO gancho (≤ 2 m) em 60 s, e quem leva\n"
  "        /// a criança para longe do fio antes de relançar (Missao.LevarAoLugar). Medição: relances adiados longe do lugar.</summary>\n"
  "        public float UltimoGanchoT = -999f; public int MesmoGanchoSeguidos, RelancesAdiados;\n"
  "        public System.Action<Rival> AoForaDoLugar;\n"),
 ("                UltimoGancho = ganchoAtual;\n",
  "                // 25/11 (P07, laço): 2º enrosco no mesmo gancho em 60 s = trocar de lugar\n"
  "                bool mesmo = UltimoGancho.HasValue && timer - UltimoGanchoT < 60f && (UltimoGancho.Value - ganchoAtual).sqrMagnitude < 4f;\n"
  "                MesmoGanchoSeguidos = mesmo ? MesmoGanchoSeguidos + 1 : 1;\n"
  "                UltimoGancho = ganchoAtual; UltimoGanchoT = timer;\n"),
 ("                if (timer >= relaunchAt)\n                {\n                    k.Lancar(hand);\n",
  "                if (timer >= relaunchAt && AoForaDoLugar != null && !PodeLancarAqui())\n"
  "                {\n"
  "                    // 25/11 (P07, laço): daqui a linha passaria no fio (ou é longe do posto, de onde o céu foi planejado): quem\n"
  "                    // planeja leva a criança andando para o lugar certo; só depois ela solta a pipa\n"
  "                    relaunchAt = timer + 2f; RelancesAdiados++;\n"
  "                    AoForaDoLugar(this);\n"
  "                }\n"
  "                else if (timer >= relaunchAt)\n                {\n                    k.Lancar(hand);\n"),
 ("        void AfastarDoGancho(Vector3 g)\n",
  "        /// <summary>25/11 (P07, laço): pode soltar a pipa DAQUI? Não, se: a mão está a > 6 m do posto (o céu foi planejado de lá); está a\n"
  "        /// < 12 m (no chão) do último gancho nos últimos 60 s; a linha reta da mão ao lugar planejado passa a < 2 m de um fio/poste;\n"
  "        /// ou já foram 2 enroscos no mesmo gancho em 60 s.</summary>\n"
  "        bool PodeLancarAqui()\n"
  "        {\n"
  "            var h = hand; h.y = 0f;\n"
  "            if (ancoraCeu.HasValue) { var a = ancoraCeu.Value; a.y = 0f; if ((h - a).sqrMagnitude > 36f) return false; }\n"
  "            if (UltimoGancho.HasValue && timer - UltimoGanchoT < 60f)\n"
  "            {\n"
  "                if (MesmoGanchoSeguidos >= 2) return false;\n"
  "                var g = UltimoGancho.Value; g.y = 0f; if ((h - g).sqrMagnitude < 144f) return false;\n"
  "            }\n"
  "            var alvoCeu = Demo.EspacoPipas.Alvo(ancoraCeu ?? hand, wind.DirecaoBase(), alcance, altura, desvio);\n"
  "            return !ObstaculosPipa.Toca(hand, alvoCeu, 2f, out _, out _);\n"
  "        }\n\n"
  "        void AfastarDoGancho(Vector3 g)\n"),
]
MISSAO = [
 ("            public bool correndo, voltando;\n",
  "            public bool correndo, voltando;\n"
  "            /// <summary>25/11 (P07, laço): andando para o lugar de onde pode relançar (LevarAoLugar) e há quanto tempo.</summary>\n"
  "            public bool levando; public float levandoT;\n"),
 ("                bot.AoSoltarDoFio = ReplanejarLongeDoFio;   // 23/11/2026 (P07): tirou a pipa do fio = lugar novo longe dele\n",
  "                bot.AoSoltarDoFio = ReplanejarLongeDoFio;   // 23/11/2026 (P07): tirou a pipa do fio = lugar novo longe dele\n"
  "                bot.AoForaDoLugar = LevarAoLugar;            // 25/11/2026 (P07, laço): não relança de onde a linha passa no fio\n"),
 ("        void AtualizarPerseguicoes(float dt)\n        {\n            foreach (var v in praca_)\n            {\n",
  "        void AtualizarPerseguicoes(float dt)\n        {\n            foreach (var v in praca_)\n            {\n"
  "                // 25/11 (P07, laço): sem malha de navegação ou sem chegar em 40 s, o lugar dela passa a ser onde está (se longe do gancho)\n"
  "                if (v.levando) { v.levandoT += dt; if (v.levandoT > 40f) ChegouAoLugar(v, true); }\n"),
 ("        void ReplanejarLongeDoFio(Rival bot, Vector3 gancho)\n",
  "        /// <summary>Medição (P07, laço): quantas vezes o posto de uma criança mudou para longe de um fio em que ela prendeu.</summary>\n"
  "        public static int PostosMudados;\n\n"
  "        /// <summary>25/11 (P07, laço): a criança não pode relançar de onde está (Rival.PodeLancarAqui). Anda (com animação) até o posto;\n"
  "        /// se o posto fica a < 12 m do gancho ou foram 2 enroscos no mesmo gancho em 60 s, o posto muda para um ponto da malha a 15 m\n"
  "        /// do gancho, do lado oposto, e a âncora do céu vai junto; chegando, o céu é replanejado longe daquele fio.</summary>\n"
  "        void LevarAoLugar(Rival bot)\n"
  "        {\n"
  "            var e = praca_.Find(x => x.bot == bot);\n"
  "            if (e == null || e.levando || e.correndo || e.voltando) return;\n"
  "            int i = praca_.IndexOf(e);\n"
  "            var g = bot.UltimoGancho;\n"
  "            if (g.HasValue)\n"
  "            {\n"
  "                var pg = e.posto - g.Value; pg.y = 0f;\n"
  "                if (bot.MesmoGanchoSeguidos >= 2 || pg.sqrMagnitude < 144f)\n"
  "                {\n"
  "                    var dir = e.go.transform.position - g.Value; dir.y = 0f;\n"
  "                    if (dir.sqrMagnitude < 0.01f) dir = pg; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;\n"
  "                    var cand = g.Value + dir.normalized * 15f; cand.y = e.posto.y;\n"
  "                    if (NavMesh.SamplePosition(cand, out var hit, 6f, NavMesh.AllAreas))\n"
  "                    {\n"
  "                        MudarPosto(e, i, hit.position);\n"
  "                    }\n"
  "                }\n"
  "            }\n"
  "            e.levando = true; e.levandoT = 0f;\n"
  "            e.movel.travaAnim = false;\n"
  "            var ee = e;\n"
  "            e.movel.Ir(e.posto, 1.8f, () => ChegouAoLugar(ee, false));\n"
  "        }\n\n"
  "        void MudarPosto(Empinador e, int i, Vector3 novo)\n"
  "        {\n"
  "            e.posto = novo; PostosMudados++;\n"
  "            var mao = novo + Vector3.up * 1.3f;\n"
  "            if (i >= 0 && i < pipasNoCeu.Count) { var o = pipasNoCeu[i]; o.mao = mao; pipasNoCeu[i] = o; }\n"
  "            e.bot.ancoraCeu = mao; e.bot.MesmoGanchoSeguidos = 0;\n"
  "        }\n\n"
  "        void ChegouAoLugar(Empinador e, bool tempoEsgotado)\n"
  "        {\n"
  "            if (!e.levando) return;\n"
  "            e.levando = false;\n"
  "            int i = praca_.IndexOf(e);\n"
  "            if (tempoEsgotado)\n"
  "            {\n"
  "                e.movel.Parar(); e.movel.aoChegar = null;\n"
  "                var aqui = e.go.transform.position; var g = e.bot.UltimoGancho;\n"
  "                var d = g.HasValue ? aqui - g.Value : Vector3.one * 99f; d.y = 0f;\n"
  "                if (d.sqrMagnitude >= 144f) MudarPosto(e, i, aqui);\n"
  "            }\n"
  "            e.movel.animParado = \"pipa_parado\"; e.movel.travaAnim = true;\n"
  "            ReplanejarLongeDoFio(e.bot, e.bot.UltimoGancho ?? e.posto);\n"
  "        }\n\n"
  "        void ReplanejarLongeDoFio(Rival bot, Vector3 gancho)\n"),
]
def aplicar(f, edits):
    raw = open(f, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    for de, para in edits:
        a, b = (para, de) if DESF else (de, para)
        if t.count(a) != 1: print(f"NADA GRAVADO: âncora {t.count(a)}× em {os.path.basename(f)}: {a[:70]!r}"); sys.exit(1)
        t = t.replace(a, b)
    return t, bom, crlf
res = [(caminho("Rival.cs"),) + aplicar(caminho("Rival.cs"), RIVAL), (caminho("Demo/Missao.cs"),) + aplicar(caminho("Demo/Missao.cs"), MISSAO)]
if SECO: print("[seco] âncoras ok (Rival.cs, Missao.cs)"); sys.exit(0)
os.makedirs(A, exist_ok=True)
for f, t, bom, crlf in res:
    if not ALVO: shutil.copy2(f, os.path.join(A, os.path.basename(f).replace(".cs", f"_antes_{'desfazer12' if DESF else 'aplicar12'}_{C}.cs")))
    if crlf: t = t.replace("\n", "\r\n")
    open(f, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
print("desfeito" if DESF else "aplicado: relançar só de onde a linha não passa no fio (Rival.PodeLancarAqui + Missao.LevarAoLugar)")
