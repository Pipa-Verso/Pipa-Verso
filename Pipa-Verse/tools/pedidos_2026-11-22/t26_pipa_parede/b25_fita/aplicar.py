# -*- coding: utf-8 -*-
# T26 b25 (24/11/2026) — FITA: DIAGNÓSTICO POR OSSO NO POUSO (não é correção). Só para a rodada de teste; desfazer depois.
# Por quê: a rodada b21 (22:19) deixou a fita 39 mm dentro do colisor (w3_M45) e 420 de 464 trechos a mais de 8 mm, e o log NÃO
# grava o estado de cada osso (largo/deitado, raio usado, de onde a varredura do Solida começa, apoio, parede, borda). Sem isso a
# causa não fica provada (ver DIAGNOSTICO.txt). Este patch faz o teste gravar exatamente isso, por osso, em cada caso M.
#
# 2 trechos, POR CIMA de "b19/aplicar.py --partes laco,fita" (recusa sem ele):
#   CaudaFisica.cs  + método público DiagOssos() (só consultas de física e leitura do estado; NÃO muda nada da cauda; ninguém do
#                     jogo chama — só o teste)
#   t26_teste.cs    + 1 linha no pouso do caso M: grava no log as linhas do DiagOssos()
#
# USO (sem modo, com dois modos ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir               SÓ LEITURA: cada âncora bate 1 vez? mostra os md5
#    python aplicar.py --aplicar                GRAVA CaudaFisica.cs e tools/ue/rs/t26_teste.cs (exige tools/.trava_unity/dono.txt
#                                               com "T26" ou "RODADA")
#    python aplicar.py --desfazer               devolve idênticos (md5) os 2 arquivos; recusa (tudo ou nada) se algum mudou depois
#    (qualquer um) --copia PASTA                trabalha em PASTA\CaudaFisica.cs e PASTA\t26_teste.cs, sem tocar no projeto; sem
#                                               trava, a não ser que exista PASTA\dono.txt (aí a trava é conferida nele)
# ORDEM na rodada:  b19 laco,fita -> b19 corpo -> b20 lote -> b23 fotos -> b25 (este)
#         desfazer: b25 -> fotos -> lote -> corpo -> b19   (cada um recusa arquivo que mudou depois dele)
import os, sys, io, json, shutil, hashlib
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
USO = """uso (um modo, sempre):
    python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido (--help, erro de digitação), NADA é gravado."""


def _modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:])
if _m is None: print(USO); sys.exit(2)
MODO, COPIA = _m
if COPIA:
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower().replace("/", "\\")
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or baixo.startswith(os.path.join(RAIZ, "tools", "ue").lower()):
        print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools\\ue."); sys.exit(3)
    ARQ = {"Cauda": os.path.join(COPIA, "CaudaFisica.cs"), "Teste": os.path.join(COPIA, "t26_teste.cs")}
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_b25")
else:
    ARQ = {"Cauda": os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\CaudaFisica.cs"), "Teste": os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs")}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "b25_md5.json")


def guarda(k): return os.path.join(ANTES, os.path.basename(ARQ[k])[:-3] + "_2026-11-24_antes_b25.cs")


