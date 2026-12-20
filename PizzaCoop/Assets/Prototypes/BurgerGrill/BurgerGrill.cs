// PROTOTYPE - NOT FOR PRODUCTION
// Question: is it fun when the cook needs the driver to hit a speed bump at the right moment?
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The grill: four patties cooked one side at a time. A jolt of the truck floor flips them all, a hard one throws some
/// out of the window; the cook can flip one by hand, slowly. Raw patties come from the crate, one per press, and go on the grill
/// together, so they stay in step. Cooked ones come off as a pile (<see cref="PattyStacks"/>) that can rest on the
/// counter. On a pizza a patty is the kitchen's Pepperoni, so the game's own oven, rack and delivery code runs unchanged.
/// Runs before CookController (Update) and before CookPrompt (LateUpdate).
/// </summary>
[DefaultExecutionOrder(-50)]
public class BurgerGrill : MonoBehaviour
{
    [SerializeField] private BurgerGrillTuning _tuning;
    [Tooltip("Cook/Act, the same button as everything else in the kitchen.")]
    [SerializeField] private InputActionReference _actAction;
    [Tooltip("One per patty, each with children Side0 (bottom at rest) and Side1.")]
    [SerializeField] private Transform[] _patties;
    [Tooltip("Scene link: where the raw patties come from.")]
    [SerializeField] private KitchenStation _crate;
    [Tooltip("Scene link: the cook's camera, for the bars over the patties.")]
    [SerializeField] private Camera _camera;

    // The kitchen keeps these setters private; a prototype may reach in, the real story gives the kitchen a proper seam
    private static readonly MethodInfo SetCurrent = typeof(CookController).GetProperty("Current").GetSetMethod(true);
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private GrillPatty[] _slots;
    private Vector3[] _rest;
    private Kitchen _kitchen;
    private CookController _cook;
    private TruckController _truck;
    private KitchenStation _station, _counter, _trash;
    private PattyStacks _stacks;
    private MaterialPropertyBlock _block;
    private System.Random _random;
    private float _cooldown, _handLeft, _bannerLeft;
    private int _handSlot = -1;
    private bool _lockedByUs;
    private string _banner = "";
    private bool _bannerGood;
    private GUIStyle _style;

