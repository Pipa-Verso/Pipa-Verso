# t04 (12/11/2026) — patch pontual: velocidades do nado data-driven (AjustesNado) + ritmo das animações pela velocidade.
# Uso: python patch_nado.py <Scripts dir>   (relê os arquivos do disco; falha sem gravar se algum trecho não bater)
import sys, io, os
S = sys.argv[1]
J = os.path.join(S, "Jogador.cs"); M = os.path.join(S, "Mergulho.cs")
TROCAS = {
    J: [
        ("        const float NADO_VEL = 1.3f, NADO_VEL_RAPIDO = 1.9f;\n",
         "        // velocidades do nado: AjustesNado (Resources/ajustes_nado.json). 12/11/2026 (Eduardo: \"muito lento\"): eram 1,3 / 1,9 m/s\n"),
        ("            float vel = intent.run ? NADO_VEL_RAPIDO : NADO_VEL;\n"
         "            velH = Vector3.MoveTowards(velH, dir * vel, (dir.sqrMagnitude > 0.0004f ? 2.5f : 1.8f) * dt);\n",
         "            var aNado = AjustesNado.Atual;\n"
         "            float vel = intent.run ? aNado.superficieSprint : aNado.superficie;\n"
         "            velH = Vector3.MoveTowards(velH, dir * vel, (dir.sqrMagnitude > 0.0004f ? aNado.aceleracao : aNado.frenagem) * dt);\n"),
        ("                m.Tocar(nadaAgora ? \"nadar\" : \"boiar\", 0.35f, nadaAgora ? Mathf.Clamp(speed / NADO_VEL, 0.7f, 1.5f) : 1f);\n",
         "                var aNado = AjustesNado.Atual;   // ritmo do crawl = velocidade / velocidade sem a mão escorregar (12/11/2026)\n"
         "                m.Tocar(nadaAgora ? \"nadar\" : \"boiar\", 0.35f, nadaAgora ? Mathf.Clamp(speed / (aNado.naturalCrawl * EscalaCorpo), aNado.ritmoMin, aNado.ritmoMax) : 1f);\n"),
    ],
    M: [
        ("        const float VEL_SUB = 0.9f, ENTRA = 0.3f,",
         "        const float EMPURRA_MEDIO = 0.897f, ENTRA = 0.3f,"),
        ("            TrocarClipe(nada ? SUB : PARADO, 0f);\n"
         "            int nq = PoseCalculadaGenies.Quadros(clipe);\n"
         "            q = Mathf.Repeat(q + dt * 30f, nq);\n",
         "            TrocarClipe(nada ? SUB : PARADO, 0f);\n"
         "            int nq = PoseCalculadaGenies.Quadros(clipe);\n"
         "            // 12/11/2026 (Eduardo: nado \"muito lento\"): velocidade pelo AjustesNado e a braçada roda no ritmo dela (sem deslizar)\n"
         "            var aNado = AjustesNado.Atual;\n"
         "            float velSub = it.run ? aNado.submersoSprint : aNado.submerso;\n"
         "            float ritmo = nada && clipe == SUB ? Mathf.Max(0.5f, velSub * (nq / 30f) / (aNado.passadaSubmerso * Esc)) : 1f;\n"
         "            q = Mathf.Repeat(q + dt * 30f * ritmo, nq);\n"),
        ("                H += (rot * Vector3.forward) * (VEL_SUB * empurra * dt);    // ao longo do corpo\n",
         "                H += (rot * Vector3.forward) * (velSub * empurra / EMPURRA_MEDIO * dt);    // ao longo do corpo (média = velSub)\n"),
    ],
}
novos = {}
for f, trocas in TROCAS.items():
    txt = io.open(f, encoding="utf-8-sig", newline="").read()
    crlf = "\r\n" in txt
    t = txt.replace("\r\n", "\n")
    for a, b in trocas:
        n = t.count(a)
        if n != 1: print("FALHA", os.path.basename(f), n, repr(a[:70])); sys.exit(1)
        t = t.replace(a, b)
    novos[f] = (t.replace("\n", "\r\n") if crlf else t, txt.startswith("﻿") or io.open(f, "rb").read(3) == b"\xef\xbb\xbf")
for f, (t, bom) in novos.items():
    io.open(f, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
    print("OK", os.path.basename(f))
