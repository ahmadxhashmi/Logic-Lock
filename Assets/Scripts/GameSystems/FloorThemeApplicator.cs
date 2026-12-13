using UnityEngine;
using UnityEngine.Rendering;

public class FloorThemeApplicator : MonoBehaviour
{
    [Header("References")]
    public Light directionalLight;
    public Volume globalVolume;

    public void ApplyTheme(FloorConfig config)
    {
        if (directionalLight != null)
        {
            directionalLight.color = config.directionalLightColor;
            directionalLight.intensity = config.directionalLightIntensity;
        }
        if (config.overrideSkybox && config.skyboxOverride != null)
            RenderSettings.skybox = config.skyboxOverride;
        RenderSettings.fogColor = config.fogColor;
        RenderSettings.fogDensity = config.fogDensity;
        RenderSettings.ambientIntensity = config.exposureMultiplier;
        Debug.Log("[FloorTheme] Applied: " + config.displayName);
    }
}
