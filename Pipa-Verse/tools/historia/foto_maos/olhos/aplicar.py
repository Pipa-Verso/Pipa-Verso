# 17/10/2026: segurando a foto do Prólogo (câmera nos olhos, corpo visível) o contorno dos olhos/cílios aparecia nos cantos da tela.
# Esconde da câmera só as peças da cabeça (forceRenderingOff) enquanto segura a foto; braço e mão continuam. Só aplicar FORA do Play.
import shutil, os
P = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\JogoPrologo.cs"
B = r"D:\Pipa Verse\Pipa-Verse\Backups\JogoPrologo.cs.antes-olhos-2026-10-17"
s = open(P, encoding="utf-8-sig").read(); bom = open(P, "rb").read(3) == b"\xef\xbb\xbf"
if "CabecaEscondida" in s: raise SystemExit("já aplicado")
if not os.path.exists(B): shutil.copy(P, B)
def r(a, b):
    global s; assert s.count(a) == 1, a; s = s.replace(a, b)
r("""        Transform fotoNaMao, cabecaFoto;
""", """        Transform fotoNaMao, cabecaFoto;
        // 17/10/2026: com a câmera nos olhos, olhos/cílios/sobrancelha/cabelo/rosto apareciam como arcos escuros nos cantos da
        // tela (Eduardo). Enquanto segura a foto, tudo o que está na cabeça fica fora da câmera; o braço e a mão continuam.
        readonly System.Collections.Generic.List<Renderer> CabecaEscondida = new System.Collections.Generic.List<Renderer>();
        void EsconderCabeca()
        {
            if (CabecaEscondida.Count > 0 || cabecaFoto == null) return;
            foreach (var r in cabecaFoto.root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.forceRenderingOff) continue;
                var b = r.bounds; bool naCabeca = (b.center - cabecaFoto.position).sqrMagnitude < 0.25f * 0.25f && b.extents.y < 0.25f;
                if (!naCabeca && r is SkinnedMeshRenderer sk && sk.sharedMesh != null && sk.sharedMesh.blendShapeCount > 0 && sk.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L") >= 0 && b.extents.y < 0.3f) naCabeca = true;
                if (naCabeca) { r.forceRenderingOff = true; CabecaEscondida.Add(r); }
            }
        }
        void MostrarCabeca() { foreach (var r in CabecaEscondida) if (r != null) r.forceRenderingOff = false; CabecaEscondida.Clear(); }
""")
r("""            cam.transform.SetPositionAndRotation(olhos, Quaternion.LookRotation(fotoNaMao.position - olhos, Vector3.up));
            return true;""", """            cam.transform.SetPositionAndRotation(olhos, Quaternion.LookRotation(fotoNaMao.position - olhos, Vector3.up));
            EsconderCabeca();
            return true;""")
r("""            segurandoFoto = false;
            yield return null;""", """            segurandoFoto = false;
            MostrarCabeca();
            yield return null;""")
open(P, "w", encoding="utf-8-sig" if bom else "utf-8").write(s)
print("aplicado; backup em", B)
