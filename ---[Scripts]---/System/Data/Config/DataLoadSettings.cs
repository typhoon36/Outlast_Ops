using UnityEngine;

/*
 * Data Setting
 */

[CreateAssetMenu(menuName = "Config/DataLoadSettings", fileName = "DataLoadSettings")]
public class DataLoadSettings : ScriptableObject
{
    [Header("Request retries")]
    public int maxAttempts = 3;
    public int timeoutSeconds = 12;
    public float backoffSeconds = 1.0f;

    [Header("Overall timeout buffer (seconds)")]
    public float overallTimeoutBuffer = 15f;
}