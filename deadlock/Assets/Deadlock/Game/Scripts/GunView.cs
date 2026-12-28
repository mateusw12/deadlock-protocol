using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Arma, granada, escudo e mãos em primeira pessoa. Os números são os de ViewModel.ts, nos eixos da web; só a troca para o Unity muda.
    /// Usa a câmera do jogo: o conjunto é encolhido em direção ao olho, para não atravessar parede, e alargado para parecer visto a 54 graus.
    /// </summary>
    public sealed class GunView : MonoBehaviour
    {
        private const float Shrink = 0.3f, PumpTravel = 0.055f, ShellNear = 0.03f, ShellFar = 0.17f, InspectTime = 1.9f, DrawTime = 0.45f;

        private sealed class Gun
        {
            public WeaponId Id; public GameObject Go; public Transform Mag, Bolt, Lever, Pump, Barrels, Muzzle, Eject; public Vector3 MagAt, BoltAt, PumpAt, Sight; public bool Reflex;
            /// <summary>Acessórios montados, e a boca e a mira da arma sem eles.</summary>
            public AttachmentId[] Kit; public readonly List<GameObject> Parts = new List<GameObject>(); public Transform Tip; public Vector3 Iron; public bool Own; public float Eye;
        }

        private static readonly Dictionary<WeaponId, Vector3> Hip = new Dictionary<WeaponId, Vector3>
        {
            { WeaponId.Pistol, new Vector3(0.115f, -0.165f, -0.42f) }, { WeaponId.Smg, new Vector3(0.12f, -0.2f, -0.36f) }, { WeaponId.Carbine, new Vector3(0.12f, -0.205f, -0.36f) }, { WeaponId.Shotgun, new Vector3(0.125f, -0.2f, -0.37f) }, { WeaponId.Marksman, new Vector3(0.13f, -0.21f, -0.35f) },
            { WeaponId.Revolver, new Vector3(0.115f, -0.165f, -0.42f) }, { WeaponId.Bullpup, new Vector3(0.12f, -0.2f, -0.34f) }, { WeaponId.Drum, new Vector3(0.125f, -0.205f, -0.36f) }, { WeaponId.Dmr, new Vector3(0.125f, -0.205f, -0.35f) }, { WeaponId.Lmg, new Vector3(0.13f, -0.215f, -0.35f) },
            { WeaponId.Autopistol, new Vector3(0.115f, -0.165f, -0.42f) }, { WeaponId.Pdw, new Vector3(0.12f, -0.2f, -0.34f) }, { WeaponId.Battle, new Vector3(0.125f, -0.205f, -0.36f) }, { WeaponId.Scout, new Vector3(0.12f, -0.205f, -0.36f) }, { WeaponId.Lever, new Vector3(0.12f, -0.195f, -0.36f) },
            { WeaponId.Rotary, new Vector3(0.13f, -0.24f, -0.34f) }, { WeaponId.Minigun, new Vector3(0.15f, -0.265f, -0.36f) }, { WeaponId.Pump, new Vector3(0.125f, -0.2f, -0.37f) }, { WeaponId.Antimat, new Vector3(0.14f, -0.225f, -0.35f) }, { WeaponId.Precision, new Vector3(0.125f, -0.205f, -0.35f) },
            { WeaponId.Knife, new Vector3(0.15f, -0.16f, -0.4f) }, { WeaponId.Karambit, new Vector3(0.15f, -0.16f, -0.4f) }, { WeaponId.Machete, new Vector3(0.16f, -0.17f, -0.4f) },
            { WeaponId.Magnum, new Vector3(0.115f, -0.165f, -0.42f) }, { WeaponId.Sawnoff, new Vector3(0.12f, -0.18f, -0.4f) }, { WeaponId.Grease, new Vector3(0.12f, -0.2f, -0.36f) }, { WeaponId.Support, new Vector3(0.125f, -0.205f, -0.36f) }, { WeaponId.Silent, new Vector3(0.12f, -0.2f, -0.35f) },
        };
        /// <summary>Distância do olho à mira.</summary>
        private static float EyeOf(WeaponId id) => id switch
        {
            WeaponId.Pistol => 0.36f, WeaponId.Revolver => 0.36f, WeaponId.Autopistol => 0.36f, WeaponId.Smg => 0.24f, WeaponId.Shotgun => 0.24f, WeaponId.Drum => 0.24f, WeaponId.Lever => 0.24f, WeaponId.Marksman => 0.12f, WeaponId.Scout => 0.12f, WeaponId.Antimat => 0.12f, WeaponId.Precision => 0.12f,
            WeaponId.Dmr => 0.1f, WeaponId.Lmg => 0.2f, WeaponId.Rotary => 0.3f, WeaponId.Minigun => 0.34f, WeaponId.Pump => 0.26f, WeaponId.Knife => 0.4f, WeaponId.Karambit => 0.4f, WeaponId.Machete => 0.4f, WeaponId.Magnum => 0.36f, WeaponId.Sawnoff => 0.36f, WeaponId.Grease => 0.24f, _ => 0.22f,
        };
        /// <summary>Para onde o carregador sai na recarga.</summary>
        private static Vector3 MagOut(WeaponId id) => id switch { WeaponId.Revolver => new Vector3(-0.1f, -0.03f, 0), WeaponId.Pdw => new Vector3(-0.8f, -0.25f, 0.25f), WeaponId.Pump => new Vector3(-0.2f, -1, 0.35f), WeaponId.Sawnoff => new Vector3(-0.14f, -0.12f, 0.32f), _ => Vector3.down };

        /// <summary>Quanto a mão anda com os cartuchos do Bacamarte: eles descem com os canos abertos antes de sair.</summary>
        private static Vector3 Shells(Gun g, Vector3 slid)
        {
            Vector3 rest = new Vector3(0, 0.076f, -0.055f), pin = g.Barrels.localPosition; var turn = g.Barrels.localRotation; turn.y = -turn.y; turn.z = -turn.z; pin.x = 0;
            return pin + turn * (rest - pin + slid) - rest;
        }
        /// <summary>Quanto os canos do Bacamarte descem para abrir, em graus.</summary>
        private const float BreakOpen = 42;
        private static bool Slide(WeaponId id) => id == WeaponId.Pistol || id == WeaponId.Autopistol || id == WeaponId.Magnum;

        // Faca: preparo, contato e fim de cada golpe. Posição e rotação somadas ao repouso.
        private static readonly float[] Rest = new float[6], Look = { -0.11f, 0.07f, 0.03f, 0.55f, 0.95f, -0.5f };
        private static readonly float[][] Right = { new[] { 0.1f, 0.09f, 0.04f, 0.25f, -0.7f, -0.35f }, new[] { -0.12f, 0.11f, -0.12f, 0.08f, 0.3f, -0.75f }, new[] { -0.27f, 0.05f, -0.03f, 0, 1.05f, -0.9f } },
            LeftCut = { new[] { -0.27f, 0.07f, -0.02f, 0.05f, 1.1f, 0.5f }, new[] { -0.12f, 0.09f, -0.13f, 0.08f, 0.25f, 0.95f }, new[] { 0.1f, 0.03f, 0, 0, -0.7f, 0.8f } },
            Stab = { new[] { 0.05f, 0.04f, 0.13f, 0.12f, -0.05f, -0.2f }, new[] { -0.13f, 0.1f, -0.2f, 0.06f, 0.02f, -0.35f }, new[] { -0.13f, 0.09f, -0.17f, 0.03f, 0.04f, -0.4f } };
        // Coronhada: a arma comprida gira e a coronha vai à frente; a curta sobe e desce com o punho.
        private static readonly float[][] Stock = { new[] { 0.07f, -0.03f, 0.09f, 0.1f, 0.25f, 0.15f }, new[] { -0.02f, 0.1f, -0.3f, 0.35f, -1.9f, -0.3f }, new[] { -0.1f, 0.09f, -0.36f, 0.25f, -2.1f, -0.35f } },
            Grip = { new[] { 0.02f, 0.11f, 0.08f, 0.75f, 0, 0.1f }, new[] { -0.07f, 0.03f, -0.18f, -0.35f, 0.15f, 0.2f }, new[] { -0.08f, -0.02f, -0.15f, -0.5f, 0.15f, 0.25f } };
        private static readonly Vector3 Ring = new Vector3(0, -0.063f, 0.023f);

        private Camera _cam; private Transform _eye, _rig, _carry; private HandRig _hands; private readonly Dictionary<WeaponId, Gun> _guns = new Dictionary<WeaponId, Gun>(); private readonly Dictionary<GrenadeId, (GameObject Go, Transform Pin, Vector3 At)> _nades = new Dictionary<GrenadeId, (GameObject, Transform, Vector3)>();
        private readonly TurnSway _sway = new TurnSway(); private readonly RecoilSpring _recoil = new RecoilSpring(); private readonly GrenadeHold _nade = new GrenadeHold(); private ShieldHold _shield; private Transform _plate; private Renderer _dot; private Mesh _dotMesh;
        private float _bob, _pace, _roll, _boltT, _reloadT, _reloadLen, _feed, _lower = 1, _sprint, _land, _leverT, _swingT = -1, _swingLen = 1, _windup = 0.1f, _inspectT, _drawT; private float[][] _path = Stab; private readonly float[] _pose = new float[6]; private float _wide = 1;
        private Vector3 v, e;
        public WeaponId Current { get; private set; } = WeaponId.Pistol;
        public bool HasHands => _hands != null;

        public static GunView Create(Camera cam)
        {
            var go = new GameObject("Primeira pessoa"); go.transform.SetParent(cam.transform, false); var g = go.AddComponent<GunView>(); g._cam = cam; g._eye = go.transform; g._eye.localRotation = Quaternion.Euler(0, 180, 0);
            Transform Node(string n) { var t = new GameObject(n).transform; t.SetParent(g._eye, false); return t; }
            g._rig = Node("Arma"); g._carry = Node("Escudo"); g._hands = HandRig.Create(g._rig); g._dotMesh = Disc(0.0013f); g._dot = MeshKit.Show("Ponto da mira", g._eye, g._dotMesh, Paint.Of("glowRed", 0xffffff, false), false); g._dot.transform.localPosition = new Vector3(0, 0, -0.5f); g._dot.enabled = false; return g;
        }

        /// <summary>Ponto redondo da mira que já vem na arma, com as duas faces.</summary>
        private static Mesh Disc(float r)
        {
            const int n = 16; var v = new Vector3[n + 1]; var t = new int[n * 6];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); int b = i + 1, c = (i + 1) % n + 1; t[i * 6 + 1] = b; t[i * 6 + 2] = c; t[i * 6 + 4] = c; t[i * 6 + 5] = b; }
            var m = new Mesh { name = "ponto", vertices = v, triangles = t }; m.RecalculateNormals(); return m;
        }

        private void OnDestroy() { _hands?.Dispose(); if (_dotMesh != null) Destroy(_dotMesh); }

        private static void Dress(GameObject go) { foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off; foreach (var l in go.GetComponentsInChildren<LODGroup>(true)) l.ForceLOD(0); }

        /// <summary>Carrega a arma na primeira vez que ela aparece.</summary>
        private Gun Of(WeaponId id)
        {
            if (_guns.TryGetValue(id, out var g)) return g; var prefab = ArtLibrary.Weapon(Names.Of(id)); g = new Gun { Id = id }; _guns[id] = g; if (prefab == null) { g.Go = new GameObject(id + " sem modelo"); g.Go.transform.SetParent(_rig, false); g.Sight = new Vector3(0, 0.1f, 0); return g; }
            g.Go = Instantiate(prefab, _rig, false); g.Go.name = id.ToString(); Dress(g.Go); var t = g.Go.transform; g.Mag = t.Find("mag"); g.Bolt = t.Find("bolt"); g.Lever = t.Find("lever"); g.Pump = t.Find("pump"); g.Barrels = t.Find("barrels"); g.Muzzle = t.Find("muzzle"); g.Eject = t.Find("eject"); g.Reflex = t.Find("lens") != null;
            // Os cartuchos descem com os canos.
            if (id == WeaponId.Sawnoff && g.Mag != null && g.Barrels != null) g.Mag.SetParent(g.Barrels, true);
            if (g.Mag != null) g.MagAt = g.Mag.localPosition; if (g.Bolt != null) g.BoltAt = g.Bolt.localPosition; if (g.Pump != null) g.PumpAt = g.Pump.localPosition; var s = t.Find("sight"); g.Sight = s != null ? new Vector3(-s.localPosition.x, s.localPosition.y, s.localPosition.z) : new Vector3(0, 0.1f, 0); g.Tip = g.Muzzle; g.Iron = g.Sight; g.Own = g.Reflex; g.Go.SetActive(false); return g;
        }

        /// <summary>Ampliação da luneta de combate da ficha, montada ou já da arma; 0 se não há. A de precisão é `WeaponDef.Scope`.</summary>
        public static int ScopePower(WeaponDef d)
        {
            if (d.Scope) return 0;
            if (d.Kit != null) foreach (var id in d.Kit) if (id == AttachmentId.Scope2 || id == AttachmentId.Scope4) return id == AttachmentId.Scope4 ? 4 : 2;
            return d.Id == WeaponId.Scout || d.Id == WeaponId.Dmr ? 2 : 0;
        }

        /// <summary>Monta na arma os acessórios da ficha. Mira nova esconde a que já vinha; boca nova muda de onde saem clarão e traçante.</summary>
        private static void Fit(Gun g, AttachmentId[] kit)
        {
            foreach (var p in g.Parts) Destroy(p); g.Parts.Clear(); g.Kit = kit; g.Muzzle = g.Tip; g.Sight = g.Iron; g.Reflex = g.Own; g.Eye = 0; var gun = g.Go.transform;
            void Own(bool on) { foreach (var n in new[] { "optic", "lens" }) { var t = gun.Find(n); if (t != null) t.gameObject.SetActive(on); } }
            Own(true); if (g.Mag != null) g.Mag.localScale = Vector3.one; if (kit == null) return;
            foreach (var id in kit)
            {
                var slot = Attachments.Get(id).Slot; if (id == AttachmentId.BigMag && g.Mag != null) g.Mag.localScale = new Vector3(1, 1.28f, 1);
                var at = slot switch { AttachmentSlot.Muzzle => g.Tip, AttachmentSlot.Sight => gun.Find("mount_sight"), AttachmentSlot.Under => gun.Find("mount_under"), AttachmentSlot.Side => gun.Find("mount_side"), AttachmentSlot.Magazine => id == AttachmentId.FastMag ? gun.Find("mount_mag") : null, AttachmentSlot.Stock => gun.Find("mount_stock"), _ => null };
                var prefab = at != null ? ArtLibrary.Item("attachments/" + Names.Of(id)) : null; if (prefab == null) continue;
                // A mira anda com o ferrolho da pistola; o que é do carregador, com ele.
                var go = Instantiate(prefab, gun, false); var t = go.transform; t.localPosition = at.localPosition; t.localScale = at.localScale; Dress(go); g.Parts.Add(go);
                if (slot == AttachmentSlot.Side) t.localScale = new Vector3(-1, 1, 1);
                if (slot == AttachmentSlot.Magazine && g.Mag != null) t.SetParent(g.Mag, true);
                if (slot == AttachmentSlot.Muzzle && t.Find("muzzle") is Transform tip) g.Muzzle = tip;
                if (slot == AttachmentSlot.Sight && t.Find("eye") is Transform eye)
                {
                    var c = at.localPosition + eye.localPosition; g.Sight = new Vector3(-c.x, c.y, c.z); g.Reflex = false; Own(false); g.Eye = id == AttachmentId.Scope2 || id == AttachmentId.Scope4 ? 0.055f : 0;
                    if (g.Bolt != null && Slide(g.Id)) t.SetParent(g.Bolt, true);
                }
            }
        }

        public void SetWeapon(WeaponId id)
        {
            _nade.Show(GrenadeId.None); foreach (var n in _nades.Values) n.Go.SetActive(false); Of(id); Current = id; _hands?.SetWeapon(id); _lower = 1; _sway.Rebase(); _reloadT = _reloadLen = _feed = _leverT = _inspectT = 0; _swingT = -1; _drawT = Weapons.Get(id).Melee != null ? DrawTime : 0;
            foreach (var kv in _guns) kv.Value.Go.SetActive(kv.Key == id);
        }

        public void HoldGrenade(GrenadeId id)
        {
            SetWeapon(Current); foreach (var g in _guns.Values) g.Go.SetActive(false); _drawT = 0; _nade.Show(id); _hands?.HoldGrenade(id);
            if (!_nades.TryGetValue(id, out var n)) { var prefab = ArtLibrary.Item("grenades/" + Names.Of(id)); if (prefab == null) return; var go = Instantiate(prefab, _rig, false); Dress(go); var pin = go.transform.Find("pin"); _nades[id] = n = (go, pin, pin != null ? pin.localPosition : Vector3.zero); }
            n.Go.SetActive(true);
        }

        /// <summary>Pode aparecer no meio da partida, comprado.</summary>
        public void SetShield(bool on)
        {
            if (on == (_plate != null)) { if (_plate != null) _plate.gameObject.SetActive(true); return; }
            if (!on) { Destroy(_plate.gameObject); _plate = null; _shield = null; return; }
            var prefab = ArtLibrary.Item("gear/shield"); if (prefab == null) return; var go = Instantiate(prefab, _carry, false); Dress(go); _plate = go.transform; _shield = new ShieldHold(); var w = _plate.Find("window"); if (w != null) _shield.Window = new Vec3(-w.localPosition.x, w.localPosition.y, w.localPosition.z);
        }

        public void Rebase() => _sway.Rebase();
        public void Fire(float strength) { _recoil.V += 1.6f + strength * 0.75f; _roll = (Random.value - 0.5f) * 0.05f * strength; _boltT = 1; _leverT = 0.52f; _hands?.PullTrigger(); }
        public void Swing(MeleeKind kind, int side, float seconds, float windup) { _path = kind == MeleeKind.Butt ? Weapons.Get(Current).Slot == WeaponSlot.Sidearm ? Grip : Stock : kind == MeleeKind.Stab ? Stab : side > 0 ? Right : LeftCut; _swingLen = seconds; _windup = windup; _swingT = 0; _inspectT = 0; }
        /// <summary>Tranco da lâmina ao encontrar corpo ou parede.</summary>
        public void Jolt() { _recoil.V += 1.5f; _roll += (Random.value - 0.5f) * 0.12f; }
        public void ShieldHit(float u, float w, bool raised) { if (raised && _shield != null) _shield.Hit(u, w); else Jolt(); }
        public void Inspect() { if (_inspectT <= 0) _inspectT = InspectTime; }
        public void Reload(float seconds) { _reloadLen = _reloadT = seconds; }
        public void StopReload() => _reloadT = 0;
        /// <summary>Bombeia sem atirar, depois de a mão voltar à telha.</summary>
        public void Rack() => _leverT = 0.6f;
        public void Landed(float speed) => _land = Mathf.Min(1, speed / 9);

        public void Show(bool on) { if (_eye.gameObject.activeSelf != on) _eye.gameObject.SetActive(on); }

        /// <summary>`yaw` e `pitch` são o giro do jogador, no Core; `aimed` e `guard`, a mira e o escudo entre os dois últimos passos.</summary>
        public void Tick(float dt, Player p, float yaw, float pitch, float aimed, float guard, bool reduce)
        {
            var g = Of(Current); if (p.Weapon.Def.Id == Current && g.Kit != p.Weapon.Def.Kit) Fit(g, p.Weapon.Def.Kit); float vm = Mathf.Lerp(54, g.Eye > 0 ? 28 : 44, aimed); _wide = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(vm * 0.5f * Mathf.Deg2Rad); _eye.localScale = new Vector3(Shrink * _wide, Shrink * _wide, Shrink);
            float aim = aimed * aimed * (3 - 2 * aimed), speed = Mathf.Sqrt(p.Vel.X * p.Vel.X + p.Vel.Z * p.Vel.Z), k = reduce ? 0.35f : 1; static float Damp(float a, float b, float l, float t) => GunMotionRules.Damp(a, b, l, t);
            _bob += dt * (p.Grounded ? 2.2f + speed * 1.55f : 0.5f); _pace = Damp(_pace, p.Grounded ? Mathf.Min(6, speed) : 0, 30, dt); float amp = Mathf.Min(1, _pace / 6) * (1 - aim * 0.88f) * k;
            _sway.Update(dt, yaw, pitch); _recoil.Update(dt); float rx = (float)_recoil.X; _roll = Damp(_roll, 0, 12, dt); _boltT = Mathf.Max(0, _boltT - dt * 14); _lower = Damp(_lower, p.Switching > 0.2f ? 1 : 0, 13, dt); _sprint = Damp(_sprint, p.Sprinting && _swingT < 0 ? 1 : 0, 9, dt); _land = Damp(_land, 0, 9, dt);
            float breathe = Mathf.Sin(_bob * 0.35f) * 0.0018f * (1 - aim * 0.7f) * k; var hip = Hip[Current]; v = Vector3.Lerp(hip, new Vector3(-g.Sight.x, -g.Sight.y, -(g.Eye > 0 ? g.Eye : EyeOf(Current)) - g.Sight.z), aim); float sw = (1 - aim * 0.8f) * k;
            v.x += Mathf.Sin(_bob) * 0.011f * amp + _sway.X * 0.0035f * sw; v.y += -Mathf.Abs(Mathf.Cos(_bob)) * 0.012f * amp + breathe - _sway.Y * 0.003f * sw - _land * 0.05f; v.z += rx * 0.075f * (1 - aim * 0.35f);
            e = new Vector3(rx * 0.11f * (1 - aim * 0.75f) + _sway.Y * 0.012f * sw, _sway.X * 0.016f * sw, _roll + _sway.X * 0.012f * sw + Mathf.Sin(_bob) * 0.01f * amp);
            float s = _sprint * (1 - aim); v += new Vector3(-0.03f, -0.035f, 0.05f) * s; e += new Vector3(-0.28f, 0.62f, 0.16f) * s; v.y -= _lower * 0.24f; e.x -= _lower * 0.7f;
            // Escudo levantado: a outra mão recolhe a arma para trás da placa.
            float cover = guard * guard * (3 - 2 * guard); v += new Vector3(0.06f, -0.13f, 0.17f) * cover; e.x += cover * 0.85f; e.z -= cover * 0.15f;

            var f = new HandFrame { Dt = dt };
            if (_nade.Active)
            {
                var kh = Hip[WeaponId.Knife]; f.Body = new Rigid(v - hip + kh, Rigid.Turn(e)); Vec3 pos = new Vec3(v.x, v.y, v.z), eul = new Vec3(e.x, e.y, e.z); var h = _nade.Pose(dt, p.Hand, new Vec3(hip.x, hip.y, hip.z), ref pos, ref eul); v = new Vector3(pos.X, pos.Y, pos.Z); e = new Vector3(eul.X, eul.Y, eul.Z);
                f.Grenade = true; f.Pull = h.Pull; f.Open = h.Open; if (h.Free.HasValue) f.Free = new Vector3(h.Free.Value.X, h.Free.Value.Y, h.Free.Value.Z); if (_nades.TryGetValue(_nade.Id, out var n)) n.Go.SetActive(_nade.InHand);
            }
            else if (p.Weapon.Def.Melee != null) { f.Body = new Rigid(v, Rigid.Turn(e)); Knife(dt, g, ref f); }
            else { Stroke(dt, out var a, out var want, out float t); Ease(dt, a, want, t); v += new Vector3(_pose[0], _pose[1], _pose[2]); e += new Vector3(_pose[3], _pose[4], _pose[5]); }

            var dir = MagOut(Current); float mag = 0; bool magOn = true;
            if (g.Pump != null)
            {
                // Um cartucho por volta: sobe até a janela, entra, e a mão desce para buscar outro.
                _feed = Damp(_feed, _reloadT > 0 ? 1 : 0, 15, dt); _reloadT = Mathf.Max(0, _reloadT - dt); float t = _reloadLen > 0 ? 1 - _reloadT / _reloadLen : 1, l = _feed; e.z -= 0.34f * l; e.x += 0.16f * l; v.y += 0.03f * l; v.x -= 0.03f * l;
                if (_reloadT > 0) { mag = Mathf.Lerp(ShellFar, ShellNear, Rigid.Smooth(t, 0.05f, 0.55f) * (1 - Rigid.Smooth(t, 0.72f, 1))); magOn = t < 0.62f; v.y += Mathf.Sin(Mathf.Clamp01((t - 0.5f) / 0.2f) * Mathf.PI) * 0.005f; } else mag = ShellNear * l;
                f.Reach = l;
            }
            else if (_reloadT > 0)
            {
                _reloadT = Mathf.Max(0, _reloadT - dt); float t = 1 - _reloadT / _reloadLen, tilt = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Min(1, t * 1.15f) * Mathf.PI)), 0.6f); e.z -= 0.42f * tilt; e.x += 0.2f * tilt; v.y += 0.02f * tilt; v.x -= 0.03f * tilt;
                mag = (Rigid.Smooth(t, 0.12f, 0.34f) - Rigid.Smooth(t, 0.48f, 0.72f)) * 0.3f; magOn = !(t > 0.34f && t < 0.48f); f.Reach = Rigid.Smooth(t, 0.02f, 0.14f) * (1 - Rigid.Smooth(t, 0.76f, 0.92f));
                if (t > 0.76f && t < 0.9f) _boltT = Mathf.Max(_boltT, Mathf.Sin((t - 0.76f) / 0.14f * Mathf.PI)); if (Mathf.Abs(t - 0.72f) < 0.04f) v.y += 0.008f;
            }
            if (g.Mag != null) { var at = dir * mag; g.Mag.localPosition = g.MagAt + new Vector3(-at.x, at.y, at.z); bool on = magOn || Current == WeaponId.Revolver; if (g.Mag.gameObject.activeSelf != on) g.Mag.gameObject.SetActive(on); }
            if (g.Lever != null)
            {
                _leverT = Mathf.Max(0, _leverT - dt); float open = Mathf.Sin(Mathf.Clamp01((0.52f - _leverT - 0.12f) / 0.4f) * Mathf.PI); if (_reloadT <= 0) _boltT = _leverT > 0 ? open : 0; g.Lever.localRotation = Quaternion.Euler(open * 0.95f * Mathf.Rad2Deg, 0, 0); f.Lever = open; e.z -= open * 0.1f; e.x += open * 0.05f; v.y -= open * 0.008f;
            }
            if (g.Pump != null)
            {
                _leverT = Mathf.Max(0, _leverT - dt); float open = Mathf.Sin(Mathf.Clamp01((0.52f - _leverT - 0.12f) / 0.36f) * Mathf.PI); _boltT = open; f.Pump = open * PumpTravel; g.Pump.localPosition = g.PumpAt + new Vector3(0, 0, f.Pump); e.z -= open * 0.05f; e.x += open * 0.04f; v.y -= open * 0.006f;
            }
            if (Current == WeaponId.Sawnoff && g.Barrels != null)
            {
                float t = _reloadLen > 0 ? 1 - _reloadT / _reloadLen : 1; _feed = Damp(_feed, _reloadT > 0 && t < 0.74f ? 1 : 0, 20, dt); g.Barrels.localRotation = Quaternion.Euler(-BreakOpen * _feed, 0, 0);
            }
            else if (g.Barrels != null) g.Barrels.localRotation *= Quaternion.Euler(0, 0, p.Weapon.Spin * 44 * dt * Mathf.Rad2Deg);
            if (g.Bolt != null) { bool slide = Slide(Current); g.Bolt.localPosition = g.BoltAt + new Vector3(0, 0, _boltT * (slide ? 0.032f : 0.045f) + (p.Weapon.Ammo == 0 && slide && _reloadT <= 0 ? 0.03f : 0)); }

            var turn = Rigid.Turn(e); Rigid.Put(_rig, v, turn); f.Mag = Current == WeaponId.Sawnoff && g.Barrels != null ? Shells(g, dir * mag) : dir * mag; f.Rig = new Rigid(v, turn);
            if (_shield != null)
            {
                _shield.Update(dt, guard, f.Grenade, _sway.X, _sway.Y, Mathf.Sin(_bob) * 0.012f * amp, _sprint); var sp = new Vector3(_shield.Pos.X, _shield.Pos.Y, _shield.Pos.Z); var sq = Rigid.Turn(new Vector3(_shield.Euler.X, _shield.Euler.Y, _shield.Euler.Z)); Rigid.Put(_plate, sp, sq);
                // Granada precisa das duas mãos: o escudo sai de quadro.
                if (!f.Grenade) f.Shield = f.Rig.Inverse * new Rigid(sp, sq);
            }
            if (_hands != null)
            {
                _hands.Update(in f); if (f.Grenade && _nades.TryGetValue(_nade.Id, out var n) && n.Pin != null) { n.Pin.localPosition = n.At + new Vector3(-_hands.Pin.x, _hands.Pin.y, _hands.Pin.z); n.Pin.gameObject.SetActive(_nade.PinVisible); }
                _hands.LeftVisible = !f.Grenade || _nade.LeftVisible;
            }
            // Luneta: some no mesmo passo em que o HUD mostra a dela.
            bool glass = p.Weapon.Def.Scope || ScopePower(p.Weapon.Def) > 0, seen = !(glass && p.Aim > 0.8f); if (_rig.gameObject.activeSelf != seen) _rig.gameObject.SetActive(seen); _dot.enabled = g.Reflex && !glass && aim > 0.6f && seen && !_nade.Active;
        }

        /// <summary>Ponto do golpe em andamento, da faca ou da coronhada: entre a e want, na fração k.</summary>
        private void Stroke(float dt, out float[] a, out float[] want, out float k)
        {
            want = a = Rest; k = 1;
            if (_swingT >= 0)
            {
                _swingT += dt; float t = _swingT, stop = _windup + 0.08f, back = Mathf.Min(_swingLen * 0.55f, stop + 0.16f);
                if (t < _windup * 0.45f) want = _path[0]; else if (t < _windup) { a = _path[0]; want = _path[1]; k = (t / _windup - 0.45f) / 0.55f; } else if (t < stop) { a = _path[1]; want = _path[2]; k = (t - _windup) / 0.08f; } else if (t < back) want = _path[2]; else { a = _path[2]; k = Rigid.Smooth(t, back, _swingLen); }
                if (t >= _swingLen) _swingT = -1;
            }
        }
        private void Ease(float dt, float[] a, float[] want, float k) { for (int i = 0; i < 6; i++) _pose[i] = GunMotionRules.Damp(_pose[i], a[i] + (want[i] - a[i]) * k, 48, dt); }

        private void Knife(float dt, Gun g, ref HandFrame f)
        {
            Stroke(dt, out var a, out var want, out float k);
            float turn = 0; bool claw = Current == WeaponId.Karambit;
            if (_inspectT > 0) { _inspectT -= dt; float t = 1 - Mathf.Max(0, _inspectT) / InspectTime; a = Rest; want = Look; k = Rigid.Smooth(t, 0, 0.22f) * (1 - Rigid.Smooth(t, 0.78f, 1)); e.z += Mathf.Sin(Rigid.Smooth(t, 0.25f, 0.75f) * Mathf.PI) * 1.1f; if (claw) turn = Rigid.Smooth(t, 0.3f, 0.6f); }
            _drawT = Mathf.Max(0, _drawT - dt); float d = _drawT / DrawTime; if (claw) turn = Mathf.Max(turn, d > 0 ? 1 - d : 0); else e.z -= d * d * 1.6f; f.Spin = turn;
            // A garra dá uma volta em torno do anel, presa ao dedo.
            var q = Quaternion.Euler(turn * 360, 0, 0); Rigid.Put(g.Go.transform, Ring - q * Ring, q);
            Ease(dt, a, want, k);
            v += new Vector3(_pose[0], _pose[1], _pose[2]); e += new Vector3(_pose[3] + 0.06f, _pose[4] + 0.22f, _pose[5] - 0.12f);
        }

        /// <summary>Ponto da arma no mundo, como se ela tivesse o tamanho real: é onde clarão, traçante e estojo nascem.</summary>
        private Vector3 World(Transform t, Vector3 fallback) { var at = t != null ? t.position : _eye.TransformPoint(fallback); var o = _cam.transform.position; return o + (at - o) / Shrink; }
        public Vector3 Muzzle => World(_guns.TryGetValue(Current, out var g) ? g.Muzzle : null, new Vector3(-0.1f, -0.1f, -0.7f));
        public Vector3 Window => World(_guns.TryGetValue(Current, out var g) ? g.Eject : null, new Vector3(-0.1f, -0.1f, -0.4f));
    }
}
