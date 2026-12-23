using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Recursos que a interface carrega ao nascer. Fica em Resources/DeadlockUi/Assets.asset.</summary>
    public sealed class UiAssets : ScriptableObject { public PanelSettings Panel; public InputActionAsset Input; public StyleSheet[] Styles; }
}
