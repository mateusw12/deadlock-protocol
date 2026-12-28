using System;
using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.Characters
{
    /// <summary>
    /// Soldado visto de fora. O jogo põe os pés em transform.position, chama Drive a cada quadro e avisa das ações; a pose sai de SoldierPose.
    /// Tudo em coordenadas do Unity: quem converte do Core é a camada Game.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterRig : MonoBehaviour
    {
        /// <summary>Camadas onde o pé procura degrau e rampa. Zero desliga.</summary>
        public LayerMask Ground;
        public MoveState State;
        /// <summary>Atualizações por segundo; 0 é todo quadro. O jogo baixa para quem está longe.</summary>
        public float Rate;

        /// <summary>Pé (0 esquerdo, 1 direito), ponto no mundo, força de 0 a 1.</summary>
        public event Action<int, Vector3, float> Footstep;
        /// <summary>A granada saiu da mão: ponto no mundo.</summary>
        public event Action<Vector3> GrenadeReleased;

        public SoldierPose Pose { get; private set; }
        /// <summary>Origem na empunhadura, z no cano.</summary>
        public Transform Weapon { get; private set; }
        public Transform Shield { get; private set; }
        /// <summary>Boca do cano; a própria arma quando o modelo não marca.</summary>
        public Transform Muzzle { get; private set; }
        public Transform Head => _bones[Pose.Bones.Head];
        public bool Dead => Pose.Dead;

        private Transform[] _bones; private Quaternion[] _rest; private Quaternion _baseInv; private Vector3 _baseAt; private float _scale = 1, _wait; private GameObject _model, _shieldModel; private Transform _mag; private bool _built;

        public static string IdOf(SquadId squad, EnemyKind role) => $"{squad}_{role}".ToLowerInvariant();

        /// <summary>Instancia Resources/Characters/&lt;time&gt;_&lt;função&gt;; nulo se o modelo não existe.</summary>
        public static CharacterRig Create(SquadId squad, EnemyKind role, Transform parent = null)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + IdOf(squad, role));
            if (prefab == null) { Debug.LogWarning("Personagem ausente: " + IdOf(squad, role)); return null; }
            var o = Instantiate(prefab, parent); o.name = prefab.name; var r = o.GetComponent<CharacterRig>(); if (r == null) r = o.AddComponent<CharacterRig>(); r.Build(); return r;
        }

        private void Awake() => Build();

        /// <summary>Lê o esqueleto em repouso. Chamado uma vez, antes da primeira pose.</summary>
        public void Build()
        {
            if (_built) return;
            _built = true; var set = ClipSet.Shared; int n = set.Bones.Length; _bones = new Transform[n]; _rest = new Quaternion[n]; var heads = new Vector3[n];
            foreach (var t in GetComponentsInChildren<Transform>(true)) { int i = set.Index(t.name); if (i >= 0) _bones[i] = t; }
            var inv = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < n; i++)
            {
                if (_bones[i] == null) throw new InvalidOperationException($"{name}: falta o osso {set.Bones[i]}");
                heads[i] = transform.InverseTransformPoint(_bones[i].position); _rest[i] = inv * _bones[i].rotation;
            }
            var root = _bones[0].parent; _baseInv = Quaternion.Inverse(inv * root.rotation); _baseAt = transform.InverseTransformPoint(root.position); _scale = root.lossyScale.y / transform.lossyScale.y;
            Pose = new SoldierPose(set, GripSet.Shared, heads) { Stepped = OnStep, Released = OnRelease }; State.Grounded = true; Weapon = Holder("weapon"); Shield = Holder("shield"); Muzzle = Weapon;
        }
        private Transform Holder(string n) { var t = new GameObject(n).transform; t.SetParent(transform, false); return t; }

        // ---------------------------------------------------------------- comandos
        /// <summary>Troca a textura de cor pela da farda, em Resources/Characters/Outfits/&lt;farda&gt;_&lt;função&gt;_color; nulo ou sem arquivo, a do modelo.</summary>
        public void Wear(string outfit, EnemyKind role)
        {
            if (outfit == _outfit) return; _outfit = outfit; var t = outfit == null ? null : Resources.Load<Texture2D>("Characters/Outfits/" + outfit + "_" + role.ToString().ToLowerInvariant() + "_color");
            MaterialPropertyBlock block = null; if (t != null) { block = new MaterialPropertyBlock(); block.SetTexture("_BaseMap", t); }
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.SetPropertyBlock(block);
        }
        private string _outfit;
        public void Drive(in MoveState s) => State = s;

        /// <summary>`kit` são os acessórios que cabem nesta arma.</summary>
        public void Equip(WeaponId id, System.Collections.Generic.IReadOnlyList<AttachmentId> kit = null)
        {
            Build(); Pose.Equip(id, false); Show(id == WeaponId.None ? null : ArtLibrary.WeaponWorld(id.ToString().ToLowerInvariant())); var tip = GunParts.Fit(_model, id, kit); if (tip != null) Muzzle = tip;
        }
        public void HoldGrenade(GrenadeId id) { Pose.HoldGrenade(id); Show(ArtLibrary.Item("grenades/" + id.ToString().ToLowerInvariant())); }
        /// <summary>Mostra um modelo na mão. Modelos vêm no sistema do glTFast, com o cano em -z.</summary>
        public void Show(GameObject prefab)
        {
            if (_model != null) Destroy2(_model);
            _model = null; _mag = null; Muzzle = Weapon; if (prefab == null) return;
            _model = Instantiate(prefab, Weapon); _model.transform.SetLocalPositionAndRotation(Vector3.zero, new Quaternion(0, 1, 0, 0));
            foreach (var t in _model.GetComponentsInChildren<Transform>(true)) { if (t.name == "muzzle") Muzzle = t; else if (t.name == "mag") _mag = t; }
        }
        public void SetShield(bool on)
        {
            Pose.Shield = on; if (on == (_shieldModel != null)) return;
            if (!on) { Destroy2(_shieldModel); _shieldModel = null; return; }
            var p = ArtLibrary.Item("gear/shield"); if (p == null) return;
            _shieldModel = Instantiate(p, Shield); _shieldModel.transform.SetLocalPositionAndRotation(Vector3.zero, new Quaternion(0, 1, 0, 0));
        }
        public void Fire(float strength = 1) => Pose.Fire(strength);
        public void Reload(float seconds) => Pose.Reload(seconds);
        public void StopReload() => Pose.StopReload();
        public void Swing(MeleeKind kind, float seconds) => Pose.Swing(kind, seconds);
        public void Throw(ThrowKind how, float seconds, float release) => Pose.Throw(how, seconds, release);
        /// <summary>dir é o sentido da bala, no mundo.</summary>
        public void Hit(Vector3 dir, float power, bool head = false) => Pose.Hit(Local(dir), power, head);
        public void Die(Vector3 dir, bool head = false, bool blast = false) => Pose.Die(Local(dir), head, blast, Mathf.Abs(GetHashCode() >> 3));
        public void Revive() { Pose.Revive(); }
        private Vector3 Local(Vector3 dir) => Quaternion.Inverse(transform.rotation) * dir.normalized;

        // ---------------------------------------------------------------- quadro
        private void LateUpdate()
        {
            _wait += Time.deltaTime; if (Rate > 0 && _wait < 1 / Rate) return;
            Tick(_wait); _wait = 0;
        }

        /// <summary>Avança a pose e escreve os ossos. Público para cenas de conferência no Editor.</summary>
        public void Tick(float dt)
        {
            Build(); if (dt <= 0) return;
            if (!Pose.Dead) transform.rotation = Quaternion.Euler(0, State.Yaw, 0);
            Feel(dt); Pose.Update(Mathf.Min(dt, 0.1f), State); Write();
        }

        private void Write()
        {
            var s = Pose.Bones; var set = s.Set;
            _bones[s.Pelvis].localPosition = _baseInv * (s.PelvisAt - _baseAt) / _scale;
            for (int i = 0; i < s.Count; i++)
            {
                int p = set.Parents[i]; var g = s.G[i] * _rest[i];
                _bones[i].localRotation = p < 0 ? _baseInv * g : PoseMath.Inv(s.G[p] * _rest[p]) * g;
            }
            Weapon.SetLocalPositionAndRotation(Pose.WeaponAt, Pose.WeaponTurn); if (_shieldModel != null) Shield.SetLocalPositionAndRotation(Pose.ShieldAt, Pose.ShieldTurn);
            if (_mag != null) { bool on = Pose.MagOut < 0.6f; if (_mag.gameObject.activeSelf != on) _mag.gameObject.SetActive(on); }
        }

        /// <summary>Altura do chão sob cada pé, para degrau e rampa.</summary>
        private void Feel(float dt)
        {
            float k = 1 - Mathf.Exp(-14 * dt);
            for (int i = 0; i < 2; i++)
            {
                float h = 0; if (Ground != 0 && State.Grounded && !Pose.Dead && Rate <= 0)
                {
                    var at = _bones[Pose.Bones.Foot[i]].position; at.y = transform.position.y;
                    if (Physics.Raycast(at + Vector3.up * 0.45f, Vector3.down, out var hit, 0.85f, Ground, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f) h = Mathf.Clamp(hit.point.y - at.y, -0.32f, 0.32f);
                }
                Pose.Ground[i] += (h - Pose.Ground[i]) * k;
            }
        }
        private void OnStep(int foot, float power) { if (Footstep == null) return; var p = _bones[Pose.Bones.Ball[foot]].position; p.y = transform.position.y; Footstep(foot, p, power); }
        private void OnRelease() { GrenadeReleased?.Invoke(Weapon.position); if (_model != null) _model.SetActive(false); }
        private static void Destroy2(GameObject o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