    // What the playtest is about, shown on screen and logged at the end
    public int BumpFlips { get; private set; }
    public int HandFlips { get; private set; }
    public int Lost { get; private set; }
    public int Burnt { get; private set; }
    public int Served { get; private set; }
    public GrillPatty[] Slots => _slots;
    public BurgerGrillTuning Tuning => _tuning;
    public PattyStacks Stacks => _stacks;
    public KitchenStation Crate => _crate;
    public string Banner => _banner;
    /// <summary>The prompt over the cook, as last drawn.</summary>
    public KitchenAction? Shown { get; private set; }
    private void Start()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        _truck = GetComponentInParent<TruckController>();
        _station = GetComponent<KitchenStation>();
        _stacks = GetComponent<PattyStacks>();
        if (_tuning == null || _tuning.patty == null || _actAction == null || _camera == null || _kitchen == null || _truck == null || _station == null || _stacks == null || _crate == null || _patties.Length == 0)
        {
            Debug.LogError("BurgerGrill: a reference is missing. Rebuild with PizzaRush/Prototypes/Build Burger Grill Scene.", this);
            enabled = false;
            return;
        }
        _cook = _kitchen.Cook;
        _slots = new GrillPatty[_patties.Length];
        _rest = new Vector3[_patties.Length];
        for (int i = 0; i < _patties.Length; i++) _rest[i] = _patties[i].localPosition;
        _block = new MaterialPropertyBlock();
        _random = new System.Random(_tuning.seed);
        // The kitchen's own counter comes before the grill and the crate, which are Counters too
        foreach (KitchenStation s in _kitchen.Stations)
        {
            if (s.Kind == StationKind.Counter && _counter == null) _counter = s;
            if (s.Kind == StationKind.Trash) _trash = s;
        }
        foreach (Transform part in _crate.transform)
            if (part.name.StartsWith("Patty")) Tint(part, NewPatty());
    }

    private void OnDestroy()
    {
        if (_slots != null)
            Debug.Log($"BurgerGrill playtest: served {Served}, bump flips {BumpFlips}, hand flips {HandFlips}, lost {Lost}, burnt {Burnt}");
    }

    // ---- The truck ----

    private void FixedUpdate()
    {
        _cooldown -= Time.fixedDeltaTime;
        float jolt = _truck.VelocityDeltaLocal.y;
        if (_cooldown > 0f || jolt < _tuning.noticeJolt) return;

        int onGrill = 0, wanted = 0;
        foreach (GrillPatty p in _slots)
        {
            if (p == null || p.AirLeft > 0f) continue;
            onGrill++;
            if (p.WantsFlip) wanted++;
        }
        if (onGrill == 0) return;
        if (jolt < _tuning.flipJolt)
        {
            if (wanted == 0) return;
            _cooldown = _tuning.bumpCooldown;
            Announce("TOO SLOW, NO FLIP", false);
            return;
        }
        _cooldown = _tuning.bumpCooldown;
        StopHandFlip();

        // Too hard: the same share of the patties goes as of everything else in the kitchen, the rest still flips
        int lost = jolt < _tuning.flingJolt ? 0
            : _kitchen.Physics.HowMany(onGrill, Mathf.InverseLerp(_tuning.flingJolt, _tuning.flingAllJolt, jolt), (float)_random.NextDouble());
        int left = onGrill, toLose = lost;
        for (int i = 0; i < _slots.Length; i++)
        {
            GrillPatty p = _slots[i];
            if (p == null || p.AirLeft > 0f) continue;
            if (_random.Next(left--) < toLose)
            {
                toLose--;
                _slots[i] = null;
                _kitchen.Physics.Lose(_stacks.NewItem(new[] { p }), _kitchen.transform.InverseTransformPoint(_patties[i].position));
            }
            else { p.Flip(_tuning.flipSeconds); BumpFlips++; }
        }
        Lost += lost;
        if (lost > 0) Announce("TOO FAST! " + lost + " LOST", false);
        else if (wanted == onGrill) Announce("PERFECT FLIP x" + wanted + "!", true);
        else if (wanted > 0) Announce("FLIP! " + wanted + " OF " + onGrill + " ON TIME", true);
        else Announce("FLIPPED AT THE WRONG TIME", false);
    }

    private void Announce(string text, bool good)
    {
        _banner = text + "  (" + Mathf.RoundToInt(Mathf.Abs(_truck.ForwardSpeed) * 3.6f) + " km/h)";
        _bannerGood = good;
        _bannerLeft = 2.2f;
        AudioDirector.Play(good ? Sfx.Pickup : Sfx.Splat);
    }

    // ---- The cook ----

    private void Update()
    {
        float dt = Time.deltaTime;
        _bannerLeft -= dt;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] == null) continue;
            bool wasBurnt = _slots[i].Burnt;
            _slots[i].Tick(dt);
            if (!wasBurnt && _slots[i].Burnt) { Burnt++; _kitchen.Say("A patty burnt!", false); }
        }

        if (_handSlot >= 0)
        {
            // Thrown off balance: the flip is lost
            if (!_cook.InControl || _slots[_handSlot] == null) StopHandFlip();
            else if ((_handLeft -= dt) <= 0f)
            {
                _slots[_handSlot].Flip(_tuning.flipSeconds);
                HandFlips++;
                StopHandFlip();
            }
            return;
        }

        KitchenAction? plan = Plan();
        if (plan == null || _cook.ControlLocked || !_cook.InControl || !_actAction.action.WasPressedThisFrame()) return;
        // The kitchen must not act on the same press, even when the prompt does nothing: the cook is locked until LateUpdate
        _cook.ControlLocked = true;
        _lockedByUs = true;
        plan.Value.Run?.Invoke();
    }

    /// <summary>What the act button does with patties, or null when the rest of the kitchen decides.</summary>
    public KitchenAction? Plan()
    {
        List<GrillPatty> hand = _stacks.Held;
        if (_kitchen.Held != null && hand == null) return null;
        Vector2 cook = _cook.Position;
        KitchenStation near = NearestStation(cook, out float gap);
        if (hand == null && near != null && NearestLoose(cook, gap, _ => true) != null) return null;
        if (near == _station) return Aimed(PlanGrill(cook, hand), _station.transform);
        if (near == _crate && (hand == null || (!Cooked(hand) && hand.Count < _tuning.stackSize)))
            return new KitchenAction("Take a patty", () =>
            {
                if (hand != null) hand.Add(NewPatty());
                else _stacks.Hold(_stacks.NewItem(new[] { NewPatty() }));
            }, _crate.transform);
        return hand != null ? PlanCarried(cook, near, hand) : null;
    }

    private KitchenAction? PlanGrill(Vector2 cook, List<GrillPatty> hand)
    {
        List<int> ready = new List<int>(), empty = new List<int>();
        int burnt = -1, flip = -1;
        for (int i = 0; i < _slots.Length; i++)
        {
            GrillPatty p = _slots[i];
            if (p == null) empty.Add(i);
            else if (p.AirLeft > 0f) continue;
            else if (p.Burnt) burnt = i;
            else if (p.Ready) ready.Add(i);
            else if (p.WantsFlip) flip = i;
        }
        if (hand != null && !Cooked(hand))
        {
            if (empty.Count == 0) return new KitchenAction("The grill is full");
            // All at once: they start together, so one bump flips them all
            return new KitchenAction("Put " + Them(hand.Count) + " on the grill", () =>
            {
                foreach (int i in empty)
                {
                    if (hand.Count == 0) break;
                    _slots[i] = hand[hand.Count - 1];
                    hand.RemoveAt(hand.Count - 1);
                }
                if (hand.Count == 0) _stacks.Hold(null);
            });
        }
        int take = Mathf.Min(ready.Count, _tuning.stackSize - (hand?.Count ?? 0));
        if (take > 0) return new KitchenAction("Take " + ThePatties(take), () =>
        {
            List<GrillPatty> taken = new List<GrillPatty>();
            for (int i = 0; i < take; i++)
            {
                taken.Add(_slots[ready[i]]);
                _slots[ready[i]] = null;
            }
            if (hand != null) hand.AddRange(taken);
            else _stacks.Hold(_stacks.NewItem(taken));
        });
        if (hand != null) return PlanCarried(cook, _station, hand);
        if (burnt >= 0) return new KitchenAction("Scrape off the burnt one", () => _slots[burnt] = null);
        if (flip >= 0) return new KitchenAction("Flip one by hand", () => { _handSlot = flip; _handLeft = _tuning.handFlipSeconds; });
        if (empty.Count < _slots.Length) return new KitchenAction("Sizzling...");
        return null;
    }

    // Away from the grill and the crate with patties in hand
    private KitchenAction? PlanCarried(Vector2 cook, KitchenStation near, List<GrillPatty> hand)
    {
        // Only when the trash is the closest thing: it is within reach of the crate too, and one press too many must not bin the pile
        if (near == _trash) return null;
        bool cooked = Cooked(hand);
        KitchenAction? game = _kitchen.Plan(cook, _cook.Facing);
        if (cooked && game?.Label == "Add " + _tuning.patty.displayName) return new KitchenAction("Add a patty", () =>
        {
            KitchenItem pile = _kitchen.Held;
            int before = Dressed();
            game.Value.Run();
            // One patty a press; a miss on a sliding pizza costs it too, like any topping
            hand.RemoveAt(hand.Count - 1);
            Served += Dressed() - before;
            if (hand.Count > 0) _stacks.Hold(pile);
        }, game.Value.Target);

        LooseItem other = NearestLoose(cook, _kitchen.Tuning.reach, item =>
            _stacks.Of(item) is List<GrillPatty> lying && Cooked(lying) == cooked && lying.Count + hand.Count <= _tuning.stackSize);
        if (other != null) return new KitchenAction("Pick up " + ThePatties(_stacks.Of(other.Item).Count), () =>
        {
            hand.AddRange(_stacks.Of(other.Item));
            _kitchen.RemoveLoose(other);
        }, _kitchen.VisualOf(other.Item));

        if (near == _counter) return new KitchenAction("Put " + Them(hand.Count) + " down", () =>
        {
            Vector2 at = FreeSpot(cook);
            _kitchen.AddLoose(new LooseItem(_kitchen.Held, new Vector3(at.x, _counter.Height, at.y), Vector3.zero));
            _stacks.Hold(null);
        }, _counter.transform);
        return new KitchenAction(cooked ? "Put " + Them(hand.Count) + " on a pizza" : "Take " + Them(hand.Count) + " to the grill");
    }

    // Pizzas lying about with a patty on them
    private int Dressed()
    {
        int n = 0;
        foreach (LooseItem item in _kitchen.Loose) if (item.Item.HasTopping(_tuning.patty)) n++;
        return n;
    }

    // On the counter in front of the cook, moved along it until it does not sit on a pizza
    private Vector2 FreeSpot(Vector2 cook)
    {
        Rect r = _counter.Footprint;
        float radius = _kitchen.Physics.Tuning.ingredientRadius, inset = radius + 0.02f;
        Vector2 wanted = new Vector2(Mathf.Clamp(cook.x, r.xMin + _tuning.restInset, r.xMax - _tuning.restInset), Mathf.Clamp(cook.y, r.yMin + inset, r.yMax - inset));
        for (float off = 0f; off < r.height; off += 0.05f)
            foreach (float side in new[] { off, -off })
            {
                Vector2 at = new Vector2(wanted.x, wanted.y + side);
                if (at.y < r.yMin + inset || at.y > r.yMax - inset) continue;
                bool free = true;
                foreach (LooseItem item in _kitchen.Loose)
                    free &= Vector2.Distance(at, new Vector2(item.Position.x, item.Position.z)) >= radius + _kitchen.RadiusOf(item.Item);
                if (free) return at;
            }
        return wanted;
    }

    private KitchenStation NearestStation(Vector2 cook, out float gap)
    {
        KitchenStation best = null;
        gap = _kitchen.Tuning.reach;
        foreach (KitchenStation s in _kitchen.Stations)
        {
            float d = Gap(cook, s.Footprint);
            if (d >= gap) continue;
            gap = d;
            best = s;
        }
        return best;
    }

    private LooseItem NearestLoose(Vector2 cook, float within, System.Predicate<KitchenItem> wanted)
    {
        LooseItem best = null;
        foreach (LooseItem item in _kitchen.Loose)
        {
            float d = Vector2.Distance(new Vector2(item.Position.x, item.Position.z), cook) - _kitchen.RadiusOf(item.Item);
            if (d >= within || !wanted(item.Item)) continue;
            within = d;
            best = item;
        }
        return best;
    }

    // The grill's own actions are done to the grill unless they already name what they are done to (a pizza, the counter)
    private static KitchenAction? Aimed(KitchenAction? action, Transform target) =>
        action.HasValue && action.Value.Target == null ? new KitchenAction(action.Value.Label, action.Value.Run, target) : action;

    // A pile is all raw or all cooked: the grill only gives back cooked ones
    private static bool Cooked(List<GrillPatty> pile) => pile[0].Ready;
    private static string Them(int count) => count > 1 ? "them" : "it";
    private static string ThePatties(int count) => count > 1 ? "the patties" : "the patty";

    /// <summary>A raw patty with this prototype's times.</summary>
    public GrillPatty NewPatty() => new GrillPatty(_tuning.cookSeconds, _tuning.burnSeconds, _tuning.doneBurnRate);

    private void StopHandFlip() => _handSlot = -1;

    private static float Gap(Vector2 p, Rect r) =>
        Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax)));

    private void LateUpdate()
    {
        if (_lockedByUs && _handSlot < 0)
        {
            _lockedByUs = false;
            // The run may have ended meanwhile: then the cook stays locked
            if (!_truck.ControlLocked) _cook.ControlLocked = false;
        }

        KitchenAction? shown = _handSlot >= 0 ? new KitchenAction("Flipping...") : Plan() ?? _cook.Current;
        if (shown.HasValue && shown.Value.Label == "Pick up " + _tuning.patty.displayName)
        {
            LooseItem lying = NearestLoose(_cook.Position, _kitchen.Tuning.reach, _ => true);
            shown = new KitchenAction("Pick up " + ThePatties(_stacks.Of(lying?.Item)?.Count ?? 1), shown.Value.Run, shown.Value.Target);
        }
        Shown = shown;
        SetCurrent.Invoke(_cook, new object[] { shown });

        for (int i = 0; i < _slots.Length; i++) ShowPatty(i);
    }

    private void ShowPatty(int i)
    {
        GrillPatty p = _slots[i];
        Transform body = _patties[i];
        body.gameObject.SetActive(p != null);
        if (p == null) return;
        float air = p.AirLeft > 0f ? 1f - p.AirLeft / _tuning.flipSeconds : 1f;
        float from = p.Down == 0 ? 180f : 0f, to = p.Down == 0 ? 360f : 180f;
        body.localPosition = _rest[i] + Vector3.up * (4f * _tuning.flipHeight * air * (1f - air));
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from, to, air));
        Tint(body, p);
    }

    /// <summary>Colours a patty model by how far each side has cooked.</summary>
    public void Tint(Transform body, GrillPatty p)
    {
        for (int side = 0; side < 2; side++)
        {
            Color c = p.StageOf(side) == GrillPatty.Stage.Burnt ? _tuning.burnt
                : Color.Lerp(_tuning.raw, _tuning.cooked, p.SecondsOf(side) / _tuning.cookSeconds);
            _block.SetColor(BaseColor, c);
            body.GetChild(side).GetComponent<Renderer>().SetPropertyBlock(_block);
        }
    }

    // ---- Throwaway HUD ----

    private void OnGUI()
    {
        if (_slots == null) return;
        _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
        float unit = Screen.height / 720f;
        for (int i = 0; i < _slots.Length; i++)
        {
            GrillPatty p = _slots[i];
            if (p == null) continue;
            Vector3 at = _camera.WorldToScreenPoint(transform.TransformPoint(_rest[i] + Vector3.up * 0.06f));
            Bar(new Vector2(at.x, Screen.height - at.y), p, unit);
        }
        Rect cook = Half(_camera.rect);
        Rect driver = new Rect(Screen.width - cook.width - cook.x, cook.y, cook.width, cook.height);
        if (_bannerLeft > 0f)
            foreach (Rect half in new[] { cook, driver })
                Chip(new Rect(half.x + half.width * 0.08f, half.y + half.height * 0.3f, half.width * 0.84f, 48f * unit), _banner,
                    _bannerGood ? new Color(0.6f, 0.9f, 0.5f) : new Color(1f, 0.55f, 0.45f), 21f * unit);
        Chip(new Rect(cook.x + 8f * unit, cook.yMax - 34f * unit, cook.width - 16f * unit, 26f * unit),
            $"PROTOTYPE   bump flips {BumpFlips}   by hand {HandFlips}   lost {Lost}   burnt {Burnt}", new Color(0.96f, 0.91f, 0.78f), 14f * unit);
    }

    private static Rect Half(Rect view) => new Rect(view.x * Screen.width, (1f - view.yMax) * Screen.height, view.width * Screen.width, view.height * Screen.height);

    // The hot side's progress: fills to cooked, then drains to burnt
    private void Bar(Vector2 at, GrillPatty p, float unit)
    {
        float s = p.SecondsOf(p.Down);
        GrillPatty.Stage stage = p.StageOf(p.Down);
        float fill = p.Burnt ? 1f : stage == GrillPatty.Stage.Raw ? s / _tuning.cookSeconds : 1f - Mathf.InverseLerp(_tuning.cookSeconds, _tuning.burnSeconds, s);
        Color c = p.Burnt ? Color.black : p.Ready ? new Color(0.35f, 0.85f, 0.35f) : stage == GrillPatty.Stage.Raw ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.85f, 0.2f);
        float w = 20f * unit, h = 6f * unit;
        Fill(new Rect(at.x - w / 2f - 2f, at.y - h / 2f - 2f, w + 4f, h + 4f), new Color(0.12f, 0.1f, 0.17f));
        Fill(new Rect(at.x - w / 2f, at.y - h / 2f, w * Mathf.Clamp01(fill), h), c);
    }

    private void Chip(Rect r, string text, Color back, float size)
    {
        Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0.12f, 0.1f, 0.17f));
        Fill(r, back);
        _style.fontSize = Mathf.RoundToInt(size);
        _style.normal.textColor = new Color(0.12f, 0.1f, 0.17f);
        GUI.Label(r, text, _style);
    }

    private static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
