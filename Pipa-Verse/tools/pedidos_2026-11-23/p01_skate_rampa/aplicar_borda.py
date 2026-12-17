# P01 23/11/2026 (6ª parte, medida no Play): a entrada no bowl dependia do tamanho do quadro. A borda da rampa era procurada só
# até 0,3 m + v·dt à frente; num quadro mais longo (0,05 → 0,1 s, o editor oscila) o skate passava da borda sem ver a rampa e
# voava por cima da transição (caía 2 m no fundo sem ganhar velocidade). Agora olha até 0,3 m + v·máx(dt; 0,1 s), no skate e na bike.
# Ensaio: python aplicar_borda.py <pasta_com_Skate_e_Pedalar> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_borda.cs")))
    for velho, novo in trocas:
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skate.cs", [
 ("RampaSuperficie.RampaAFrente(transform.position, Tri.Frente(yaw) * Mathf.Sign(v), 0.3f + Mathf.Abs(v) * dt, RampaSuperficie.ENTRA_PE_NY)",
  "RampaSuperficie.RampaAFrente(transform.position, Tri.Frente(yaw) * Mathf.Sign(v), 0.3f + Mathf.Abs(v) * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY)"),
 ("if (rN.y >= RampaSuperficie.SAI_NY && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * dt, RampaSuperficie.ENTRA_PE_NY))",
  "if (rN.y >= RampaSuperficie.SAI_NY && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY))")])

editar("Pedalar.cs", [
 ("0.35f + Mathf.Abs(v) * Time.deltaTime, RampaSuperficie.ENTRA_NY)) return false;",
  "0.35f + Mathf.Abs(v) * Mathf.Max(Time.deltaTime, 0.1f), RampaSuperficie.ENTRA_NY)) return false;"),
 ("!RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * dt, RampaSuperficie.ENTRA_PE_NY)) { naRampa = false; vy = -1f; }",
  "!RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY)) { naRampa = false; vy = -1f; }")])
