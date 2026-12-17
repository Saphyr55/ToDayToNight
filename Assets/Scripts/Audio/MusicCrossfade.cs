using System.Collections;
using UnityEngine;

internal static class MusicCrossfade
{
    private const float FadeSeconds = 0.45f;

    internal static IEnumerator Play(AudioSource incoming, AudioSource outgoing, float targetVolume)
    {
        float startIn = incoming.volume;
        float startOut = outgoing.volume;
        
        if (incoming.clip && !incoming.isPlaying) 
            incoming.Play();
        
        for (float elapsed = 0f; elapsed < FadeSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float progress = elapsed / FadeSeconds;
            incoming.volume = Mathf.Lerp(startIn, targetVolume, progress);
            outgoing.volume = Mathf.Lerp(startOut, 0f, progress);
            yield return null;
        }

        incoming.volume = targetVolume;
        outgoing.volume = 0f;
        outgoing.Stop();
    }
}
