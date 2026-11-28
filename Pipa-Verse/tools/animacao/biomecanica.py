# Conferidor de BIOMECÂNICA (13/10/2026, LEI do Eduardo: "a biomecânica do corpo humano é uma lei que deve ser seguida à risca").
# Mede TODAS as articulações do esqueleto Genies por geometria (direções dos segmentos no mundo, comparadas ao repouso), sem
# depender dos eixos locais do rig, e compara com os limites humanos. Uso dentro de um gerador ou avulso, pela fila do Blender:
#   exec(open(r"...\tools\animacao\biomecanica.py", encoding="utf-8").read())      # define Biomecanica
#   bio = Biomecanica(bpy.data.objects["Genies"])       # chamar com o esqueleto NO REPOUSO (ação desligada, pose zerada)
#   med = bio.medir()                                   # pose atual → {junta: graus}
#   fora = bio.fora(med)                                # [(junta, valor, limite), ...] — vazio = tudo humano
#   pior, fora = bio.conferir_acao("nome_da_acao", passo=1)   # todos os quadros; devolve o pior de cada junta e as violações
# Convenções: lado 'Right'/'Left'; + = flexão/para a frente; quadril_ext = coxa para trás; joelho_hiperext = canela à frente da coxa.
import bpy, math
from mathutils import Vector, Matrix

LIMITES = {   # graus, amplitude de um adulto comum (fonte: AAOS/Kapandji; margens conservadoras para animação)
    "quadril_flex": (-20, 125),      # − = extensão (coxa para trás, ≤ 20°)
    "quadril_abd": (-25, 60),        # − = adução (cruza a linha do meio); 60 com o quadril flexionado (passar a perna sobre a bike)
    "quadril_rot": (-60, 60),        # giro da coxa em volta do próprio eixo (joelho para fora/dentro)
    "joelho_flex": (0, 140),
    "joelho_hiperext": (0, 5),       # canela à FRENTE da coxa
    "joelho_rot": (-45, 45),         # pé fora do plano quadril–joelho–tornozelo (torção do joelho + inversão/eversão)
    "tornozelo": (-20, 35),          # − = ponta do pé para cima (dorsiflexão), + = para baixo (plantar)  [lei de 01/10]
    "coluna_flex": (-30, 60),        # tronco (quadril→peito): − = para trás
    "coluna_lat": (-30, 30),
    "coluna_rot": (-45, 45),
    "pescoco_flex": (-90, 50),       # extensão (olhar à frente com o tronco curvado na bike: medido −75…−95 nas aprovadas)
    "pescoco_lat": (-40, 40),
    "pescoco_rot": (-70, 70),
    "ombro_flex": (-55, 180),        # − = braço para trás do tronco
    "ombro_abd": (-30, 180),         # − = braço cruzando o corpo
    "cotovelo_flex": (0, 145),
    "cotovelo_hiperext": (0, 5),
    "punho": (-80, 80),              # flexão (+) / extensão (−)
    "punho_lat": (-30, 30),
}


