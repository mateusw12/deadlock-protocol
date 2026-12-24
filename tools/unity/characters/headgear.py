# Executado dentro de soldier.py: o que vai na cabeça e nos ombros. Coordenadas da cabeça: origem no centro do crânio, à altura dos olhos.
h = B.head
Hbox = lambda lo, hi: (B.hw(lo), B.hw(hi))
NW = B.only('head', 'neck_01', 'spine_03')
skull = lambda q, g=0.: smin(ellipsoid(q, (0, -.004, .020), (.099 + g, .124 + g, .114 + g)), ellipsoid(q, (0, -.040, -.002), (.092 + g, .092 + g, .092 + g)), .03)


def goggles(lens, up=False):
    e0 = (0, -.006, 0); zc = 0.
    def gog(q, g, hu, hv, r):
        e = ellipsoid(q, e0, (.089 + g, .121 + g, .15 + g)); nose = np.hypot(q[:, 0] / .75, q[:, 2] + .040) - .021
        return smax(smax(smax(e, rrect(q[:, 0], q[:, 2], 0, zc, hu, hv, r), .006), -nose, .008), .042 - q[:, 1], .01)
    fr = lambda q: smax(gog(q, .010, .074, .034, .024), -gog(q, .030, .062, .0235, .017), .003)
    le = lambda q: gog(q, .004, .065, .027, .019)
    st = lambda q: smax(smax(ellipsoid(q, (0, -.008, .004), (.0905, .108, .16)), np.abs(q[:, 2] - .008) - .013, .003), q[:, 1] - .055, .004)
    add('goggles', [(h(fr), HARD), (h(le), lens), (h(st), RUB)], *Hbox((-.13, -.14, -.07), (.13, .16, .07)), 900, vox=.0016, weight='head', uv=1.4, cage=.004)
    hcull.append(h(lambda q: np.maximum(ellipsoid(q, e0, (.086, .118, .15)), np.maximum(rrect(q[:, 0], q[:, 2], 0, 0, .066, .0265, .017), .05 - q[:, 1]))))


