# 17/12/2026 — atualiza https://github.com/Pipa-Verso/Pipa-Verso com o projeto de HOJE (o envio de 28/11 ficou parado).
# Eduardo 17/12: "pode commitar e pushar o projeto inteiro" -> a pasta Pipa-Verse toda (ver PODA/SEGREDO/RE_* abaixo).
# Blender) MAIS tudo o que o git do Pipa-Verse rastreia (design, docs, tools, .claude, production...). Continua fora: segredos
# (.env/chaves — o repositório é PÚBLICO), engenharia reversa bruta (ordem de 28/11), Library/Temp/compilações, backups/"antes".
# Só sobe o que MUDOU: compara o hash git de cada arquivo com a árvore do GitHub (clone sem blobs em C:/PipaVerso_github.git;
# D: tem 5 GB livres). Arquivo > 100 MB sobe em pedaços de 95 MB (<arquivo>.parteNNN), como em 28/11.
# Uso: python -I atualizar.py plano   -> grava C:/PipaVerso_github.git/plano.json e mostra o resumo
#      python -I atualizar.py enviar  -> grava os objetos que faltam e empurra em blocos de ~1,5 GB (limite do GitHub: 2 GB/push)
import hashlib, json, os, re, subprocess, sys, time

RAIZ = "D:/Pipa Verse"
GD = "C:/PipaVerso_github.git"
URL = "https://github.com/Pipa-Verso/Pipa-Verso.git"
LIM = 104857600          # 100 MB
PARTE = 99614720         # 95 MB
BLOCO = 1610612736       # 1,5 GB por push
ENV = dict(os.environ, GIT_DIR=GD, GIT_NO_LAZY_FETCH="1")
CRED = ["-c", "credential.helper=", "-c", "credential.helper=!gh auth git-credential"]

# 17/12: o projeto INTEIRO (a pasta Pipa-Verse toda), inclusive backups, "antes", cópias, APROVAR_ e logs.
# Fora, cada um com motivo: SEGREDO (repositório PÚBLICO: chaves/senhas viram de todo mundo), ENGENHARIA REVERSA de jogos de terceiros
# (ordem do Eduardo de 28/11 + material de cópias piratas), e o que o próprio programa REGERA sozinho (Library/Temp/Logs/obj do Unity,
# pastas Build*, node_modules, target do Rust, __pycache__, .git): não é projeto, é cache/compilação.
PODA = re.compile(r"(?i)^Pipa-Verse/(\.git|PipaVerse-Unity63/(Library|Temp|Logs|obj|Build[^/]*)|.*/(node_modules|__pycache__|\.vs)|tools/launcher/src-tauri/(target|gen))$")
SEGREDO = re.compile(r"(?i)((^|/)(\.env[^/]*|[^/]*\.(pem|key|pfx|p12|keystore|jks)|credentials[^/]*\.json|id_rsa[^/]*|chave\.txt|\.mcp\.json|settings\.local\.json|servidor\.json|config\.yml|(caddy|nakama)[^/]*\.log)$"
                     r"|/segredos/|/\.aws/|/\.vercel/|/chrome/|/User Data/|/Default/(Cookies|Login Data|Web Data|History|Network|Local Storage|Session Storage|IndexedDB|Preferences|Secure Preferences))")
RE_UNITY = re.compile(r"^Pipa-Verse/PipaVerse-Unity63/(Packages/com\.genies\.avatar-sdk\.client(/|\.meta$)|Assets/Genies(/|\.meta$)|"
                      r"Assets/PipaVerse/Scripts/(Demo/)?cache(/|\.meta$)|Assets/PipaVerse/Resources/FutebolPES(/|\.meta$))")
# fora do jogo, engenharia reversa = ferramentas/dados de RE dos jogos de terceiros (ordem de 28/11)
RE_FORA = re.compile(r"(?i)^Pipa-Verse/(tools/(gta4|re_targets|futebol_pes_unity)/|tools/animacao/(fila_gta4|fila_pes|gta4_[^/]*|diag_pes[^/]*|bl_gta4[^/]*)(/|$)|.*(ghidra|nba_?2k|2k14|pes_?2013|dt0e|engenharia_reversa))")


def git(*a, inp=None, extra=None):
    r = subprocess.run(["git", *(extra or []), *a], input=inp, capture_output=True, env=ENV)
    if r.returncode:
        raise SystemExit(f"git {' '.join(a)} falhou: {r.stderr.decode(errors='replace')[-800:]}")
    return r.stdout


def blob_sha(dados=None, caminho=None, ini=0, tam=None):
    h = hashlib.sha1()
    if dados is not None:
        h.update(b"blob %d\0" % len(dados)); h.update(dados); return h.hexdigest()
    with open(caminho, "rb") as f:
        f.seek(ini); n = tam if tam is not None else os.path.getsize(caminho) - ini
        h.update(b"blob %d\0" % n); falta = n
        while falta:
            b = f.read(min(8 << 20, falta))
            if not b: raise IOError(f"arquivo encolheu durante a leitura: {caminho}")
            h.update(b); falta -= len(b)
    return h.hexdigest()


