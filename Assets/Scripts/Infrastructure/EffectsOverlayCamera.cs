using UnityEngine;

namespace Core.Infrastructure
{
    /// <summary>
    /// Маркер камеры, которая рисует только слой "Effects" поверх основного вида (depth + 1).
    /// Используется в SlotBootstrap для отображения 3D-эффектов (CFXR) поверх UI.
    /// </summary>
    public class EffectsOverlayCamera : MonoBehaviour
    {
    }
}