if POLICE:
    def brow(q):
        y = q[:, 1]
        return .036 - .072 * smoothstep(.05, -.04, y) if HEAVY else .040 - .012 * smoothstep(.05, .02, y) + .008 * smoothstep(.02, .0, y) * smoothstep(-.05, -.03, y) - .062 * smoothstep(-.045, -.085, y)

    def dome(q):
        d = smax(smax(skull(q), brow(q) - q[:, 2], .004), -skull(q, -.011), .003)
        return d - .0030 * np.exp(-((q[:, 2] - brow(q) - .005) / .004) ** 2) + .0005 * fbm(q, .012, 8)

    def rail(q):
        """trilho lateral"""
        s = smax(skull(q, .006), rrect(q[:, 1], q[:, 2] - .10 * q[:, 1], -.012, .052, .055, .009, .004), .003); return smax(s, .05 - np.abs(q[:, 0]), .003)

    def cups(q):
        Q = q.copy(); Q[:, 0] = np.abs(Q[:, 0])
        return np.minimum(cylinder(Q, (.094, -.004, -.008), (1, 0, .05), .035, .016, .008), np.minimum(cylinder(Q, (.110, -.004, -.008), (1, 0, .05), .022, .006, .003), capsule(Q, (.104, -.010, .02), (.104, -.014, .052), .005)))
    chin = lambda q: smax(smax(smax(ellipsoid(q, (0, .012, -.055), (.079, .098, .092)), -ellipsoid(q, (0, .012, -.055), (.071, .090, .083)), .002), np.abs(q[:, 1] * .838 + (q[:, 2] + .004) * .546) - .008, .002), q[:, 2] - .012, .002)
    KIT = kit.helmet_parts(skull, brow)
    def helmet_new():
        """capacete realista, com os óculos levantados"""
        dm, vel, rl, cp, mic = KIT
        add('helmet', [(h(dm), SHELL), (h(vel), Mat('#121418', .95, denim=.3)), (h(rl), HARD)], *Hbox((-.14, -.17, -.07), (.14, .15, .16)), 1700, vox=.0015, weight='head', uv=1.25, cage=.005, cull=[h(lambda q: skull(q, -.0115))], margin=.0)
        add('headset', [(h(cp), HARD), (h(mic), RUB)], *Hbox((-.13, -.06, -.10), (.13, .13, .08)), 640, vox=.0013, weight='head', uv=1.2, cage=.0035)
        # tira do queixo: assenta na pele, da presilha até a queixeira
        def snap(p, g):
            p = p[None].astype(F)
            for _ in range(6): p = p - grad(B.vol, p, .004) * (B.vol(p) - g)
            return p[0]
        way = [snap(B.hw(c), .0035) for c in ((.074, -.020, -.070), (.069, .000, -.082), (.062, .024, -.095), (.049, .048, -.108), (.032, .068, -.119), (.015, .080, -.123), (0, .083, -.124))]
        legs = [list(zip(way, way[1:]))] + [list(zip(w_, w_[1:])) for w_ in ([snap(B.hw(c), .0045) for c in l_] for l_ in (((.082, .046, .036), (.080, .030, -.005), (.077, .005, -.045), (.074, -.018, -.068)), ((.078, -.066, .010), (.070, -.052, -.030), (.072, -.026, -.066))))]
        lace = lambda P: (lambda Q: union([capsule(Q, a, b, .0045) for l_ in legs for a, b in l_]))(np.abs(P) * A(1, 0, 0) + P * A(0, 1, 1))
        pad_ = lambda P: smax(np.abs(B.vol(P) - .0040) - .0030, np.linalg.norm((P - way[-1]) * A(.55, 1, 1), axis=1) - .0170, .002)
        add('lace', [(lace, VEST), (pad_, RUB), (lambda P: box(np.abs(P) * A(1, 0, 0) + P * A(0, 1, 1), way[0] + A(.0015, 0, 0), (.0042, .0100, .0085), .002), HARD)], way[-1] - A(.11, .18, .03), way[-1] + A(.11, .04, .19), 620, vox=.0013, weight=B.only('head'), uv=1.2, cage=.003)
        fr, le, st = kit.goggles_up(None)
        add('goggles', [(h(fr), RUB), (h(le), LENS), (h(st), VEST)], *Hbox((-.14, -.17, -.03), (.14, .18, .19)), 1150, vox=.0014, weight='head', uv=1.25, cage=.004)
        hcull.append(h(lambda q: np.maximum(skull(q, -.012), .058 - q[:, 2])))
    subs = [(h(dome), SHELL), (h(rail), HARD), (h(cups), HARD)]
    if HEAVY:
        sh = lambda q, g: np.abs(ellipsoid(q, (0, .004, -.018), (.112, .148, .175))) - g
        shield = lambda q: smax(smax(sh(q, .0035), smax(q[:, 2] - .066, -.120 - q[:, 2], .006), .003), .012 - q[:, 1], .004)
        rim = lambda q: smax(smax(sh(q, .0065), np.minimum(np.abs(q[:, 2] - .066), np.abs(q[:, 2] + .117)) - .007, .003), .006 - q[:, 1], .004)
        piv = lambda q: cylinder(np.abs(q) * A(1, 0, 0) + q * A(0, 1, 1), (.110, .014, .050), (1, 0, 0), .017, .008, .003)
        subs += [(h(shield), LENS), (h(rim), HARD), (h(piv), HARD)]
    else:
        subs += [(h(lambda q: smax(smax(skull(q, .009), rrect(q[:, 0], q[:, 2], 0, .084, .021, .022, .005), .003), -q[:, 1], .01)), HARD), (h(chin), RUB)]
        if MARKS:
            def nods(q):
                Q = q.copy(); Q[:, 0] = np.abs(Q[:, 0])
                return union([cylinder(Q, (.026, .118, .128), (0, .55, .83), .0195, .034, .004), box(q, (0, .108, .110), (.034, .017, .012), .004), box(q, (0, .104, .094), (.013, .013, .020), .004)])
            subs.append((h(nods), HARD))

    def helmp(P, N, at):
        q = B.hd(P); z = q[:, 2] - .10 * q[:, 1]; s = at['sub'] == 0
        for lo, hi, m in ((.060, .075, MARK), (.053, .060, MARK2)):
            b = s & (z > lo) & (z < hi); at['col'][b] = m['col']; at['rough'][b] = .45
        at['dirt'][at['sub'] == 3] *= .3 if HEAVY else 1
    if SCOUT: helmet_new()
    else: add('helmet', subs, *Hbox((-.17, -.17, -.19), (.17, .20, .19)), 2600, vox=.0017, weight='head', uv=1.35, paint=helmp, lines=[lambda P, v=v: (lambda q: q[:, 2] - .10 * q[:, 1] - v)(B.hd(P)) * kh for v in (.053, .060, .075)], cage=.006, cull=[h(lambda q: skull(q, -.012))], margin=.0)
    if not SCOUT: hcull.append(h(lambda q: np.maximum(skull(q, -.008), .050 - q[:, 2])))
    if HEAVY:
        hcull.append(h(lambda q: np.maximum(ellipsoid(q, (0, .004, -.018), (.105, .140, .165)), np.maximum(-.085 - q[:, 2], -.01 - q[:, 1]))))
        for sd, sg in (('l', -1), ('r', 1)):
            up, shp = B.limbs['upperarm_' + sd], J['upperarm_' + sd]; o = norm(A(sg * .7, 0, .7) - up.d * (A(sg * .7, 0, .7) @ up.d))

            def pa(P, up=up, shp=shp, o=o):
                q = P - shp; s, c, y = q @ up.d, q @ o, np.abs(q[:, 1] - up.d[1] * (q @ up.d)); r = []
                for s0, s1, g in ((-.060, .050, .034), (.035, .125, .024)):
                    d = smax(np.minimum(up(P, 0.), B.vol(P)) - g - .14 * np.maximum(s - s1 + .05, 0), np.maximum(s0 - s, s - s1 + .10 * y), .005); d = smax(d, -(np.minimum(up(P, 0.), B.vol(P)) - g + .011 - .14 * np.maximum(s - s1 + .05, 0)), .003); r.append(smax(d, .010 - c + .25 * np.maximum(s - .05, 0), .010))
                return r
            c = shp + up.d * .03; iu, ic = B.bi['upperarm_' + sd], B.bi['clavicle_' + sd]
            def pwt(P, iu=iu, ic=ic): W = np.zeros((len(P), len(B.bi)), F); W[:, iu] = .7; W[:, ic] = .3; return W
            add('pauld' + sd.upper(), [(lambda P, pa=pa: pa(P)[0], VEST2), (lambda P, pa=pa: pa(P)[1], VEST)], c - .22, c + .22, 700, vox=.0025, weight=pwt, cage=.006)

        nz_ = J['neck_01'][2]; ny = J['neck_01'][1] + .012

        def guard_(P):
            q = P - A(0, ny, 0); ang = np.arctan2(q[:, 0], q[:, 1]); r = np.hypot(q[:, 0] / 1.08, q[:, 1]) - .108 * k + .15 * (P[:, 2] - nz_)
            return smax(smax(np.abs(r) - .009, P[:, 2] - nz_ - .062 + .040 * np.exp(-(ang / .75) ** 2), .008), nz_ - .055 - P[:, 2], .006)
        add('guard', [(guard_, VEST2)], (-.18, ny - .18, nz_ - .08), (.18, ny + .18, nz_ + .09), 560, vox=.0024, weight=CH, cage=.006)
    if MARKS:
        pk = lambda P: smax(smax(torso(P, .092), rrect(P[:, 0], P[:, 2], 0, ZB + .125 * k, .105, .092, .030), .022), P[:, 1], .01) + stitch(P, ZB + .15 * k, .004) - .002 * fbm(P, .04, 5)
        add('pack', [(pk, VEST2)], (-.2, -.34, ZB - .03), (.2, .02, ZT + .02), 560, vox=.0024, weight=TW, cage=.006, cull=[lambda P: torso(P, .036)], margin=0.)
