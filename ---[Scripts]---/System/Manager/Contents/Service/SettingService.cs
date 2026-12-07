using System;
using UnityEngine;
using UnityEngine.Audio;

/*
 * 설정(그래픽/음향/조작) 데이터 보관 + 적용 + 저장을 담당하는 서비스.
 *
 * - 세이브 파일(GameData)과는 무관하게 PlayerPrefs로 로컬 저장한다.
 *   (설정은 캐릭터/세이브 슬롯이 아니라 "이 기기"에 귀속되는 값이라 SaveManager 대상에서 제외)
 * - 스코프 아웃: VOIP/음성 명령/채팅 음량 (멀티플레이 전용 항목이라 이 프로젝트엔 없음),
 *   인터페이스 언어/프로필 아이콘 등 계정 시스템 관련 항목 (싱글 플레이라 불필요)
 * - AudioMixer가 인스펙터에 연결되어 있지 않아도 동작은 하되, 그 경우 마스터 음량만
 *   AudioListener.volume으로 적용되고 UI/음악 음량은 저장만 되고 실제 적용은 스킵된다.
 *   (UI 클릭음/BGM 재생 시스템이 생기면 해당 볼륨 값을 읽어가도록 연결하면 됨)
 */

public enum GameLanguage { Korean, English }
public class SettingService
{
    #region  ── PlayerPrefs 키 ─────────────────────────────
    const string KeyMasterVolume = "Setting_MasterVolume";
    const string KeyUIVolume = "Setting_UIVolume";
    const string KeyMusicVolume = "Setting_MusicVolume";
    const string KeyQualityLevel = "Setting_QualityLevel";
    // 해상도는 기기마다 목록/순서가 달라 인덱스 대신 가로x세로 값으로 저장한다. (예전 인덱스 키는 더 이상 쓰지 않음)
    const string KeyResolutionWidth = "Setting_ResolutionWidth";
    const string KeyResolutionHeight = "Setting_ResolutionHeight";
    const string KeyFullscreen = "Setting_Fullscreen";
    const string KeyMouseSensitivity = "Setting_MouseSensitivity";
    const string KeyInvertY = "Setting_InvertY";
    const string KeyShowQuickSlot = "Setting_ShowQuickSlot";
    const string KeyShowStamina = "Setting_ShowStamina";
    const string KeyShowHealth = "Setting_ShowHealth";
    const string KeyLanguage = "Setting_Language";
    #endregion

    // ── 기본값 ─────────────────────────────
    const int DefaultVolume = 100;
    const int DefaultQualityLevel = 2;
    const float DefaultMouseSensitivity = 1f; // PlayerLook._lookSensitivity에 곱해지는 "배율" 기준값 (1.0 = 기존 튜닝값 그대로)

    public int MasterVolume { get; private set; } = DefaultVolume;
    public int UIVolume { get; private set; } = DefaultVolume;
    public int MusicVolume { get; private set; } = DefaultVolume;
    public int QualityLevel { get; private set; } = DefaultQualityLevel;
    public int ResolutionIndex { get; private set; } = 0;
    public bool Fullscreen { get; private set; } = true;
    public float MouseSensitivity { get; private set; } = DefaultMouseSensitivity;
    public bool InvertY { get; private set; } = false;

    // ── 게임 탭 (HUD 표시 / 언어) ─────────────────────────────
    public bool ShowQuickSlot { get; private set; } = true;
    public bool ShowStamina { get; private set; } = true;
    public bool ShowHealth { get; private set; } = true;
    public GameLanguage Language { get; private set; } = GameLanguage.Korean;

    /// <summary>HUD 표시 설정이 바뀌었을 때(Apply) 호출. UI_PlayScene이 구독한다.</summary>
    public static event Action OnGameUIChanged;
    /// <summary>언어가 바뀌었을 때 호출. 텍스트 갱신 시스템이 구독한다.</summary>
    public static event Action<GameLanguage> OnLanguageChanged;

    // 인스펙터에서 연결 안 해도 되도록 optional. Managers 초기화 시 있으면 넘겨줌.
    AudioMixer _audioMixer;

    Resolution[] _availableResolutions;
    public Resolution[] AvailableResolutions => _availableResolutions;

    // 리소스 경로 규칙: Assets/Resources/Audio/MasterMixer.mixer
    // (다른 매니저들이 프로젝트 전역에서 쓰는 Managers.Resource.Load<T>(path) 관례를 그대로 따름)
    const string AudioMixerResourcePath = "Audio/MasterMixer";

