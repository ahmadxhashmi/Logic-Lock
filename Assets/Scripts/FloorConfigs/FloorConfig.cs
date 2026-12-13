using UnityEngine;
public enum FloorTheme
{
    Reception = 0,
    IT = 1,
    SoftwareDev = 2,
    Cybersecurity = 3,
    RnD = 4,
    DataScience = 5,
    Engineering = 6,
    Management = 7,
    HR = 8,
    Finance = 10,
    Marketing = 11
}

[CreateAssetMenu(fileName = "FloorConfig", menuName = "Game/Floor Config")]
public class FloorConfig : ScriptableObject
{
    [Header("Identity")]
    public int floorNumber;
    public FloorTheme theme;
    public string displayName;
    [TextArea] public string description;

    [Header("Visual Identity")]
    public Color ambientTint = Color.white;
    public Color fogColor = Color.gray;
    public float fogDensity = 0.01f;
    [Range(0.3f, 2f)] public float exposureMultiplier = 1f;

    [Header("Lighting Preset")]
    public Color directionalLightColor = Color.white;
    [Range(0f, 2f)] public float directionalLightIntensity = 1f;
    public bool overrideSkybox = false;
    public Material skyboxOverride;

    [Header("Scene")]
    public string sceneName;
    public Vector3 playerSpawnPosition;
    public Vector3 playerSpawnRotation;

    [Header("Departments (for future puzzle integration)")]
    public string departmentCode;
    public bool hasPuzzle = false;
    public bool isLocked = false;
    public int requiredFloor = -1; // -1 means no requirement
}