else:
    zo = lambda P: (P[:, 2] - J['upperarm_r'][2]) / k + 1.462          # altura no corpo antigo, referência pelo ombro
    if SCOUT:
        # boné de sarja: seis gomos com costura dupla, frente mais em pé, aba curva pespontada, ilhoses e disco com o X
        CB = lambda q: .027 - .003 * smoothstep(.06, .0, q[:, 1]) - .022 * smoothstep(-.02, -.09, q[:, 1])          # borda de baixo
        hv = lambda q: B.vol((q * B.kh + B.O).astype(F)) / B.kh          # assenta na cabeça de verdade perto da borda
        C0 = lambda q, g=0.: smin(smin(ellipsoid(q, (0, -.006, .026), (.0815 + g, .1105 + g, .095 + g)), ellipsoid(q, (0, .030, .050), (.066 + g, .080 + g, .067 + g)), .03), hv(q) - .0060 - g, .012)
        def CC(q, g=0.): w = smoothstep(.034, .004, q[:, 2] - CB(q)); return C0(q, g) * (1 - w) + (hv(q) - .0075 - g) * w

        def gomo(q): ang = np.arctan2(q[:, 0], q[:, 1] + .004); r = np.hypot(q[:, 0], q[:, 1] + .004); return np.abs(((ang / np.pi * 3) % 1) - .5) * -1 * (np.pi / 3) * r + (np.pi / 6) * r          # distância até a costura do gomo

        def cap(q):
            e = q[:, 2] - CB(q); s = gomo(q); top = smoothstep(.0, .012, e - .012); d = smax(smax(CC(q), -e, .004), -CC(q, -.0045), .002)
            d = d + DET[0] * (.0012 * gs(s, .0011) - .0005 * step2(s, .002, .0065) + .0006 * gs(s - .0072, .0006)) * top - DET[0] * (.0008 * step2(e, .0, .016) - .0007 * gs(e - .0165, .0007) - .0005 * gs(e - .0035, .0006))
            return d - .0010 * fbm(q, .030, 5) - .0012 * noise(q * A(1, 1, .5), .035, 8) - DET[0] * .0011 * np.exp(-((np.hypot(np.abs(q[:, 0]) - .047, (q[:, 1] - .010) * .8) - .0) / .0045) ** 2) * (e > .05)
        BZ = lambda q: .0370 - 4.0 * q[:, 0] ** 2 - .16 * (q[:, 1] - .085) - 1.1 * np.maximum(q[:, 1] - .085, 0) ** 2

        def brim(q):
            y = q[:, 1] - .088; pl = (np.sqrt((q[:, 0] / .076) ** 2 + (np.maximum(y, 0) / .087) ** 2) ** 1.0 - 1) * .078; r = -pl
            return smax(smax(np.abs(q[:, 2] - BZ(q)) - .0026, pl, .002), -(y + .030), .003) + DET[0] * .0006 * sum(gs(r - v, .0007) for v in (.004, .012, .020, .028, .036))
        btn = lambda q: ellipsoid(q, (0, -.004, .1228), (.0068, .0068, .0036))
        DZ = .0800
        disco = lambda q: smax(smax(CC(q, .0014), -CC(q, -.003), .0008), np.hypot(q[:, 0], q[:, 2] - DZ) - .0205, .0008) + (q[:, 1] < .04) * 1. - DET[0] * .0006 * gs(np.hypot(q[:, 0], q[:, 2] - DZ) - .0192, .0009)

        CAPM = Mat('#6b2410', .92, denim=.7)

        def capl(P, i):
            q = B.hd(P); x, z = q[:, 0], q[:, 2] - DZ; r_ = np.hypot(x, z); v = (r_ - .0205, np.where(r_ < .0165, np.minimum(np.abs(x + z), np.abs(x - z)) * .7071 - .0030, 1.), r_ - .0150)[i]; return np.where(q[:, 1] > .05, v, 1.) * kh

        def capp(P, N, at):
            q = B.hd(P); x, z = q[:, 0], q[:, 2] - DZ; d = (np.hypot(x, z) < .0205) & (q[:, 1] > .05) & (at['sub'] != 1); at['col'][at['sub'] == 3] = CAPM['col']; at['col'][d] = MARK['col']; at['col'][d & (np.minimum(np.abs(x + z), np.abs(x - z)) * .7071 < .0030) & (np.hypot(x, z) < .0150)] = TOP2['col']; at['ao'][d] = np.maximum(at['ao'][d], .9)
            il = np.hypot(np.abs(q[:, 0]) - .047, (q[:, 1] - .010) * .8); at['col'][(at['sub'] == 0) & (il < .0024) & (q[:, 2] > .07)] = (.004, .003, .002); g = (at['sub'] == 0); at['col'][:] = at['col'] * (1 - .25 * g * smoothstep(.016, .0, q[:, 2] - CB(q)))[:, None]          # suor na borda
        add('hat', [(h(cap), CAPM), (h(brim), Mat('#5a1d0d', .92, denim=.7)), (h(btn), CAPM), (h(disco), MARK)], *Hbox((-.13, -.15, -.03), (.13, .21, .15)), 1700, vox=.0014, weight='head', uv=1.35, paint=capp, lines=[lambda P: capl(P, 0), lambda P: capl(P, 1), lambda P: capl(P, 2)], cage=.004, cull=[h(lambda q: CC(q, -.008))], margin=0.)
        hcull.append(h(lambda q: np.maximum(CC(q, -.003), CB(q) + .012 - q[:, 2])))

    if SCOUT or HEAVY:
        def scarf(P):
            q = P - A(0, J['neck_01'][1] + .012, J['neck_01'][2] + .018); ang = np.arctan2(q[:, 0], q[:, 1]); rr = np.hypot(q[:, 0] / 1.03, q[:, 1]); R_ = (.069 if SCOUT else .080) * k; d = None
            # voltas de pano, cada uma inclinada para um lado
            for z0, t1, t2, g, w in ((-.022, .010, .012, .013, .020), (-.002, -.012, .010, .008, .019), (.018, .008, .014, .002, .018)):
                zz = q[:, 2] - z0 + t1 * np.sin(ang + .6) + t2 * np.cos(ang); e = np.hypot((rr - R_ - g) * 1.7, zz) - w; e -= .0022 * np.abs(np.sin(zz * 210 + 2.5 * np.sin(ang * 2 + z0 * 90))) + .002 * fbm(P, .03, 4); d = e if d is None else smin(d, e, .004)
            return d * .7

        def ponta(P):         # ponta do lenço caída no peito
            nz_ = J['neck_01'][2]; v = nz_ - .012 - P[:, 2]; x = P[:, 0] + .012 + .10 * np.maximum(v, 0) * .4; w = .070 - .50 * np.maximum(v, 0) ** 1.12 + .0035 * np.sin(v * 70 + 3 * np.sign(x)); b = d_up(P, .0290) - .0062 * (1 + np.sin(x * 120 * (1 + 3 * np.maximum(v, 0)) + 1.0 + 2 * noise(P, .06, 5))) * smoothstep(-.01, .03, v) - .0015 * fbm(P, .03, 4)
            return smax(smax(smax(b, -(b + .0075), .002), (np.abs(x) - w) * .8, .003), np.maximum(.012 - v, -P[:, 1] + J['neck_01'][1] + .02), .004) * .8
        nk = J['neck_01']; add('scarf', [(scarf, MARK2 if SCOUT else Mat('#6b5a3a', .92, hessian=.8))] + ([(ponta, MARK2)] if SCOUT else []), nk - A(.16, .15, .17), nk + A(.16, .19, .12), 1150 if SCOUT else 800, vox=.0021, weight=(lambda P, a=B.only('neck_01', 'spine_03'), b=CH: (lambda t: a(P) * t + b(P) * (1 - t))(smoothstep(nk[2] - .06, nk[2] - .01, P[:, 2])[:, None])), cage=.006, detail=.6)
    if HEAVY:
        def hat(q):
            ang = np.arctan2(q[:, 0], q[:, 1] + .005); rib = .0020 * np.abs(np.sin(ang * 26)) * DET[0]; e = .026 - .034 * smoothstep(.0, -.09, q[:, 1])
            d = smin(ellipsoid(q, (0, -.006, .036), (.090, .116, .106)) - rib, ellipsoid(q, (0, -.050, .092), (.052, .052, .045)), .05); d = smax(d, e - q[:, 2], .006)
            return smin(d, smax(ellipsoid(q, (0, -.005, .033), (.0965, .124, .15)) - rib, np.abs(q[:, 2] - e - .018) - .021, .008), .004)
        add('hat', [(h(hat), MARK2)], *Hbox((-.14, -.17, -.05), (.14, .15, .17)), 1100, vox=.0018, weight='head', uv=1.25, cage=.005, cull=[h(lambda q: ellipsoid(q, (0, -.006, .036), (.080, .106, .096)))], margin=0.)
        hcull.append(h(lambda q: np.maximum(ellipsoid(q, (0, -.006, .036), (.084, .110, .100)), .048 - q[:, 2])))
        TAIL = Column([(.40, -.030, .300, .24, .250), (.60, -.028, .278, .21, .225), (.86, -.012, .216, .160, .162), (1.02, -.004, .196, .140, .130), (1.10, 0, .186, .135, .122)], 2.4)
        to_t = lambda P: np.stack([P[:, 0] / k, (P[:, 1] - .012) / k, (P[:, 2] - ZW) / k + .985], 1).astype(F)

        def tmid(p): ang = np.arctan2(p[:, 0], -(p[:, 1] + .02)); low = smoothstep(1.0, .60, p[:, 2]); return TAIL(p, 0.) - (.003 + .015 * low) * np.sin(ang * 7.5 + 1.3 * noise(p, (.3, .3, .5), 9) + .6)

        def tail(P):
            p = to_t(P); b = tmid(p); d = smax(b - .002 * fbm(p, .05, 6), -(b + .012), .003); d = smax(d, (.60 + .012 * noise(p * A(1, 1, 0), .06, 3) - p[:, 2]) * .8, .003)
            return smax(smax(d, p[:, 2] - .995, .004), p[:, 1] - .020 + .070 * smoothstep(.95, .60, p[:, 2]), .004) * k

        def tailw(P):
            W = np.zeros((len(P), len(B.bi)), F); z = to_t(P)[:, 2]; t = .38 * smoothstep(.93, .60, z); r = smoothstep(-.10, .10, P[:, 0]); W[:, B.bi['pelvis']] = 1 - t; W[:, B.bi['thigh_r']] = t * r; W[:, B.bi['thigh_l']] = t * (1 - r); return W

        def tpaint(P, N, at): z = to_t(P)[:, 2]; at['col'][(z < .660) & (z > .632)] = MARK['col']
        add('coat', [(tail, TOP)], (-.42, -.42, .50 * k), (.42, .20, ZW + .04), 1900, vox=.0028, weight=tailw, paint=tpaint, lines=[lambda P, v=v: (to_t(P)[:, 2] - v) * k for v in (.632, .660)], cage=.006, chart=lambda C, N: np.where(tmid(to_t(C)) > -.006, 0, 100))
        up, shp = B.limbs['upperarm_l'], J['upperarm_l']; o = norm(A(-.7, 0, .7) - up.d * (A(-.7, 0, .7) @ up.d))

        def pa(P, up=up, shp=shp, o=o):
            q = P - shp; s, c, y = q @ up.d, q @ o, np.abs(q[:, 1]); r = []; b = np.minimum(up(P, 0.), B.vol(P))
            for s0, s1, g in ((-.060, .050, .038), (.035, .125, .027)):
                e = b - g - .14 * np.maximum(s - s1 + .05, 0); d = smax(smax(e, np.maximum(s0 - s, s - s1 + .10 * y), .005), -(e + .011), .003); r.append(smax(d, .010 - c + .25 * np.maximum(s - .05, 0), .010))
            return r
        c = shp + up.d * .03; iu, ic = B.bi['upperarm_l'], B.bi['clavicle_l']
        def pwt(P, iu=iu, ic=ic): W = np.zeros((len(P), len(B.bi)), F); W[:, iu] = .7; W[:, ic] = .3; return W
        add('pauldL', [(lambda P: pa(P)[0], SHELL), (lambda P: pa(P)[1], HARD)], c - .22, c + .22, 750, vox=.0025, weight=pwt, cage=.006)
    if MARKS:
        goggles(LENS)
        HF = [((.0, .10, -.145), (.12, -.01, -.100), .011, .011), ((-.02, .11, -.160), (-.12, -.03, -.110), .011, .012), ((.02, .12, -.180), (.13, .03, -.165), .011, .010), ((.08, .04, -.04), (.03, -.15, -.02), .011, .009), ((-.08, .04, -.05), (-.02, -.15, -.04), .011, .009), ((.09, -.04, -.12), (.02, -.13, -.09), .012, .012)]

        def hood_outer(q, g=0.):
            d = ellipsoid(q, (0, -.014, .012), (.107 + g, .126 + g, .120 + g)); d = smin(d, ellipsoid(q, (0, .086, .070), (.074 + g, .066 + g, .038 + g)), .05); d = smin(d, ellipsoid(q, (0, -.070, -.075), (.088 + g, .088 + g, .125 + g)), .06)
            d = smin(d, ellipsoid(q, (0, .030, -.098), (.098 + g, .100 + g, .072 + g)), .04); return smin(d, ellipsoid(q, (0, -.002, -.180), (.150 + g, .134 + g, .055 + g)), .05)

        def hood(q):
            o = hood_outer(q) - drag_folds(q, HF) - .0035 * fbm(q, .05, 11); z = q[:, 2] + .010
            op = smax((np.sqrt((q[:, 0] / .078) ** 2 + np.where(z > 0, z / .066, z / .080) ** 2) - 1) * .074, .02 - q[:, 1], .02)
            d = smax(o - .005 * np.exp(-((op - .008) / .009) ** 2) * (q[:, 1] > .02), -hood_outer(q, -.013), .006); return smax(smax(d, -op, .006), -.215 - q[:, 2] + .012 * noise(q, .05, 8), .008)
        CLOAK = Mat('#9c451a', .95, hessian=1.); ubase = lambda P, g: union([torso(P, g), B.limbs['upperarm_l'](P, g), B.limbs['upperarm_r'](P, g), B.vol(P, g)], .05)

        def ragged(u, seed, depth, wid=.045):
            i = np.floor(u / wid); f = u / wid - i; hh = lambda m: np.modf(np.abs(np.sin((m + seed) * 127.1) * 43758.5))[0]
            return (depth * ((hh(i) * .65 + .35 * hh(np.floor(u / (wid * .5)) + 7)) * .8 + .55 * (1 - np.exp(-((f - .5) / .5) ** 8)))).astype(F)

        def pmid(P):
            z = zo(P); g = .022 + .046 * smoothstep(1.44, 1.18, z); ang = np.arctan2(P[:, 0], P[:, 1] - .02)
            return ubase(P, 0.) - g - .010 * np.sin(ang * 10 + 2.2 * noise(P, .16, 5)) * smoothstep(1.50, 1.26, z) - .004 * np.sin(ang * 23 + 3 * noise(P, .10, 2)) * smoothstep(1.46, 1.30, z)

        def poncho(P):
            b = pmid(P); x = np.abs(P[:, 0]); z = zo(P); d = smax(b - .002 * fbm(P, .04, 6), -(b + .013), .003); ang = np.arctan2(P[:, 0], P[:, 1] - .02)
            d = smax(d, (1.085 + ragged(np.where(x < .2, ang * .20, P[:, 1] + 3), 3, .040) + .10 * smoothstep(.10, .22, x) - z) * .8, .003)
            for sd in 'lr': up = B.limbs['upperarm_' + sd]; s = (P - up.a) @ up.d; ar = np.arctan2(P[:, 1] - .02, 1.44 - z - .8 * (x - .18)) * .09; d = smax(d, s - .190 + ragged(ar, 11 + (sd == 'l'), .05, .034), .003)
            return smax(d, .066 - np.hypot(x, P[:, 1] - J['neck_01'][1] - .012), .004)

        def ponp(P, N, at):
            z = zo(P); emblem(P, at)
            for lo, hi, m in ((1.155, 1.180, MARK), (1.128, 1.146, MARK2)): at['col'][(z > lo) & (z < hi)] = m['col']
        add('hood', [(h(hood), CLOAK)], *Hbox((-.20, -.22, -.24), (.20, .22, .16)), 2000, vox=.0024, weight=NW, cage=.007, uv=1.1, chart=lambda C, N: np.where(hood_outer(B.hd(C.astype(F))) > -.0085, 0, 100) + (C[:, 0] > 0) * 1)
        add('poncho', [(poncho, CLOAK)], (-.46, -.30, J['upperarm_r'][2] - .43 * k), (.46, .34, J['upperarm_r'][2] + .16), 2600, vox=.0028, weight=lambda P: B.near(P, 16), ws=8, paint=ponp, lines=[lambda P, v=v: (zo(P) - v) * k for v in (1.128, 1.146, 1.155, 1.180)] + EMB, cage=.007, cull=[h(lambda q: hood_outer(q, -.016))], margin=0., chart=lambda C, N: np.where(pmid(C.astype(F)) > -.0065, 0, 100) + (C[:, 1] > .02) * 2)
        hcull.append(h(lambda q: np.maximum(hood_outer(q, -.022), .035 - q[:, 1])))
        jcull = lambda P: np.maximum(np.maximum(ubase(P, .020), 1.235 - zo(P)), np.maximum((P - J['upperarm_l']) @ B.limbs['upperarm_l'].d, (P - J['upperarm_r']) @ B.limbs['upperarm_r'].d) - .10)
        next(p for p in parts if p.name == 'jacket').cull = [jcull]; next(p for p in parts if p.name == 'jacket').margin = 0.
