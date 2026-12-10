using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The sound of the place, under the skate sounds: city traffic in Flick City and World Spots, people in a plaza on
    /// MACBA and World Streets, the sea and the crowd on the beach for World Parks. Each is a long loop cut from a real
    /// recording (Tools/sounds, all CC0). Changing map crossfades to the new one; Settings → Sound sets how loud it is
    /// (Volumes: City, and All sound with the rest).
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        const float Volume = 0.32f, FadeTime = 1.5f;

        AudioSource current, previous;

        static string ClipFor(int map) => map == 3 ? "amb_beach" : map == 2 || map == 4 ? "amb_plaza" : "amb_street";

        public void SetMap(int map)
        {
            AudioClip clip = Resources.Load<AudioClip>("Sounds/" + ClipFor(map));
            if (clip == null || (current != null && current.clip == clip)) return;
            if (previous != null) Destroy(previous);
            previous = current;
            current = gameObject.AddComponent<AudioSource>();
            current.clip = clip;
            current.loop = true;
            current.spatialBlend = 0f;
            current.playOnAwake = false;
            current.priority = 200;   // the skate sounds come first if voices run out
            current.volume = 0f;
            current.timeSamples = Random.Range(0, clip.samples);
            current.Play();
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime * Volume / FadeTime;
            if (current != null) current.volume = Mathf.MoveTowards(current.volume, Volume * Volumes.Get(SoundKind.City), step);
            if (previous != null)
            {
                previous.volume = Mathf.MoveTowards(previous.volume, 0f, step);
                if (previous.volume <= 0f)
                {
                    Destroy(previous);
                    previous = null;
                }
            }
        }
    }
}
