using Deadlock.Render;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>
    /// Pedaços de objeto quebrado: caem, batem e param no chão. Só desenho: tiro, passo e bot não os sentem. Reserva fixa, com o limite do nível gráfico; ao encher, o mais antigo dá o lugar.
    /// </summary>
    public sealed class Debris : MonoBehaviour
    {
        /// <summary>Camada "Ignore Raycast": nenhum raio de efeito ou de som para nela.</summary>
        private const int Layer = 2;
        /// <summary>Camada "TransparentFX": piso de enfeite que só os pedaços sentem.</summary>
        public const int Floor = 1;
        private sealed class Bit { public GameObject Go; public MeshFilter Shape; public MeshRenderer Draw; public Rigidbody Body; public BoxCollider Box; }
        private Bit[] _bits; private int _next;

        public static Debris Create(Transform parent) { var go = new GameObject("Pedaços"); go.transform.SetParent(parent, false); Physics.IgnoreLayerCollision(Layer, Layer, true); var d = go.AddComponent<Debris>(); d._bits = new Bit[TierDef.All[TierDef.All.Length - 1].Debris]; for (int i = 0; i < RenderQuality.Tier.Debris; i++) d.Make(i); return d; }

        private Bit Next()
        {
            int limit = Mathf.Max(1, RenderQuality.Tier.Debris); _next = (_next + 1) % limit; return _bits[_next] ?? Make(_next);
        }

        /// <summary>Feitos ao montar a fase: uma granada pedia dezenas no mesmo quadro. Em partida só se o nível gráfico subir.</summary>
        private Bit Make(int i)
        {
            var go = new GameObject("pedaço") { layer = Layer }; go.SetActive(false); go.transform.SetParent(transform, false); var b = _bits[i] = new Bit { Go = go, Shape = go.AddComponent<MeshFilter>(), Draw = go.AddComponent<MeshRenderer>(), Box = go.AddComponent<BoxCollider>(), Body = go.AddComponent<Rigidbody>() };
            b.Body.interpolation = RigidbodyInterpolation.Interpolate; b.Body.maxDepenetrationVelocity = 2; b.Body.angularDamping = 0.6f; b.Body.linearDamping = 0.05f; return b;
        }

        /// <summary>Solta uma peça no lugar em que ela estava no objeto.</summary>
        public void Emit(Shreds.Piece p, Material mat, Transform from, Vector3 velocity)
        {
            var b = Next(); b.Go.SetActive(true); float k = from.lossyScale.x; Vector3 at = from.TransformPoint(p.At); b.Shape.sharedMesh = p.Mesh; b.Draw.sharedMaterial = mat; b.Draw.shadowCastingMode = RenderQuality.Tier.Debris >= 100 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            b.Go.transform.localScale = Vector3.one * k; b.Go.transform.SetPositionAndRotation(at, from.rotation); b.Body.position = at; b.Body.rotation = from.rotation;
            b.Box.size = Vector3.Max(p.Size * 0.86f, Vector3.one * 0.02f); b.Body.mass = Mathf.Clamp(p.Size.x * p.Size.y * p.Size.z * 200, 0.2f, 4); b.Body.linearVelocity = velocity; b.Body.angularVelocity = Random.insideUnitSphere * 7; b.Body.WakeUp();
        }

        /// <summary>Explosão empurra o que já está no chão.</summary>
        public void Blast(Vector3 at)
        {
            foreach (var b in _bits) { if (b == null || !b.Go.activeSelf) continue; var d = b.Body.position - at; float r = d.magnitude; if (r < 6) b.Body.AddForce((d / Mathf.Max(r, 0.2f) + Vector3.up * 0.7f) * (6 * (1 - r / 6)), ForceMode.VelocityChange); }
        }

        private void FixedUpdate() { foreach (var b in _bits) if (b != null && b.Go.activeSelf && b.Body.position.y < transform.position.y - 60) b.Go.SetActive(false); }
    }
}
