# 22/11/2026 (T33): edições pontuais do grind básico no Skate.cs (relê o arquivo do disco; usar com tools/.trava_codigo)
import io,sys
p=r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs'
s=io.open(p,encoding='utf-8-sig').read()
if 'armadoBasico' in s: print('já aplicado'); sys.exit(0)
def rep(a,b):
    global s
    assert s.count(a)==1,(s.count(a),a[:70]); s=s.replace(a,b)
rep("        string grindArmado; float tArmado;\n",
"""        string grindArmado; float tArmado;
        /// <summary>22/11/2026 (T33, Eduardo: "quando eu pulo no corrimão deveria fazer a manobra de deslizar no corrimão mesmo que eu
        /// não tenha essa manobra no inventário, tem que ser uma manobra básica do corrimão"): todo ollie pelo Espaço arma o GRIND
        /// BÁSICO (50-50 se o skate chega quase na linha do corrimão, boardslide se chega atravessado — as duas animações aprovadas
        /// em 18/10 e já no Unity). Antes o grind só existia com uma manobra de grind comprada e equipada numa vaga.
        /// Desarma ao tocar o chão; uma manobra de grind da vaga tem prioridade.</summary>
        public bool grindBasico = true;
        bool armadoBasico;
        /// <summary>Ângulo máximo (graus) entre o skate e o corrimão para o básico ser 50-50; acima disso é boardslide.</summary>
        public float grindBasico5050Graus = 50f;
        /// <summary>No grind básico, fração da velocidade horizontal da chegada que segue ao longo do corrimão (chegando de lado
        /// a componente ao longo dele era pequena e o skate parava no meio).</summary>
        public float grindBasicoVelRetem = 0.85f;
""")
rep("                    grindArmado = mid; tArmado = 0f;\n","                    grindArmado = mid; tArmado = 0f; armadoBasico = false;\n")
rep("            if (grindArmado != null && !noAr && anim != Anim.Pop && (tArmado += dt) > 0.8f) grindArmado = null;   // pousou sem trilho: desarma\n",
"""            if (grindArmado != null && !noAr && anim != Anim.Pop && (tArmado += dt) > 0.8f) grindArmado = null;   // pousou sem trilho: desarma
            if (armadoBasico && !noAr && anim != Anim.Pop) { grindArmado = null; armadoBasico = false; }   // 22/11 (T33): o básico desarma ao tocar o chão
""")
rep("Trocar(Anim.Pop, false); decolou = false; yChaoOllie = transform.position.y - board.AlturaShape; }\n",
"""Trocar(Anim.Pop, false); decolou = false; yChaoOllie = transform.position.y - board.AlturaShape;
                if (grindBasico && grindArmado == null && cPulo == cOllie) { grindArmado = "grind_50_50"; tArmado = 0f; armadoBasico = true; } }   // 22/11 (T33): ollie arma o grind básico
""")
rep("            gId = grindArmado; grindArmado = null; cGrind = Manobra(ClipeDoGrind(gId)) ?? cAndar;",
"""            gId = grindArmado; grindArmado = null;
            if (armadoBasico)
            {
                // 22/11 (T33): grind básico — 50-50 chegando quase na linha do corrimão, boardslide chegando atravessado; a velocidade
                // da chegada segue ao longo do corrimão (grindBasicoVelRetem), no sentido em que o skate ia
                armadoBasico = false; var fh = Tri.Frente(yaw) * Mathf.Sign(v == 0f ? 1f : v); var dh = dir; dh.y = 0f; dh.Normalize();
                gId = Mathf.Abs(Vector3.Dot(fh, dh)) >= Mathf.Cos(grindBasico5050Graus * Mathf.Deg2Rad) ? "grind_50_50" : "boardslide";
                float vh = Mathf.Abs(v) * grindBasicoVelRetem; if (Mathf.Abs(gV) < vh) gV = (Vector3.Dot(fh, dh) >= 0f ? 1f : -1f) * vh;
                if (Mathf.Abs(gV) < GRIND_VEL_MIN) gV = Mathf.Sign(gV) * GRIND_VEL_MIN;
            }
            cGrind = Manobra(ClipeDoGrind(gId)) ?? cAndar;""")
rep("""            if (trilhos != null) return trilhos;
            trilhos = new""","""            // 22/11 (T33): a lista era montada uma vez só e valia para sempre; se a 1ª busca acontecia antes da cidade carregar (ou
            // numa carga anterior da cena) ela ficava vazia/velha e nenhum corrimão encaixava → refaz quando a cena principal muda
            int cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (trilhos != null && cena == cenaTrilhos && (trilhos.Count > 0 || Time.time - tTrilhos < 2f)) return trilhos;
            cenaTrilhos = cena; tTrilhos = Time.time;
            trilhos = new""")
rep("        static System.Collections.Generic.List<Trilho> trilhos;\n","        static System.Collections.Generic.List<Trilho> trilhos; static int cenaTrilhos; static float tTrilhos;\n")
io.open(p,'w',encoding='utf-8-sig',newline='').write(s); print('aplicado')