def listar():
    ok, fora, podado = [], {"segredo": [], "engenharia reversa": []}, []
    base = os.path.join(RAIZ, "Pipa-Verse")
    for raiz, ds, fs in os.walk(base):
        rel = raiz.replace("\\", "/")[len(RAIZ) + 1:]
        for d in list(ds):
            if PODA.search(f"{rel}/{d}"): ds.remove(d); podado.append(f"{rel}/{d}")
        for f in fs:
            p = f"{rel}/{f}"
            if SEGREDO.search(p): fora["segredo"].append(p); continue
            if RE_UNITY.search(p) or RE_FORA.search(p): fora["engenharia reversa"].append(p); continue
            ok.append(p)
    # tools/online: o que o .gitignore de lá protege (antes_*, backups, segredos, servidor.json) também não sobe — repositório PÚBLICO
    cand = [p[len("Pipa-Verse/"):] for p in ok if p.startswith("Pipa-Verse/tools/online/")]
    r = subprocess.run(["git", "-C", f"{RAIZ}/Pipa-Verse", "check-ignore", "--stdin", "-z", "--no-index"], input="\0".join(cand).encode("utf-8"), capture_output=True)
    ign = {"Pipa-Verse/" + x for x in r.stdout.decode("utf-8").split("\0") if x}
    # tools/artforge: URLs assinadas do S3 do Genies (chave de acesso deles) — fora
    ign |= {p for p in ok if p.startswith("Pipa-Verse/tools/artforge/")}
    fora["segredo"] += sorted(ign); ok = [p for p in ok if p not in ign]
    fora["regerado (pastas inteiras)"] = podado
    return sorted(ok), fora


def plano():
    t0 = time.time()
    remoto = {}
    for ln in git("ls-tree", "-r", "-z", "refs/remotes/origin/main").decode("utf-8").split("\0"):
        if ln:
            meta, p = ln.split("\t", 1); remoto[p] = meta.split()[2]
    ok, fora = listar()
    print(f"local: {len(ok)} arquivos | fora: " + ", ".join(f"{k} {len(v)}" for k, v in fora.items()), flush=True)
    novo, mudar, tam_mudar, grandes = {}, [], 0, {}
    for i, p in enumerate(ok):
        if i % 5000 == 0: print(f"  {time.strftime('%H:%M:%S')} conferindo {i}/{len(ok)}", flush=True)
        c = os.path.join(RAIZ, p)
        try:
            n = os.path.getsize(c)
            if n <= LIM:
                s = blob_sha(caminho=c); novo[p] = s
                if remoto.get(p) != s: mudar.append([p, s, n, 0]); tam_mudar += n
            else:
                md5 = hashlib.md5()
                with open(c, "rb") as f:
                    for k, ini in enumerate(range(0, n, PARTE)):
                        t = min(PARTE, n - ini); dados = f.read(t)
                        if len(dados) != t: raise IOError(f"arquivo encolheu durante a leitura: {c}")
                        md5.update(dados); pp = f"{p}.parte{k:03d}"; s = blob_sha(dados=dados); novo[pp] = s
                        if remoto.get(pp) != s: mudar.append([pp, s, t, ini]); tam_mudar += t
                grandes[p] = [len(range(0, n, PARTE)), md5.hexdigest()]
        except (OSError, IOError) as e:
            print(f"  pulado (em uso/sumiu): {p}: {e}"); fora.setdefault("sumiu na leitura", []).append(p)
    raiz_fixos = {"README.md", "ARQUIVOS_GRANDES_PARTES.txt", "JUNTAR_ARQUIVOS_GRANDES.bat", "juntar_arquivos_grandes.ps1"}
    apagar = [p for p in remoto if p not in novo and p not in raiz_fixos]
    json.dump({"mudar": mudar, "apagar": apagar, "fora": fora, "total": len(novo), "grandes": grandes}, open(f"{GD}/plano.json", "w", encoding="utf-8"))
    print(f"PLANO: {len(novo)} arquivos no total | mudar/novos {len(mudar)} ({tam_mudar/1073741824:.2f} GB) | apagar do GitHub {len(apagar)}"
          f" | {time.time()-t0:.0f} s")