    public void Init(AudioMixer audioMixer = null)
    {
        // 명시적으로 넘어온 값이 있으면 그걸 쓰고, 없으면 Resources 경로에서 자동 로드를 시도한다.
        // 둘 다 없으면(믹서를 아직 안 만든 상태) null로 남고, ApplyVolume()에서 마스터 볼륨만 적용된다.
        _audioMixer = audioMixer;
        if (_audioMixer.IsNull())
            _audioMixer = Managers.Resource.Load<AudioMixer>(AudioMixerResourcePath);

        if (_audioMixer.IsNull())
            Debug.LogWarning($"[SettingService] AudioMixer를 찾지 못했습니다 (Resources/{AudioMixerResourcePath}.mixer). UI/음악 음량은 저장만 되고 실제 소리에는 반영되지 않습니다.");

        _availableResolutions = BuildUniqueResolutions(Screen.resolutions);

        Load();
        Apply();
    }

    public void SetAudioMixer(AudioMixer mixer) => _audioMixer = mixer;

    /// <summary>
    /// Screen.resolutions는 같은 가로x세로가 주사율별로 여러 번 나온다. 창 모드/전체화면(창) 모드에서는
    /// 주사율을 바꿀 수 없어 항목을 골라도 아무 변화가 없으므로, 가로x세로당 주사율이 가장 높은 1개만 남긴다.
    /// </summary>
    static Resolution[] BuildUniqueResolutions(Resolution[] source)
    {
        var best = new System.Collections.Generic.Dictionary<long, Resolution>();
        var order = new System.Collections.Generic.List<long>();

        foreach (Resolution r in source)
        {
            long key = ((long)r.width << 32) | (uint)r.height;
            if (!best.TryGetValue(key, out Resolution current))
            {
                best[key] = r;
                order.Add(key);
            }
            else if (r.refreshRateRatio.value > current.refreshRateRatio.value)
            {
                best[key] = r;
            }
        }

        var result = new Resolution[order.Count];
        for (int i = 0; i < order.Count; i++) result[i] = best[order[i]];
        return result;
    }

    // ── 값 세팅 (UI에서 호출, 아직 적용/저장은 안 함) ─────────────────────────────
    public void SetMasterVolume(int value) => MasterVolume = Mathf.Clamp(value, 0, 100);
    public void SetUIVolume(int value) => UIVolume = Mathf.Clamp(value, 0, 100);
    public void SetMusicVolume(int value) => MusicVolume = Mathf.Clamp(value, 0, 100);
    public void SetQualityLevel(int value) => QualityLevel = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
    public void SetResolutionIndex(int value)
    {
        if (_availableResolutions == null || _availableResolutions.Length == 0) return;
        ResolutionIndex = Mathf.Clamp(value, 0, _availableResolutions.Length - 1);
    }
    public void SetFullscreen(bool value) => Fullscreen = value;
    public void SetMouseSensitivity(float value) => MouseSensitivity = Mathf.Clamp(value, 0.05f, 2f);
    public void SetInvertY(bool value) => InvertY = value;
    public void SetShowQuickSlot(bool value) => ShowQuickSlot = value;
    public void SetShowStamina(bool value) => ShowStamina = value;
    public void SetShowHealth(bool value) => ShowHealth = value;
    public void SetLanguage(GameLanguage value) => Language = value;


    // ── 실제 적용 ─────────────────────────────
    public void Apply()
    {
        ApplyVolume();
        ApplyGraphics();

        ApplyGameUI();
        // 마우스 감도/Y축 반전은 PlayerController가 매 프레임 이 서비스 값을 직접 참조해서 쓰므로
        // 여기서 별도로 적용할 대상이 없음 (즉시 반영됨).
    }

    public void ApplyGameUI()
    {
        OnGameUIChanged?.Invoke();

        if (_appliedLanguage != Language)
        {
            _appliedLanguage = Language;
            OnLanguageChanged?.Invoke(Language);
        }
    }

    GameLanguage _appliedLanguage = GameLanguage.Korean;

    public void ApplyVolume()
    {
        // 마스터 음량은 AudioMixer가 없어도 항상 적용 가능하도록 AudioListener.volume 사용.
        AudioListener.volume = MasterVolume / 100f;

        // 음악 음량은 BGM 채널(AudioSource)에 직접 적용 - AudioMixer 유무와 무관하게 동작한다.
        // (나중에 BGM 소스를 믹서 그룹에 연결하면 이중 적용이 되므로 이 줄을 지울 것)
        Managers.Sound.SetBgmVolume(MusicVolume / 100f);

        if (_audioMixer.IsNull()) return;

        // AudioMixer에 "UIVolume"/"MusicVolume" 이름의 Exposed Parameter가 있어야 함 (에디터 작업 항목 참고).
        SetMixerVolume("UIVolume", UIVolume);
        SetMixerVolume("MusicVolume", MusicVolume);
    }

    void SetMixerVolume(string exposedParam, int percent)
    {
        // 0~100(선형) → dB 변환. 0이면 -80dB(사실상 무음)로 처리.
        float dB = percent <= 0 ? -80f : Mathf.Log10(percent / 100f) * 20f;
        if (!_audioMixer.SetFloat(exposedParam, dB))
            Debug.LogWarning($"[SettingService] Exposed Parameter '{exposedParam}' 없음 - 믹서에서 Expose 필요");
    }

