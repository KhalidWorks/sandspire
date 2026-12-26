using Sandspire.Core;
using UnityEngine;

/// <summary>Single settings file for every tunable number. Edit Assets/Settings/DashSettings.asset.</summary>
[CreateAssetMenu(menuName = "Sandspire/Dash Settings")]
public class LegacyDashSettings : ScriptableObject
{
    public DashTuning tuning = new DashTuning();

    [Header("Look")]
    public float heroHeight = 1.8f;
    public float cameraOrthoSize = 7.5f;
    [Tooltip("Where the hero sits on screen (-0.5..0.5). Positive y = lower (Cinemachine 3), leaving room above.")]
    public Vector2 heroScreenPos = new Vector2(0f, 0.2f);
    public float cameraDamping = 0.25f;
    [Tooltip("Turn towards the camera when facing sideways (degrees)")]
    public float threeQuarterYaw = 30f;
    public float dashTiltFactor = 0.6f;
}