def enviar():
    pl = json.load(open(f"{GD}/plano.json", encoding="utf-8"))
    mudar, apagar = pl["mudar"], pl["apagar"]
    # retomada: o que já está no main (envios anteriores) não sobe de novo
    atual_main = {}
    for ln in git("ls-tree", "-r", "-z", "refs/heads/main").decode("utf-8").split("\0"):
        if ln:
            meta, p = ln.split("\t", 1); atual_main[p] = meta.split()[2]
    mudar = [m for m in mudar if atual_main.get(m[0]) != m[1]]
    okset = set(listar()[0])   # filtro de hoje (segredos/RE) vale também para um plano antigo
    mudar = [m for m in mudar if re.sub(r"\.parte\d{3}$", "", m[0]) in okset]
    pl["grandes"] = {k: v for k, v in pl["grandes"].items() if k in okset}
    apagar = [p for p in apagar if p in atual_main]
    print(f"faltam {len(mudar)} arquivos ({sum(m[2] for m in mudar)/1073741824:.2f} GB) e {len(apagar)} para apagar", flush=True)
    # lista dos pedaços (para o JUNTAR_ARQUIVOS_GRANDES.bat) refeita a partir do disco

    blocos, atual, s = [], [], 0
    for m in mudar:
        if atual and s + m[2] > BLOCO: blocos.append(atual); atual, s = [], 0
        atual.append(m); s += m[2]
    if atual or apagar: blocos.append(atual)
    print(f"{len(blocos)} envios", flush=True)
    idx = dict(ENV, GIT_INDEX_FILE=f"{GD}/index_envio")
    git("config", "core.compression", "1"); git("config", "core.bigFileThreshold", "1m"); git("config", "http.postBuffer", "1048576000")
    for b, bl in enumerate(blocos, 1):
        pai = git("rev-parse", "refs/heads/main").decode().strip()
        subprocess.run(["git", "read-tree", pai], env=idx, check=True)
        linhas, escritos = [], []
        if b == 1:
            linhas += [f"0 {'0'*40}\t{p}" for p in apagar]
        for p, sha, t, ini in bl:
            c = os.path.join(RAIZ, re.sub(r"\.parte\d{3}$", "", p) if re.search(r"\.parte\d{3}$", p) else p)
            with open(c, "rb") as f:
                f.seek(ini); dados = f.read(t) if re.search(r"\.parte\d{3}$", p) else f.read()
            r = subprocess.run(["git", "hash-object", "-w", "--no-filters", "--stdin"], input=dados, capture_output=True, env=ENV, check=True)
            s2 = r.stdout.decode().strip()
            if s2 != sha: print(f"  aviso: {p} mudou desde o plano (sobe a versão de agora)")
            linhas.append(f"100644 {s2}\t{p}")
            escritos.append(s2)
        if b == len(blocos):
            # lista de TODOS os arquivos grandes de hoje (caminho, nº de pedaços, md5) para o JUNTAR_ARQUIVOS_GRANDES.bat
            txt = "".join(f"{p}\t{n}\t{m}\n" for p, (n, m) in sorted(pl["grandes"].items())).encode("utf-8")
            s3 = subprocess.run(["git", "hash-object", "-w", "--stdin"], input=txt, capture_output=True, env=ENV, check=True).stdout.decode().strip()
            linhas.append(f"100644 {s3}\tARQUIVOS_GRANDES_PARTES.txt")
        subprocess.run(["git", "update-index", "-z", "--index-info"], input="\0".join(linhas).encode("utf-8") + b"\0", env=idx, check=True)
        arv = subprocess.run(["git", "write-tree", "--missing-ok"], env=idx, capture_output=True, check=True).stdout.decode().strip()
        msg = f"Pipa Verse — atualização 17/12/2026, envio {b}/{len(blocos)}"
        c = git("commit-tree", arv, "-p", pai, "-m", msg).decode().strip()
        git("update-ref", "refs/heads/main", c)
        for t in range(1, 6):
            r = subprocess.run(["git", *CRED, "-c", "pack.window=0", "push", "--no-thin", URL, "refs/heads/main:refs/heads/main"], capture_output=True, env=ENV)
            if r.returncode == 0: break
            print(f"  push {b} falhou (tentativa {t}): {r.stderr.decode(errors='replace')[-400:]}", flush=True); time.sleep(60)
        else:
            raise SystemExit(f"ENVIO {b} NÃO SUBIU — parado (main local {c[:9]})")
        # já está no GitHub: apaga a cópia solta daqui (o C: não cabe 90 GB) e marca o envio como a base do próximo
        git("update-ref", "refs/remotes/origin/main", c)
        for sha in escritos:
            arq = f"{GD}/objects/{sha[:2]}/{sha[2:]}"
            if os.path.exists(arq):   # o git grava somente-leitura: sem o chmod o Windows recusa (C: lotou em 17/12)
                os.chmod(arq, 0o666); os.remove(arq)
        print(f"{time.strftime('%H:%M:%S')} envio {b}/{len(blocos)} no GitHub ({sum(x[2] for x in bl)/1073741824:.2f} GB)", flush=True)
    print("FIM")


if __name__ == "__main__":
    {"plano": plano, "enviar": enviar}[sys.argv[1]]()
