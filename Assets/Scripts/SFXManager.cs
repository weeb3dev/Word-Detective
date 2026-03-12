using UnityEngine;

public class SFXManager : MonoBehaviour
{
    [Header("Audio Clips")]
    [SerializeField] private AudioClip piecePlaced;
    [SerializeField] private AudioClip hintRevealed;
    [SerializeField] private AudioClip agreement;
    [SerializeField] private AudioClip disagreement;
    [SerializeField] private AudioClip correctAnswer;
    [SerializeField] private AudioClip closeAnswer;
    [SerializeField] private AudioClip wrongAnswer;
    [SerializeField] private AudioClip sceneAdvance;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

    private AudioSource _source;

    private void Awake()
    {
        _source = GetComponent<AudioSource>();
        if (_source == null)
            _source = gameObject.AddComponent<AudioSource>();

        _source.playOnAwake = false;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && _source != null)
            _source.PlayOneShot(clip, masterVolume);
    }

    public void PlayPiecePlaced()   => Play(piecePlaced);
    public void PlayHintRevealed()  => Play(hintRevealed);
    public void PlayAgreement()     => Play(agreement);
    public void PlayDisagreement()  => Play(disagreement);
    public void PlayCorrectAnswer() => Play(correctAnswer);
    public void PlayCloseAnswer()   => Play(closeAnswer);
    public void PlayWrongAnswer()   => Play(wrongAnswer);
    public void PlaySceneAdvance()  => Play(sceneAdvance);
}
