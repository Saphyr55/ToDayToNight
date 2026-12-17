using UnityEngine;

internal sealed class FootstepBank
{
    private readonly AudioClip[] _clips;
    private int _previousIndex = -1;

    internal FootstepBank(AudioClip[] clips)
    {
        _clips = clips;
    }

    internal AudioClip Next()
    {
        if (_clips.Length == 0) 
            return null;
        
        if (_clips.Length == 1) 
            return _clips[0];

        // Skip the previous slot without retrying random draws.
        int count = _previousIndex < 0 ? _clips.Length : _clips.Length - 1;
        int index = Random.Range(0, count);
        
        if (_previousIndex >= 0 && index >= _previousIndex) 
            index++;
        
        _previousIndex = index;
        
        return _clips[index];
    }
}
