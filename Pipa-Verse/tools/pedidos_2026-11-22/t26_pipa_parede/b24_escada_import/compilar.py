# -*- coding: utf-8 -*-
# T26 b24_escada_import: ensaio a seco do aplicar.py NUMA CÓPIA nova (pasta temporária) + compilação fora do Unity.
#   1) copia tools/ue/rs/importar_reelo.cs para a cópia; 2) recusas (sem modo = 2; trava de outro dono = 3; --copia em tools\ue = 3);
#   3) --conferir, --aplicar; 4) compila o ORIGINAL e o ALTERADO (csc do editor, referências do Assembly-CSharp-Editor em Library/Bee,
#   como b20_escada/compilar.py); 5) 2º --aplicar tem de ser recusado; 6) --desfazer e md5 igual ao original.
# Não grava nada no projeto. Recusa com tools/.PARAR_MEMORIA.      python compilar.py
import os, sys, io, subprocess, tempfile, datetime, shutil, hashlib
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; P = os.path.join(RAIZ, "PipaVerse-Unity63"); U = r"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Data"
BEE = os.path.join(P, r"Library\Bee\artifacts\1900b0aE.dag"); AQUI = os.path.dirname(os.path.abspath(__file__))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
ORIG = os.path.join(RAIZ, r"tools\ue\rs\importar_reelo.cs"); APL = os.path.join(AQUI, "aplicar.py")
C = tempfile.mkdtemp(prefix="t26_b24_escada_"); ALVO = os.path.join(C, "importar_reelo.cs"); SAI = []; falhas = 0


def L(s):
    print(s); SAI.append(s)


def md5(c): return hashlib.md5(io.open(c, "rb").read()).hexdigest()


def rodar(args, esperado, o_que):
    global falhas
    r = subprocess.run([sys.executable, APL] + args, capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    ok = r.returncode == esperado; falhas += 0 if ok else 1
    L("%s  %s -> código %d (esperado %d)" % ("ok   " if ok else "FALHA", o_que, r.returncode, esperado))
    for x in (r.stdout + r.stderr).strip().splitlines()[:6]: L("        " + x)


def compilar(arq, rotulo):
    global falhas
    ed = []
    for l in io.open(os.path.join(BEE, "Assembly-CSharp-Editor.rsp"), encoding="utf-8-sig").read().splitlines():
        if l.startswith("-analyzer:") or l.startswith("/additionalfile:") or l.startswith("-refout:") or l.startswith("-out:"): continue
        if l.startswith('"') and l.endswith('.cs"'): continue
        ed.append(l)
    dll = os.path.join(C, rotulo + ".dll"); rsp = os.path.join(C, rotulo + ".rsp")
    io.open(rsp, "w", encoding="utf-8").write("\n".join(ed + ['-out:"%s"' % dll, '"%s"' % arq]) + "\n")
    r = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], cwd=P, capture_output=True, text=True, encoding="utf-8", errors="replace")
    saida = (r.stdout + r.stderr).splitlines(); erros = [x for x in saida if ": error " in x or x.startswith("error ")]
    avisos = [x for x in saida if os.path.basename(arq) in x and ": warning " in x]
    L("compilação %s (%s): %d erros, %d avisos do arquivo (código de saída %d, dll %s)" % (rotulo, datetime.datetime.now().strftime("%H:%M:%S"), len(erros), len(avisos), r.returncode, "gerada" if os.path.exists(dll) else "NÃO gerada"))
    for x in (erros + avisos)[:30]: L("    " + x)
    falhas += len(erros) + (0 if r.returncode == 0 else 1)


L("ensaio %s — cópia em %s" % (datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"), C))
shutil.copyfile(ORIG, ALVO); m0 = md5(ORIG); L("original %s md5 %s (%d bytes)" % (ORIG, m0, os.path.getsize(ORIG)))
rodar([], 2, "sem modo")
rodar(["--aplicar", "--conferir", "--copia", C], 2, "dois modos")
rodar(["--aplicar", "--copia", os.path.join(RAIZ, "tools", "ue", "rs")], 3, "--copia apontando para tools\\ue\\rs")
io.open(os.path.join(C, "dono.txt"), "w", encoding="utf-8").write("P07 — outro dono\n")
rodar(["--aplicar", "--copia", C], 3, "--aplicar com trava de outro dono (dono.txt na cópia)")
L("        md5 da cópia depois da recusa: %s (%s)" % (md5(ALVO), "igual" if md5(ALVO) == m0 else "MUDOU")); falhas += 0 if md5(ALVO) == m0 else 1
io.open(os.path.join(C, "dono.txt"), "w", encoding="utf-8").write("T26 — ensaio b24\n")
rodar(["--desfazer", "--copia", C], 3, "--desfazer sem nada aplicado")
rodar(["--conferir", "--copia", C], 0, "--conferir na cópia")
rodar(["--aplicar", "--copia", C], 0, "--aplicar na cópia (trava T26 na cópia)")
m1 = md5(ALVO); L("        md5 depois do patch: %s (%d bytes)" % (m1, os.path.getsize(ALVO)))
shutil.copyfile(ALVO, os.path.join(C, "importar_reelo_com_patch.cs"))
orig_c = os.path.join(C, "importar_reelo_original.cs"); shutil.copyfile(ORIG, orig_c)
compilar(orig_c, "original"); compilar(ALVO, "com_patch")
rodar(["--aplicar", "--copia", C], 3, "2º --aplicar (já tem o patch)")
rodar(["--desfazer", "--copia", C], 0, "--desfazer na cópia")
m2 = md5(ALVO); ok = m2 == m0; falhas += 0 if ok else 1
L("%s  ida e volta: antes %s | com patch %s | depois de desfazer %s" % ("ok   " if ok else "FALHA", m0, m1, m2))
ok = md5(ORIG) == m0; falhas += 0 if ok else 1
L("%s  o arquivo do projeto não mudou: %s" % ("ok   " if ok else "FALHA", md5(ORIG)))
# o trecho inserido, para leitura (o que entraria no importador)
shutil.copyfile(os.path.join(C, "importar_reelo_com_patch.cs"), os.path.join(AQUI, "importar_reelo_com_patch_PREVIA.cs.txt"))
L("prévia do arquivo com patch: importar_reelo_com_patch_PREVIA.cs.txt (só leitura; não é usado por ninguém)")
L("RESULTADO: %s" % ("TUDO CERTO" if falhas == 0 else "%d FALHA(S)" % falhas))
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")
sys.exit(1 if falhas else 0)
