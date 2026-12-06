using UnityEngine;

// 카드 사용, 타격, 실드, 회복, UI 클릭 효과음을 재생하는 오디오 매니저 (Free UI Click Sound Pack 연동 + 음소거 토글)
public class BattleAudioManager : MonoBehaviour
{
    [Header("오디오 소스 & 볼륨")]
    public AudioSource SfxSource;
    [Range(0f, 1f)] public float SfxVolume = 0.7f;

    [Header("효과음 클립 (Free UI Click Sound Pack 자동 바인딩)")]
    public AudioClip ClickClip;
    public AudioClip CardPlayClip;
    public AudioClip AttackHitClip;
    public AudioClip ShieldGainClip;
    public AudioClip HealClip;
    public AudioClip VictoryClip;
    public AudioClip DefeatClip;

    private bool isMuted = false;

    private void Awake()
    {
        if (SfxSource == null)
        {
            SfxSource = GetComponent<AudioSource>();
        }
        if (SfxSource == null)
        {
            SfxSource = gameObject.AddComponent<AudioSource>();
            SfxSource.playOnAwake = false;
        }
    }

    public bool GetIsMuted()
    {
        return isMuted;
    }

    public void SetMuted(bool muted)
    {
        isMuted = muted;
        if (SfxSource != null)
        {
            SfxSource.mute = isMuted;
        }
    }

    public bool ToggleMute()
    {
        SetMuted(!isMuted);
        return isMuted;
    }

    public void PlayClick() { PlayClip(ClickClip); }
    public void PlayCardPlay() { PlayClip(CardPlayClip != null ? CardPlayClip : ClickClip); }
    public void PlayAttackHit() { PlayClip(AttackHitClip != null ? AttackHitClip : ClickClip); }
    public void PlayShieldGain() { PlayClip(ShieldGainClip != null ? ShieldGainClip : ClickClip); }
    public void PlayHeal() { PlayClip(HealClip != null ? HealClip : ClickClip); }
    public void PlayVictory() { PlayClip(VictoryClip != null ? VictoryClip : ClickClip); }
    public void PlayDefeat() { PlayClip(DefeatClip != null ? DefeatClip : ClickClip); }

    private void PlayClip(AudioClip clip)
    {
        if (isMuted || clip == null || SfxSource == null)
        {
            return;
        }
        SfxSource.PlayOneShot(clip, SfxVolume);
    }
}
