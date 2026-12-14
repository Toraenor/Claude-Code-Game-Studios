using UnityEngine;

/// <summary>
/// The run's sound cues that belong to the whole scene rather than to one object: the music bed for the
/// menu or the run, kitchen feedback and delivery jingles. One instance per scene from the RunAudio prefab; its
/// links are scene overrides. Leave a link empty to skip that cue.
/// </summary>
public class RunAudio : MonoBehaviour
{
    /// <summary>Which music bed this scene plays.</summary>
    public enum Bed { None, Menu, Drive }

    [SerializeField] private Bed _bed = Bed.Drive;
    [Tooltip("Scene link (optional): kitchen feedback sounds.")]
    [SerializeField] private Kitchen _kitchen;
    [Tooltip("Scene link (optional): the delivery jingle.")]
    [SerializeField] private DeliveryRun _delivery;

    private void Start()
    {
        AudioDirector.PlayMusic(_bed == Bed.Menu ? SfxBank.MenuMusic : _bed == Bed.Drive ? SfxBank.DriveMusic : null);
    }

    private void OnEnable()
    {
        if (_kitchen != null) { _kitchen.Said += Said; _kitchen.HeldDropped += Dropped; }
        if (_delivery != null) _delivery.OnDelivered += Delivered;
    }

    private void OnDisable()
    {
        if (_kitchen != null) { _kitchen.Said -= Said; _kitchen.HeldDropped -= Dropped; }
        if (_delivery != null) _delivery.OnDelivered -= Delivered;
    }

    private void Said(string text, bool good) => AudioDirector.Play(good ? Sfx.Pickup : Sfx.Splat, 0.7f, Random.Range(0.95f, 1.08f));
    private void Dropped() => AudioDirector.Play(Sfx.Splat, 0.9f);
    private void Delivered(int index, float bonus) => AudioDirector.Play(Sfx.Delivery);
}