A_CAUDA = "        static readonly Vector3[] DIR6 = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };\n"
D_CAUDA = A_CAUDA + r'''
        // ------------------------------------------------------------ 24/11/2026 (T26 b25, SÓ PARA O TESTE): diagnóstico por osso
        static readonly float[] B25_PASSOS = { 0.02f, 0.05f, 0.10f, 0.15f, 0.25f };
        static string B25M(float m) => (m * 1000f).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        static string B25S(float s) => s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        static string B25V(Vector3 v) => "(" + B25S(v.x) + "," + B25S(v.y) + "," + B25S(v.z) + ")";
        static string B25C(Collider c) => c == null ? "-" : (c.transform.parent != null ? c.transform.parent.name + "/" : "") + c.name;
        /// <summary>De onde o ParedeCauda.Solida começaria a varredura deste osso com o raio <paramref name="r"/> (a mesma decisão dele).</summary>
        static string B25Inicio(Vector3 pa, Vector3 ok, float r, int mask)
        {
            const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            bool okToca = Physics.CheckSphere(ok, r, mask, QT), lin = Physics.Linecast(pa, ok, mask, QT);
            if (!okToca && !lin) return "ok[k] livre";
            return (okToca ? "ok[k] já toca" : "trecho pai-ok cruza") + (Physics.CheckSphere(pa, r, mask, QT) ? " -> começa no PAI que TAMBÉM toca: varredura CEGA" : " -> começa no pai, livre");
        }

        /// <summary>
        /// 24/11/2026 (T26 b25, só para o teste; caro — não chamar no jogo; não muda nada da cauda): uma linha por osso com o estado
        /// (deitado/largo, raio usado e os 3 raios, levanta, bloqueio, sem apoio, normais), de onde o Solida começaria a varredura com o
        /// raio usado e com o raio largo, o apoio (distância, colisor, normal), se a fita deitada cabe (a mesma caixa do b19), parede
        /// e borda mais perto no plano do apoio, superfícies em volta, e a pele do osso (LOD0, osso de maior peso): ponto mais baixo
        /// em relação ao plano do apoio e quanto passou de uma superfície entre o osso e o vértice. No fim, uma linha de contagem.
        /// </summary>
        public List<string> DiagOssos()
        {
            Preparar();
            var sai = new List<string>();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            int tot = 0; var mapa = new Dictionary<Transform, int>(); var ini = new List<int>();
            foreach (var ch in cadeias) { var os = ch.conjuntos[0]; ini.Add(tot); for (int k = 0; k < os.Length; k++) mapa[os[k]] = tot + k; tot += os.Length; }
            var vOsso = new List<Vector3>[tot]; for (int i = 0; i < tot; i++) vOsso[i] = new List<Vector3>();
            if (peles.Count > 0)
            {
                var tmp = new Mesh(); var vs = new List<Vector3>();
                foreach (var smr in peles[0])
                {
                    if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                    var bw = smr.sharedMesh.boneWeights; var bones = smr.bones; if (bw.Length == 0) continue;
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    for (int i = 0; i < vs.Count && i < bw.Length; i++) { int id = OssoDe(mapa, bones, bw[i].boneIndex0); if (id >= 0) vOsso[id].Add(M.MultiplyPoint3x4(vs[i])); }
                }
                Object.Destroy(tmp);
            }
            int ci = 0, nDentro = 0, nVao = 0, nOk = 0, nPonte = 0, nRegra = 0, nLargoPlano = 0, nDeitAlto = 0, nSemPele = 0, nCego = 0;
            foreach (var ch in cadeias)
            {
                int n = ch.conjuntos[0].Length, o = ini[ci]; int cAtual = ci; ci++;
                if (ch.p == null || ch.p.Length < n || ch.ok == null || ch.cn == null) { sai.Add("b25 osso c" + cAtual + ": cadeia sem pontos"); continue; }
                bool tem = ch.largoK != null && ch.largoK.Length == n && ch.deitado != null && ch.deitado.Length == n;
                for (int k = 1; k < n; k++)
                {
                    var P = ch.p[k]; var pa = ch.p[k - 1];
                    float largo = tem ? ch.largoK[k] : (ch.rcK != null && ch.rcK.Length == n ? ch.rcK[k] : 0.05f);
                    float r = tem && ch.rUso[k] > 0f ? ch.rUso[k] : largo;
                    string est = !tem ? "sem-medida"
                        : (ch.deitado[k] ? "DEITADO" : "LARGO") + (ch.nAplic[k] != Vector3.zero ? "/orient.deitada" : "/orient.de-pé")
                          + " rUso " + B25M(r) + " (largo " + B25M(ch.largoK[k]) + " finoR " + B25M(ch.finoRK[k]) + " fino " + B25M(ch.finoK[k]) + ")"
                          + " podeDeitar=" + (ch.podeDeitar[k] ? "s" : "n") + " levanta=" + (ch.levanta[k] ? "s" : "n") + " bloq=" + B25S(Mathf.Max(0f, ch.bloqueio[k])) + "s semApoio=" + B25S(ch.semApoio[k]) + "s"
                          + " nL=" + B25V(ch.nL[k]) + " nAplic=" + B25V(ch.nAplic[k]) + " face=" + B25S(ch.face[k]);
                    string iniUso = B25Inicio(pa, ch.ok[k], r, mask), iniLargo = B25Inicio(pa, ch.ok[k], largo, mask);
                    if (iniUso.Contains("CEGA") || iniLargo.Contains("CEGA")) nCego++;
                    var nRef = tem && ch.nL[k] != Vector3.zero ? ch.nL[k] : ch.cn[k] != Vector3.zero ? ch.cn[k] : Vector3.up;
                    bool apoio = Physics.Raycast(P, -nRef, out var h, 0.5f, mask, QT);
                    var norms = new List<Vector3>(); string viz = "";
                    for (int d = 0; d < 7; d++)
                    {
                        var dir = d < 6 ? DIR6[d] : -nRef;
                        if (!Physics.Raycast(P, dir, out var hq, largo + 0.02f, mask, QT)) continue;
                        bool igual = false; foreach (var q in norms) if (Vector3.Dot(q, hq.normal) > MESMO_PLANO) { igual = true; break; }
                        if (igual) continue;
                        norms.Add(hq.normal); viz += " " + B25V(hq.normal) + "@" + B25M(hq.distance) + ":" + B25C(hq.collider);
                    }
                    int nCol = Physics.OverlapSphere(P, largo + 0.02f, mask, QT).Length;
                    bool cabe = false; string cabeTxt = "-"; float borda = -1f, parede = -1f;
                    var dirT = k < n - 1 ? ch.p[k + 1] - P : P - pa;
                    if (apoio)
                    {
                        var nS = h.normal; var dP = Vector3.ProjectOnPlane(dirT, nS);
                        if (dP.sqrMagnitude < 1e-8f) dP = Vector3.ProjectOnPlane(Mathf.Abs(nS.y) < 0.9f ? Vector3.up : Vector3.right, nS);
                        dP.Normalize(); var lat = Vector3.Cross(nS, dP);
                        if (tem)
                        {   // a mesma caixa da consulta 2 do b19
                            float rT = Mathf.Max(0.002f, ch.finoRK[k] - PELE), mL = ch.largoK[k] - PELE, aL = 0.75f * Mathf.Max(ch.comp[k], k < n - 1 ? ch.comp[k + 1] : 0f);
                            cabe = !Physics.CheckBox(h.point + nS * (rT + PELE), new Vector3(mL, rT, aL), Quaternion.LookRotation(dP, nS), mask, QT);
                            cabeTxt = cabe ? "sim" : "NÃO";
                        }
                        for (int d = 0; d < 4; d++)
                        {
                            var dd = d == 0 ? dP : d == 1 ? -dP : d == 2 ? lat : -lat;
                            if (Physics.Raycast(P, dd, out var hw, 0.5f, mask, QT) && (parede < 0f || hw.distance < parede)) parede = hw.distance;
                            for (int s = 0; s < B25_PASSOS.Length; s++)
                            {   // borda: a esta distância, no plano do apoio, o nível do apoio some ou cai mais de 3 cm
                                var q0 = h.point + nS * 0.05f + dd * B25_PASSOS[s];
                                if (Physics.Raycast(q0, -nS, 0.08f, mask, QT)) continue;
                                if (borda < 0f || B25_PASSOS[s] < borda) borda = B25_PASSOS[s];
                                break;
                            }
                        }
                    }
                    float pen = 0f, gapMin = float.MaxValue; string penTxt = ""; int nv = vOsso[o + k].Count;
                    foreach (var w in vOsso[o + k])
                    {
                        if (Physics.Linecast(P, w, out var hv, mask, QT))
                        {
                            float dpt = Vector3.Dot(hv.point - w, hv.normal);
                            if (dpt > pen) { pen = dpt; penTxt = " em " + B25C(hv.collider) + " n=" + B25V(hv.normal) + " pt=" + B25V(hv.point) + " vértice " + B25V(w) + " a " + B25M((w - P).magnitude) + " mm do osso"; }
                        }
                        if (apoio) { float g = Vector3.Dot(w - h.point, h.normal); if (g < gapMin) gapMin = g; }
                    }
                    string cls;
                    if (pen > 0.001f) { cls = "DENTRO"; nDentro++; }
                    else if (nv == 0) { cls = "sem-pele"; nSemPele++; }
                    else if (!apoio || h.distance > 0.25f) { cls = "VAO (sem apoio a 25 cm: pendurado)"; nVao++; }
                    else if (gapMin <= 0.008f) { cls = "ASSENTADO (pele a <= 8 mm do apoio)"; nOk++; }
                    else if (borda >= 0f && borda <= 0.15f) { cls = "PONTE (borda/degrau a <= 15 cm)"; nPonte++; }
                    else if (tem && !cabe) { cls = "DE PE POR REGRA (a fita deitada não cabe)"; nRegra++; }
                    else if (!tem || !ch.deitado[k]) { cls = "LARGO SOBRE PLANO (cabe, sem borda, não deitou)"; nLargoPlano++; }
                    else { cls = "DEITADO ALTO (deitado e pele a > 8 mm)"; nDeitAlto++; }
                    sai.Add("b25 osso c" + cAtual + " k" + k + " " + ch.conjuntos[0][k].name + " p=" + B25V(P) + ": " + est + " cn=" + B25V(ch.cn[k])
                        + " | varredura r=uso: " + iniUso + "; r=largo: " + iniLargo
                        + " | apoio " + (apoio ? B25M(h.distance) + " mm em " + B25C(h.collider) + " n=" + B25V(h.normal) : "nenhum a 50 cm") + " cabe=" + cabeTxt
                        + " parede " + (parede < 0f ? ">500" : B25M(parede)) + " mm borda " + (borda < 0f ? ">250" : B25M(borda)) + " mm"
                        + " | em volta (" + nCol + " colisores, " + norms.Count + " normais):" + (viz.Length > 0 ? viz : " nada")
                        + " | pele " + nv + " vért., pele-apoio mín " + (apoio && nv > 0 ? B25M(gapMin) : "-") + " mm, dentro " + B25M(pen) + " mm" + penTxt
                        + " => " + cls);
                }
            }
            sai.Add("b25 ossos: DENTRO " + nDentro + " | ASSENTADO " + nOk + " | VAO " + nVao + " | PONTE " + nPonte + " | DE PE POR REGRA " + nRegra
                + " | LARGO SOBRE PLANO " + nLargoPlano + " | DEITADO ALTO " + nDeitAlto + " | sem pele " + nSemPele + " | com varredura CEGA " + nCego);
            return sai;
        }
'''

