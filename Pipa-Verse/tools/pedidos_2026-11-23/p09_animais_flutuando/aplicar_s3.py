# -*- coding: utf-8 -*-
"""P09 (26/11 07:4x) — S3 (ordem do coordenador para o Play 12): degrau = o chão sob as 4 patas difere > 3 cm (não o nome do colisor);
chave estática Demo.Cachorro.NAO_PARA_EM_DEGRAU (ligada × desligada no mesmo Play). Base: a S/S2 abaixo.
S: o Cachorro_Mandado NÃO PARA em degrau (ordem do coordenador, opção c; sem pose nova, sem IK).
Medido: parado na Escada_1461 a pata de trás fica até 12 cm no ar sobre o degrau de baixo (p7_mandado_escada.txt) — a pose de pé
dos clipes aprovados é para chão plano. Em vez de dobrar junta, o cão só para FORA de degrau:
  - fuga: "Cansado" e "Provocando" (Demo/Cachorro.cs, AtualizarFuga) só começam com nenhuma pata sobre colisor "Escada*"; em degrau
    ele segue (cansado, na velocidade velCansado) até o ponto do NavMesh mais perto fora de degrau e pausa lá;
  - IrPara: chegando com alguma pata em degrau, segue até o ponto mais perto fora de degrau e só então para (aoChegar chamado lá);
  - passeio: o ponto sorteado perto de casa não pode ser degrau.
Degrau = raio para baixo no centro, ±0,3 m à frente/atrás e ±0,12 m dos lados acha um colisor cujo nome começa com "Escada".
Uso: python -I aplicar_s.py [--fonte DIR] [--copia DIR] | --desfazer
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "s3_aplicado.json")
REL = "Demo/Cachorro.cs"; ANTES = "antes/Cachorro_aprovado_fd8ff924_2026-11-26.cs"; M_ = "26/11/2026 (P09, S3: não para em degrau)"
TROCAS = [
 # 1. ajudantes, antes do IrPara
 ("        /// <summary>20/10/2026: corre até o ponto na velocidade pedida (m/s); ao chegar para, vira para o ponto e chama aoChegar.</summary>\n",
  "        // " + M_ + "\n"
  "        static bool Degrau(Vector3 p, Vector3 frente)\n"
  "        {\n"
  "            frente.y = 0f; if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward; frente.Normalize(); var lado = Vector3.Cross(Vector3.up, frente);\n"
  "            var ofs = new[] { Vector3.zero, frente * 0.3f, -frente * 0.3f, lado * 0.12f, -lado * 0.12f };\n"
  "            // S3: degrau = o chão sob as patas (centro, ±0,3 m frente/trás, ±0,12 m dos lados) difere mais de 3 cm\n"
  "            float ymin = float.MaxValue, ymax = float.MinValue; int n = 0;\n"
  "            foreach (var o in ofs)\n"
  "                if (Physics.Raycast(p + o + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) { ymin = Mathf.Min(ymin, h.point.y); ymax = Mathf.Max(ymax, h.point.y); n++; }\n"
  "            return n >= 3 && ymax - ymin > 0.03f;\n"
  "        }\n"
  "        /// <summary>" + M_ + ": chave (ligada × desligada medida no mesmo Play).</summary>\n"
  "        public static bool NAO_PARA_EM_DEGRAU = true;\n"
  "        bool EmDegrau() => NAO_PARA_EM_DEGRAU && Degrau(transform.position, transform.forward);\n"
  "        /// <summary>Ponto do NavMesh mais perto de <paramref name=\"perto\"/> que não é degrau (anéis de 1,5 / 3 / 4,5 m).</summary>\n"
  "        bool ForaDeDegrau(Vector3 perto, out Vector3 ponto)\n"
  "        {\n"
  "            // S2 (Play 9: 465 quadros parado no degrau): o ponto tem de ter CAMINHO COMPLETO no NavMesh (senão o SetDestination não anda)\n"
  "            // e a busca vai até 9 m (lance inteiro da escada + patamar)\n"
  "            var cam = new NavMeshPath();\n"
  "            for (int k = 0; k < 48; k++)\n"
  "            {\n"
  "                var c = perto + Quaternion.Euler(0f, (k % 8) * 45f, 0f) * Vector3.forward * (1.5f * (1 + k / 8));\n"
  "                if (!NavMesh.SamplePosition(c, out var h, 1.2f, NavMesh.AllAreas) || Degrau(h.position, h.position - perto)) continue;\n"
  "                if (NavMesh.CalculatePath(perto, h.position, NavMesh.AllAreas, cam) && cam.status == NavMeshPathStatus.PathComplete) { ponto = h.position; return true; }\n"
  "            }\n"
  "            ponto = perto; return false;\n"
  "        }\n"
  "        bool saindoDoDegrau;\n\n"
  "        /// <summary>20/10/2026: corre até o ponto na velocidade pedida (m/s); ao chegar para, vira para o ponto e chama aoChegar.</summary>\n"),
 # 2a. S2: IrPara com destino em degrau → destino fora dele desde a chamada
 ("            if (agente.isOnNavMesh) { agente.speed = vel; agente.stoppingDistance = 0.35f; agente.SetDestination(destino); }\n",
  "            if (NAO_PARA_EM_DEGRAU && Degrau(destino, destino - transform.position) && ForaDeDegrau(destino, out var foraIr)) destinoIr = destino = foraIr;   // " + M_ + "\n"
  "            if (agente.isOnNavMesh) { agente.speed = vel; agente.stoppingDistance = 0.35f; agente.SetDestination(destino); }\n"),
 # 2. IrPara: chegou em degrau → segue até fora
 ("                if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)\n                {\n                    var cb = aoChegar; PararOlhando(destinoIr); cb?.Invoke();\n                }\n",
  "                if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.05f)\n                {\n"
  "                    if (EmDegrau() && ForaDeDegrau(transform.position, out var fora)) agente.SetDestination(fora);   // " + M_ + "\n"
  "                    else { var cb = aoChegar; PararOlhando(destinoIr); cb?.Invoke(); }\n"
  "                }\n"),
 # 3. passeio: ponto sorteado não pode ser degrau
 ("                        if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) agente.SetDestination(hit.position);\n",
  "                        if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas) && !(NAO_PARA_EM_DEGRAU && Degrau(hit.position, hit.position - transform.position))) agente.SetDestination(hit.position);   // " + M_ + "\n"),
 # 4. fuga: cansou em degrau → segue cansado até fora
 ("                if (folego <= 0f)\n                {\n",
  "                if (folego <= 0f && EmDegrau())   // " + M_ + "\n"
  "                {\n"
  "                    folego = 0f; agente.speed = velCansado;\n"
  "                    if (!saindoDoDegrau && ForaDeDegrau(pos, out var fora)) { agente.SetDestination(fora); saindoDoDegrau = true; }\n"
  "                }\n"
  "                else if (folego <= 0f)\n"
  "                {\n"
  "                    saindoDoDegrau = false;\n"),
 # 5. provocar só fora de degrau
 ("                else if (dj > distProvocar && folego < 0.85f && Random.value < dt * 0.3f)\n",
  "                else if (dj > distProvocar && folego < 0.85f && Random.value < dt * 0.3f && !EmDegrau())   // " + M_ + "\n"),
]
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def main():
    if "--desfazer" in sys.argv:
        r = json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
        if REL not in r: print("nada aplicado"); return 1
        if md5(open(os.path.join(RAIZ, REL), "rb").read()) != r[REL]: print("FALHA: mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, ANTES), os.path.join(RAIZ, REL)); os.remove(REG); print("devolvido", REL); return 0
    fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, REL), "rb").read(); t = b.decode("utf-8-sig")
    if M_ in t: print("já aplicado"); return 0
    if md5(b) != "fd8ff92486ef8c3bd8f151f189d30f1f": print("FALHA: Cachorro.cs não é o aprovado fd8ff924:", md5(b)); return 1
    crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    for a, n in TROCAS:
        if t.count(a) != 1: print(f"FALHA: âncora {t.count(a)}x: {a.strip()[:70]!r}"); return 1
        t = t.replace(a, n)
    if crlf: t = t.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, ANTES))
    d = os.path.join(destino, REL); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: json.dump({REL: md5(dados)}, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
