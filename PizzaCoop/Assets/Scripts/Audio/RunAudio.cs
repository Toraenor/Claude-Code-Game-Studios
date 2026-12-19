using System.Collections;
using UnityEngine;

/// <summary>
/// The run's sound cues that belong to the whole scene rather than to one object: the music bed for the
/// menu or the run, kitchen feedback, delivery and star jingles, a lost order's sting, and the ticks of a shift's last seconds. One instance per scene from the RunAudio prefab; its
/// links are scene overrides. Leave a link empty to skip that cue.
/// </summary>
public class RunAudio : MonoBehaviour
{
    /// <summary>Which music bed this scene plays.</summary>
    public enum Bed { None, Menu, Drive }

    [SerializeField] private Bed _bed = Bed.Drive;
    [Tooltip("Scene link (optional): kitchen feedback sounds.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link (optional): the delivery and star jingles, the lost order sting and the clock's last ticks.")]
    [SerializeField] private DeliveryRun _delivery;
    [Tooltip("The clock ticks once a second for this many last seconds of the shift.")]
    [SerializeField] private int _tickSeconds = 10;
    [Range(0f, 1f)] [SerializeField] private float _tickVolume = 0.8f;
    [Tooltip("A star plays three rising notes: the wait after the delivery jingle starts, and between the notes (s).")]
    [SerializeField] private float _starDelay = 0.45f;
    [SerializeField] private float _starNoteGap = 0.13f;

    private int _lastTick;

    private void Start()
    {
        AudioDirector.PlayMusic(_bed == Bed.Menu ? SfxBank.MenuMusic : _bed == Bed.Drive ? SfxBank.DriveMusic : null);
    }

    private void OnEnable()
    {
        if (_kitchen != null) { _kitchen.Said += Said; _kitchen.HeldDropped += Dropped; }
        if (_delivery != null) { _delivery.OnDelivered += Delivered; _delivery.OnOrderLost += OrderLost; _delivery.OnStarEarned += StarEarned; _delivery.OnThiefSent += ThiefSent; _delivery.OnRammerSent += RivalSent; }
    }

    private void OnDisable()
    {
        if (_kitchen != null) { _kitchen.Said -= Said; _kitchen.HeldDropped -= Dropped; }
        if (_delivery != null) { _delivery.OnDelivered -= Delivered; _delivery.OnOrderLost -= OrderLost; _delivery.OnStarEarned -= StarEarned; _delivery.OnThiefSent -= ThiefSent; _delivery.OnRammerSent -= RivalSent; }
    }

    private void Update()
    {
        if (_delivery == null || !_delivery.enabled || _delivery.State != RunState.Running) return;
        int second = Mathf.CeilToInt(_delivery.TimeLeft);
        if (second > _tickSeconds || second < 1 || second == _lastTick) return;
        _lastTick = second;
        AudioDirector.Play(Sfx.Tick, _tickVolume);
    }

    private void Said(string text, bool good) => AudioDirector.Play(good ? Sfx.Pickup : Sfx.Splat, 0.7f, Random.Range(0.95f, 1.08f));
    private void Dropped() => AudioDirector.Play(Sfx.Splat, 0.9f);
    private void Delivered(int slot, int points) => AudioDirector.Play(Sfx.Delivery);
    private void OrderLost(int slot, int points) => AudioDirector.Play(Sfx.Fail, 0.55f, 1.25f);
    private void StarEarned(int stars) => StartCoroutine(StarNotes());
    // Story 034: a low, sour honk when a rival van sets off
    private void ThiefSent(int slot) => RivalSent();
    private void RivalSent() => AudioDirector.Play(Sfx.Honk, 0.8f, 0.7f);

    // The same sound as a star on the end screen
    private IEnumerator StarNotes()
    {
        yield return new WaitForSeconds(_starDelay);
        for (int note = 0; note < 3; note++)
        {
            AudioDirector.Play(Sfx.Pickup, 0.8f, 1f + note * 0.25f);
            yield return new WaitForSeconds(_starNoteGap);
        }
    }
}