A_TESTE = "folgasB19.AddRange(fg.Where(x => x >= 0f)); }\n"
D_TESTE = A_TESTE + '      if (cfF != null) foreach (var b25 in cfF.DiagOssos()) L("    " + c.id + " " + b25);   // 24/11 b25: diagnóstico por osso no pouso\n'
TRECHOS = [("Cauda", "DiagOssos (depois do DIR6 do b19)", A_CAUDA, D_CAUDA), ("Teste", "linha do pouso do caso M", A_TESTE, D_TESTE)]


def md5b(b): return hashlib.md5(b).hexdigest()
def ler(k): return io.open(ARQ[k], "rb").read()


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80])); sys.exit(3)


def novos(brutos):
    """Devolve ({arquivo: bytes novos}, problemas). Mantém o fim de linha (CRLF ou LF) e o BOM de cada arquivo."""
    out = {}; ruins = []
    for k in ARQ:
        s = brutos[k].decode("utf-8"); crlf = "\r\n" in s; t = s.replace("\r\n", "\n")
        if "DiagOssos" in t: ruins.append("%s JÁ tem o patch b25 (DiagOssos)" % os.path.basename(ARQ[k])); continue
        if k == "Cauda" and "FolgaPorTrecho" not in t: ruins.append("CaudaFisica.cs sem a parte fita do b19: aplique antes b19/aplicar.py --partes laco,fita"); continue
        for kk, nome, a, d in TRECHOS:
            if kk != k: continue
            n = t.count(a)
            if n != 1: ruins.append("trecho %s (%s): a âncora aparece %d vez(es) (tem de ser 1)" % (nome, os.path.basename(ARQ[k]), n)); continue
            t = t.replace(a, d)
        out[k] = (t.replace("\n", "\r\n") if crlf else t).encode("utf-8")
    return out, ruins