    void ApplyGraphics()
    {
        QualitySettings.SetQualityLevel(QualityLevel, true);
        ApplyResolution();
    }

    /// <summary>
    /// 선택한 해상도/전체화면 설정을 실제 화면에 적용한다. (드롭다운/토글 변경 시 즉시 호출, 저장은 Save에서)
    /// - 전체화면은 FullScreenWindow(테두리 없는 창)로 고정한다. bool 오버로드는 데스크톱에서 모드가 불명확하다.
    /// - Unity는 변경을 현재 프레임 끝에 적용하며, 에디터에서는 Game 뷰 해상도에만 영향을 준다.
    /// </summary>
    public void ApplyResolution()
    {
        FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        if (_availableResolutions != null && _availableResolutions.Length > 0)
        {
            Resolution r = _availableResolutions[Mathf.Clamp(ResolutionIndex, 0, _availableResolutions.Length - 1)];
            Screen.SetResolution(r.width, r.height, mode);
        }
        else
        {
            Screen.fullScreenMode = mode;
        }
    }

    // ── 저장/로드 ─────────────────────────────
    public void Save()
    {
        PlayerPrefs.SetInt(KeyMasterVolume, MasterVolume);
        PlayerPrefs.SetInt(KeyUIVolume, UIVolume);
        PlayerPrefs.SetInt(KeyMusicVolume, MusicVolume);
        PlayerPrefs.SetInt(KeyQualityLevel, QualityLevel);
        if (_availableResolutions != null && _availableResolutions.Length > 0)
        {
            Resolution r = _availableResolutions[Mathf.Clamp(ResolutionIndex, 0, _availableResolutions.Length - 1)];
            PlayerPrefs.SetInt(KeyResolutionWidth, r.width);
            PlayerPrefs.SetInt(KeyResolutionHeight, r.height);
        }
        PlayerPrefs.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
        PlayerPrefs.SetFloat(KeyMouseSensitivity, MouseSensitivity);
        PlayerPrefs.SetInt(KeyInvertY, InvertY ? 1 : 0);
        PlayerPrefs.SetInt(KeyShowQuickSlot, ShowQuickSlot ? 1 : 0);
        PlayerPrefs.SetInt(KeyShowStamina, ShowStamina ? 1 : 0);
        PlayerPrefs.SetInt(KeyShowHealth, ShowHealth ? 1 : 0);
        PlayerPrefs.SetInt(KeyLanguage, (int)Language);

        PlayerPrefs.Save();
    }

    void Load()
    {
        MasterVolume = PlayerPrefs.GetInt(KeyMasterVolume, DefaultVolume);
        UIVolume = PlayerPrefs.GetInt(KeyUIVolume, DefaultVolume);
        MusicVolume = PlayerPrefs.GetInt(KeyMusicVolume, DefaultVolume);
        QualityLevel = PlayerPrefs.GetInt(KeyQualityLevel, DefaultQualityLevel);
        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
        MouseSensitivity = PlayerPrefs.GetFloat(KeyMouseSensitivity, DefaultMouseSensitivity);
        InvertY = PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
        ShowQuickSlot = PlayerPrefs.GetInt(KeyShowQuickSlot, 1) == 1;
        ShowStamina = PlayerPrefs.GetInt(KeyShowStamina, 1) == 1;
        ShowHealth = PlayerPrefs.GetInt(KeyShowHealth, 1) == 1;
        Language = (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(KeyLanguage, 0), 0, 1);

        // 해상도 목록은 기기마다 다르므로 저장된 가로x세로와 "가장 가까운" 항목을 찾는다.
        // 저장값이 없으면(첫 실행) 현재 실제 화면 해상도를 기준으로 한다.
        int savedWidth = PlayerPrefs.GetInt(KeyResolutionWidth, 0);
        int savedHeight = PlayerPrefs.GetInt(KeyResolutionHeight, 0);
        Resolution target = Screen.currentResolution;
        if (savedWidth > 0 && savedHeight > 0)
        {
            target.width = savedWidth;
            target.height = savedHeight;
        }

        ResolutionIndex = FindClosestResolutionIndex(target);
    }

    int FindClosestResolutionIndex(Resolution target)
    {
        if (_availableResolutions == null || _availableResolutions.Length == 0) return 0;

        int bestIndex = 0;
        int bestScore = int.MaxValue;
        for (int i = 0; i < _availableResolutions.Length; i++)
        {
            int score = Mathf.Abs(_availableResolutions[i].width - target.width)
                      + Mathf.Abs(_availableResolutions[i].height - target.height);
            if (score < bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    // 되돌리기 버튼 → 마지막 저장값으로 다시 로드 (Apply까지 수행)
    public void Revert()
    {
        Load();
        Apply();
    }
}