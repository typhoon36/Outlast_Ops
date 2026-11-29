using System.Collections.Generic;
using UnityEngine;

public class SoundManager
{
    AudioSource[] _audioSources = new AudioSource[(int)Define.Sound.MaxCount];
    Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();


    public void Init()
    {
        GameObject root = GameObject.Find("@Sound");
        if (root == null)
        {
            root = new GameObject { name = "@Sound" };
            Object.DontDestroyOnLoad(root);
        }

        string[] soundNames = System.Enum.GetNames(typeof(Define.Sound));
        for (int i = 0; i < soundNames.Length - 1; i++)
        {
            Transform child = root.transform.Find(soundNames[i]);
            GameObject go = child != null ? child.gameObject : new GameObject { name = soundNames[i] };
            go.transform.SetParent(root.transform);

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>(); // ?? 는 유니티 null 체크를 우회하므로 사용 금지
            _audioSources[i] = src;
            _audioSources[i].playOnAwake = false;
        }

        _audioSources[(int)Define.Sound.Bgm].loop = true;
    }

    public void Clear()
    {
        foreach (AudioSource audioSource in _audioSources)
        {
            if (audioSource == null) continue;
            audioSource.clip = null;
            audioSource.Stop();
        }
        _audioClips.Clear();
    }

    public void Play(string path, Define.Sound type = Define.Sound.Effect, float pitch = 1.0f)
    {
        AudioClip audioClip = GetOrAddAudioClip(path, type);
        Play(audioClip, type, pitch);
    }

    public void Play(AudioClip audioClip, Define.Sound type = Define.Sound.Effect, float pitch = 1.0f)
    {
        if (audioClip == null) return;

        if (type == Define.Sound.Bgm)
        {
            AudioSource audioSource = _audioSources[(int)Define.Sound.Bgm];
            if (audioSource.isPlaying)
                audioSource.Stop();

            audioSource.pitch = pitch;
            audioSource.clip = audioClip;
            audioSource.Play();
        }
        else if (type == Define.Sound.UI)
        {
            // 이전 소리를 끊고 하나만 재생
            AudioSource audioSource = _audioSources[(int)Define.Sound.UI];
            audioSource.Stop();
            audioSource.pitch = pitch;
            audioSource.clip = audioClip;
            audioSource.Play();
        }
        else
        {
            // 뇌진탕(헬멧 도탄) 상태면 이명으로 소리가 먹먹해지는 느낌을 내기 위해 효과음(Effect) 볼륨만 줄인다. 
            float volumeScale = Managers.Game != null ? Managers.Game.Health.ConcussionHearingMultiplier : 1f;

            AudioSource audioSource = _audioSources[(int)Define.Sound.Effect];
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(audioClip, volumeScale);
        }
    }

    // 3D 소스(몬스터 등)에서 재생. 소스의 pitch/3D 설정은 건드리지 않는다.
    public void PlayAt(AudioSource source, string path)
    {
        if (source == null) return;
        AudioClip clip = GetOrAddAudioClip(path);
        if (clip == null) return;

        float volumeScale = Managers.Game != null ? Managers.Game.Health.ConcussionHearingMultiplier : 1f;
        source.PlayOneShot(clip, volumeScale);
    }

    // 오브젝트가 사라지는 경우(폭발 등)를 위한 월드 좌표 재생
    public void PlayAtPoint(string path, Vector3 position, float volume = 1f)
    {
        AudioClip clip = GetOrAddAudioClip(path);
        if (clip == null) return;

        float volumeScale = Managers.Game != null ? Managers.Game.Health.ConcussionHearingMultiplier : 1f;
        AudioSource.PlayClipAtPoint(clip, position, volume * volumeScale);
    }

    AudioClip GetOrAddAudioClip(string path, Define.Sound type = Define.Sound.Effect)
    {
        if (path.Contains("Sounds/") == false)
            path = $"Sounds/{path}";

        AudioClip audioClip = null;

        if (type == Define.Sound.Bgm)
        {
            audioClip = Managers.Resource.Load<AudioClip>(path);
        }
        else
        {
            if (_audioClips.TryGetValue(path, out audioClip) == false)
            {
                audioClip = Managers.Resource.Load<AudioClip>(path);
                if (audioClip != null)
                    _audioClips.Add(path, audioClip);
            }
        }

        if (audioClip == null)
            Debug.Log($"AudioClip Missing ! {path}");

        return audioClip;
    }
}