class Biomecanica:
    def __init__(self, arm):
        self.arm = arm; self.W = arm.matrix_world; P = arm.pose.bones; self.P = P
        self.h = lambda b: self.W @ P[b].head
        up = (self.h('Neck') - self.h('Hips')).normalized()
        right = self.h('RightUpLeg') - self.h('LeftUpLeg'); right = (right - up * right.dot(up)).normalized()
        fwd = up.cross(right).normalized()
        if (self.h('RightToeBase') - self.h('RightFoot')).dot(fwd) < 0: fwd = -fwd; right = -right
        self.ax0 = (fwd, right, up)
        self.R0 = {pb.name: (self.W @ pb.matrix).to_3x3().normalized() for pb in P}
        # ângulos do repouso que não são zero (ex.: tornozelo, braços em A, joelho levemente dobrado): descontados
        self.rest = self._bruto()

    def _delta(self, b): return (self.W @ self.P[b].matrix).to_3x3().normalized() @ self.R0[b].inverted()
    def _frame(self, b):
        D = self._delta(b); return tuple((D @ a).normalized() for a in self.ax0)       # (fwd, right, up) do segmento agora
    @staticmethod
    def _d(a, b): return (b - a).normalized()
    @staticmethod
    def _signed(a, b, eixo):
        a = (a - eixo * a.dot(eixo)); b = (b - eixo * b.dot(eixo))
        if a.length < 1e-6 or b.length < 1e-6: return 0.0
        a.normalize(); b.normalize()
        return math.degrees(math.atan2(a.cross(b).dot(eixo), a.dot(b)))
    @staticmethod
    def _asin(x): return math.degrees(math.asin(max(-1.0, min(1.0, x))))

    def _bruto(self):
        h = self.h; m = {}
        fp, rp, upp = self._frame('Hips')
        fc, rc, upc = self._frame('Spine2')
        fh, rh, uph = self._frame('Head')
        # coluna (quadril → peito) e pescoço (peito → cabeça)
        m['coluna_flex'] = math.degrees(math.atan2(upc.dot(fp), upc.dot(upp))); m['coluna_lat'] = self._asin(upc.dot(rp)); m['coluna_rot'] = self._signed(rp, rc, upp)
        m['pescoco_flex'] = math.degrees(math.atan2(uph.dot(fc), uph.dot(upc))); m['pescoco_lat'] = self._asin(uph.dot(rc)); m['pescoco_rot'] = self._signed(rc, rh, upc)
        for l in ('Right', 'Left'):
            out = rp if l == 'Right' else -rp
            # quadril
            t = self._d(h(l + 'UpLeg'), h(l + 'Leg'))
            hf = math.atan2(t.dot(fp), -t.dot(upp))
            m[l + '_quadril_flex'] = math.degrees(hf); m[l + '_quadril_abd'] = self._asin(t.dot(out))
            # geometria pura (sem depender do giro dos ossos): plano da perna = quadril–joelho–tornozelo
            s = self._d(h(l + 'Leg'), h(l + 'Foot')); f = self._d(h(l + 'Foot'), h(l + 'ToeBase')); ang = math.degrees(t.angle(s))
            n_leg = t.cross(s) if ang > 15 else t.cross(f)
            if n_leg.length < 1e-6: n_leg = out.copy()
            n_leg.normalize()
            if n_leg.dot(out) < 0: n_leg = -n_leg
            m[l + '_quadril_rot'] = self._signed(out, n_leg, t) * (1 if l == 'Right' else -1)    # + = rotação externa (joelho para fora)
            # joelho: "frente" da coxa = frente do corpo girada pela flexão do quadril (coxa horizontal → frente para cima)
            frente_t = (fp * math.cos(hf) + upp * math.sin(hf)); frente_t = (frente_t - t * frente_t.dot(t)).normalized()
            dobra = s - t * t.dot(s)
            if dobra.length > 1e-6:
                dobra.normalize(); para_frente = dobra.dot(frente_t)
                m[l + '_joelho_flex'] = ang if para_frente <= 0.25 else 0.0; m[l + '_joelho_hiperext'] = ang if para_frente > 0.25 else 0.0
            else: m[l + '_joelho_flex'] = 0.0; m[l + '_joelho_hiperext'] = 0.0
            m[l + '_joelho_rot'] = self._asin(f.dot(n_leg)) * (1 if l == 'Right' else -1)          # pé saindo do plano da perna
            # tornozelo
            m[l + '_tornozelo'] = math.degrees(s.angle(f))
            # ombro (braço no referencial do peito) e cotovelo
            outc = rc if l == 'Right' else -rc
            a = self._d(h(l + 'Arm'), h(l + 'ForeArm'))
            m[l + '_ombro_flex'] = math.degrees(math.atan2(a.dot(fc), -a.dot(upc))); m[l + '_ombro_abd'] = self._asin(a.dot(outc))
            # cotovelo: o rig não guarda o giro anatômico do úmero, então a hiperextensão só é afirmada no caso claro —
            # braço baixo/à frente do tronco e antebraço dobrando PARA TRÁS do corpo (o cotovelo humano não dobra para trás)
            fr_ = self._d(h(l + 'ForeArm'), h(l + 'Hand')); ang = math.degrees(a.angle(fr_))
            dobra = fr_ - a * a.dot(fr_)
            m[l + '_cotovelo_flex'] = ang; m[l + '_cotovelo_hiperext'] = 0.0
            if dobra.length > 1e-6 and ang > 8:
                dobra.normalize()
                if dobra.dot(fc) < -0.6 and m[l + '_ombro_flex'] < 100 and m[l + '_ombro_abd'] < 60: m[l + '_cotovelo_hiperext'] = ang
            # punho
            ffa, rfa, _ = self._frame(l + 'ForeArm')
            hd = self._d(h(l + 'Hand'), h(l + 'HandMiddle1')); ang = math.degrees(fr_.angle(hd))
            dobra = hd - fr_ * fr_.dot(hd)
            if dobra.length > 1e-6:
                dobra.normalize(); m[l + '_punho'] = ang * dobra.dot(ffa); m[l + '_punho_lat'] = ang * dobra.dot(rfa) * (1 if l == 'Right' else -1)
            else: m[l + '_punho'] = 0.0; m[l + '_punho_lat'] = 0.0
        return m

    def medir(self):
        b = self._bruto(); r = self.rest; m = {}
        for k, v in b.items():
            base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k
            if base == 'tornozelo':
                m[k] = -(v - r[k])            # ângulo canela×pé cresce com a ponta para CIMA; a lei usa − = cima, + = baixo
            elif base in ('punho', 'punho_lat', 'coluna_flex', 'coluna_lat', 'pescoco_flex', 'pescoco_lat', 'joelho_rot'):
                m[k] = v - r[k]               # desconta o repouso (braços em A…)
            elif base in ('joelho_flex', 'cotovelo_flex'):
                m[k] = max(0.0, v - r[k])
            else: m[k] = v
        return m

    def fora(self, m, folga=0.5):
        out = []
        for k, v in m.items():
            base = k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k
            lo, hi = LIMITES[base]
            if v < lo - folga or v > hi + folga: out.append((k, round(v, 1), (lo, hi)))
        return out

    def conferir_acao(self, nome, passo=1, q0=None, q1=None):
        """Roda a ação quadro a quadro; devolve (pior {junta: (valor, quadro)}, fora [(quadro, junta, valor, limite)])."""
        sc = bpy.context.scene; ad = self.arm.animation_data; antes = ad.action; ad.action = bpy.data.actions[nome]
        fr = bpy.data.actions[nome].frame_range; a, b = (int(fr[0]) if q0 is None else q0), (int(fr[1]) if q1 is None else q1)
        pior = {}; fora = []
        for f in range(a, b + 1, passo):
            sc.frame_set(f); bpy.context.view_layer.update(); m = self.medir()
            for k, v in m.items():
                if k not in pior or abs(v) > abs(pior[k][0]): pior[k] = (round(v, 1), f)
            for k, v, lim in self.fora(m): fora.append((f, k, v, lim))
        ad.action = antes; sc.frame_set(a)
        return pior, fora

    @staticmethod
    def resumo(pior, fora):
        if not fora: txt = "BIOMECÂNICA OK — todas as juntas dentro dos limites humanos"
        else:
            juntas = {}
            for f, k, v, lim in fora: juntas.setdefault(k, []).append((f, v))
            txt = "BIOMECÂNICA FORA: " + "; ".join(f"{k} {min(x[1] for x in q):+.0f}…{max(x[1] for x in q):+.0f}° (limite {LIMITES[k.split('_',1)[1] if k.startswith(('Right_','Left_')) else k]}) q{min(x[0] for x in q)}–{max(x[0] for x in q)}" for k, q in juntas.items())
        return txt