def main():
    for k in ARQ:
        if not os.path.exists(ARQ[k]): print("RECUSADO: não existe " + ARQ[k]); sys.exit(3)
    brutos = {k: ler(k) for k in ARQ}
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8")); fazer = []
        for k in ARQ:
            m = md5b(brutos[k])
            if m == r[k]["antes"]: print("já está como antes: %s" % ARQ[k]); continue
            if m != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (ARQ[k], m, r[k]["depois"])); sys.exit(3)
            if not os.path.exists(guarda(k)) or md5b(io.open(guarda(k), "rb").read()) != r[k]["antes"]: print("RECUSADO: a cópia de antes de %s não confere. Nada foi gravado." % ARQ[k]); sys.exit(3)
            fazer.append(k)
        for k in fazer:
            io.open(ARQ[k], "wb").write(io.open(guarda(k), "rb").read())
            print("desfeito %s -> md5 %s (%s)" % (ARQ[k], md5b(ler(k)), "igual ao de antes" if md5b(ler(k)) == r[k]["antes"] else "DIFERENTE"))
        sys.exit(0 if all(md5b(ler(k)) == r[k]["antes"] for k in ARQ) else 1)
    out, ruins = novos(brutos)
    if ruins:
        for x in ruins: print("NAO BATE: " + x)
        print("Nada foi gravado."); sys.exit(3 if any("JÁ tem" in x for x in ruins) else 1)
    if MODO == "--conferir":
        print("ok: %d trechos batem 1 vez em %d arquivos (nada gravado)" % (len(TRECHOS), len(ARQ)))
        for k in ARQ: print("   %-6s md5 %s -> ficaria %s  %s" % (k, md5b(brutos[k]), md5b(out[k]), ARQ[k]))
        return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(brutos[k])
        if md5b(io.open(guarda(k), "rb").read()) != md5b(brutos[k]): print("cópia de antes não confere: " + guarda(k)); sys.exit(1)
        reg[k] = {"arquivo": ARQ[k], "antes": md5b(brutos[k]), "depois": md5b(out[k])}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s  md5 %s (antes %s)" % (ARQ[k], md5b(ler(k)), reg[k]["antes"]))


if __name__ == "__main__":
    main()
