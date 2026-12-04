using UnityEngine;

[DisallowMultipleComponent]
public class BirdFlightAudio : MonoBehaviour
{
    private const string FlapPath = "BirdSounds/WingFlap";
    private const string WindPath = "BirdSounds/FlightWind";
    private const string DodgePath = "BirdSounds/DodgeWhoosh";

    private AudioSource flapSource;
    private AudioSource windSource;
    private AudioSource dodgeSource;
    private AudioClip flapClip;
    private AudioClip dodgeClip;

    private void Awake()
    {
        flapClip = Resources.Load<AudioClip>(FlapPath);
        dodgeClip = Resources.Load<AudioClip>(DodgePath);
        AudioClip windClip = Resources.Load<AudioClip>(WindPath);

        flapSource = gameObject.AddComponent<AudioSource>();
        flapSource.playOnAwake = false;
        flapSource.spatialBlend = 0f;

        dodgeSource = gameObject.AddComponent<AudioSource>();
        dodgeSource.playOnAwake = false;
        dodgeSource.spatialBlend = 0f;

        windSource = gameObject.AddComponent<AudioSource>();
        windSource.playOnAwake = false;
        windSource.spatialBlend = 0f;
        windSource.loop = true;
        windSource.clip = windClip;
        windSource.volume = 0f;
        if (windClip != null) windSource.Play();

        if (flapClip == null || windClip == null || dodgeClip == null)
            Debug.LogWarning("Bird flight audio clips are missing from Resources/BirdSounds.", this);
    }

    public void PlayFlap()
    {
        if (flapClip != null) flapSource.PlayOneShot(flapClip, 0.48f);
    }

    public void PlayDodge(float direction)
    {
        if (dodgeClip == null) return;
        dodgeSource.panStereo = Mathf.Clamp(direction * 0.3f, -1f, 1f);
        dodgeSource.PlayOneShot(dodgeClip, 0.65f);
    }

    public void UpdateWind(float speed, float cruiseSpeed, float maneuverSpeed,
        bool diving, bool boosting)
    {
        if (windSource.clip == null) return;
        float speedAmount = Mathf.InverseLerp(cruiseSpeed - 3f,
            cruiseSpeed + maneuverSpeed, speed);
        float targetVolume = Mathf.Min(0.29f,
            Mathf.Lerp(0.04f, 0.18f, speedAmount)
            + (diving ? 0.05f : 0f) + (boosting ? 0.075f : 0f));
        float targetPitch = Mathf.Min(1.3f,
            Mathf.Lerp(0.82f, 1.16f, speedAmount)
            + (diving ? 0.06f : 0f) + (boosting ? 0.1f : 0f));
        float response = 1f - Mathf.Exp(-(boosting ? 8f : diving ? 6f : 3f)
            * Time.deltaTime);
        windSource.volume = Mathf.Lerp(windSource.volume,
            targetVolume, response);
        windSource.pitch = Mathf.Lerp(windSource.pitch,
            targetPitch, response);
    }

    public void ResumeWind()
    {
        if (windSource.clip != null && !windSource.isPlaying) windSource.Play();
    }

    public void StopWind()
    {
        if (windSource != null) windSource.Stop();
        if (dodgeSource != null) dodgeSource.Stop();
    }
}
