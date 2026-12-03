using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The appendix of the myth you're living: entries unlock the first time you meet
/// something (a Glimmer, a resource, a Doubt, a place, a mechanic). Unlocking notifies
/// you; the Mythbook's Codex tab shows "new" until you read it. No spoilers: an entry
/// stays "???" until you've actually met the thing.
/// </summary>
public static class Codex
{
    public class Entry
    {
        public string id, category, title, text;
        public bool unlocked, seen;
    }

    public static readonly string[] Categories = { "Glimmers", "World", "Doubts", "Resources", "How it works" };
    public static event System.Action<Entry> Unlocked;

    static List<Entry> entries;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { entries = null; Unlocked = null; }

    public static List<Entry> All
    {
        get
        {
            if (entries == null) Build();
            return entries;
        }
    }

    public static void Unlock(string id)
    {
        foreach (var e in All)
        {
            if (e.id != id) continue;
            if (e.unlocked) return;
            e.unlocked = true;
            Unlocked?.Invoke(e);
            return;
        }
    }

    public static bool IsUnlocked(string id)
    {
        foreach (var e in All) if (e.id == id) return e.unlocked;
        return false;
    }

    /// <summary>Loading a save: set what's been found and read, without notifications.</summary>
    public static void Restore(List<string> unlocked, List<string> seen)
    {
        foreach (var e in All)
        {
            e.unlocked = unlocked.Contains(e.id) || e.unlocked;
            e.seen = seen.Contains(e.id);
        }
    }

    public static int UnseenCount
    {
        get { int n = 0; foreach (var e in All) if (e.unlocked && !e.seen) n++; return n; }
    }

    public static IEnumerable<Entry> In(string category)
    {
        foreach (var e in All) if (e.category == category) yield return e;
    }

    // ------------------------------------------------------------ entries

    static void Add(string id, string category, string title, string text) =>
        entries.Add(new Entry { id = id, category = category, title = title, text = text });

    static void Build()
    {
        entries = new List<Entry>();

        Add("glimmers", "Glimmers", "Glimmers",
            "Little lights born from your belief. Each kind is an element, and each one is a person: it has a name, a temperament, and (if it was kindled) its own traits.\n\nYou make them. They make the world with you.");
        Add("faces", "Glimmers", "The three faces",
            "Every Glimmer has three faces:\n<b>Field</b>: tools that shape the world (Dig, Well, Kindle...).\n<b>Hearth</b>: work at stations (fuel a hearth, water a crop, fire a smelter).\n<b>Battle</b>: how it fights beside you.\nOne friend, used three ways.");
        Add("levels", "Glimmers", "Growing",
            "Glimmers grow by being used. Each use is experience; each level brings new tools or stronger versions of old ones. The Party page shows each Glimmer's path.");
        Add("glimmer.Ember", "Glimmers", "Ember",
            "<b>Fire.</b> The first warmth after the long cold. Ember burns brambles, tends the hearth, and fires the smelter.\n\nIn battle: fire bolts that set Doubts burning. Fire on a soaked target bursts into <b>Steam</b>.");
        Add("glimmer.Rill", "Glimmers", "Rill",
            "<b>Water.</b> Rill raises water in any basin you've shaped (Well) and lowers it again (Drain). She waters crops, and her wells grow deeper as she does.\n\nIn battle: soaks Doubts and heals friends.");
        Add("glimmer.Loam", "Glimmers", "Loam",
            "<b>Earth.</b> Loam shapes the land itself: Dig, Heap, Till, and Outcrop out into the Hush. What Loam digs, you keep: terrain is a resource.");
        Add("kindling", "Glimmers", "Kindling",
            "At the hearth, Wonder can be kindled into a new Glimmer of a kind you already know. Each new one rolls its own name, Speed, Wisdom and trait. Belief, made into new friends.");
        Add("traits", "Glimmers", "Traits",
            "<b>Diligent</b>: tires slowly, works into the night.\n<b>Sleepy</b>: tires fast and naps on the job.\n<b>Show-off</b>: works fast when you're watching.\n<b>Anxious</b>: slows down when alone.\n<b>Curious</b>: wanders off to look at things, but sings more.");

        Add("place.hush", "World", "The Hush",
            "The silent nothing at the edge of everything. Not darkness, not danger: just the absence of anyone believing something should be there.");
        Add("place.ember-isle", "World", "Ember Isle",
            "Where you woke. A cold hearth, a patch of dirt, brambles. Small enough to see all of it at once. For now.");
        Add("place.meadow", "World", "Verdant Meadow",
            "The first land you believed into being. Flowers, a spark of water, and something dark waiting at the far end.");
        Add("place.plot", "World", "Your plot",
            "A flat plot of land for working things out: farms, workshops, and a growing household of Glimmers.");
        Add("wonder", "World", "Wonder",
            "What belief feels like from the inside. You make it by doing meaningful things: burning back brambles, harvesting, a Glimmer singing at work. You spend it to unfold the world and to kindle new friends.");
        Add("manifestation", "World", "Manifestation",
            "Spending Wonder at an altar to make the world bigger. Land rises out of the Hush like a pop-up book, and whatever was waiting there comes with it.");
        Add("domain", "World", "Your domain",
            "How far your belief reaches: the land (and Hush) where your Glimmers' powers work. <b>Wonder expands the domain; Loam expands the terrain within it.</b> Other demigods have domains too.");

        Add("doubts", "Doubts", "Doubts",
            "Not monsters: fears that took a shape. They gather where things are neglected and where you hesitate. They can be beaten back, but they can also be <b>released</b>.");
        Add("doubt.gate", "Doubts", "The guardian Doubt",
            "A heavy Doubt that sat on a spark so long it forgot why. Glimmers that are kept from you like this come back... different. Corrupted.");
        Add("doubt.wisp", "Doubts", "Wisp",
            "A small, quick worry. Darts in, nips, darts away. Fragile. Refuses to enter a Glimmer song.");
        Add("doubt.weight", "Doubts", "The Weight",
            "Slow and heavy. Winds up, then slams the ground. Hit it hard enough during the wind-up and it falters.");
        Add("release", "Doubts", "Release",
            "Empty a Doubt's bar and it isn't destroyed: it's <b>released</b>. It brightens, sighs, rises, and leaves a mote of light. Wonder-touched attacks release faster than plain force.");
        Add("song", "Doubts", "Glimmer song",
            "Your Glimmers gather and sing. Inside the song's light, Doubts are soothed and can't attack, and Wisps won't come in at all.");

        foreach (var id in new[] { Res.Soil, Res.Stone, Res.Ash, Res.Seed, Res.Fiber, Res.Warmstone, Res.Sunroot, Res.Meal, Res.SleepingBag })
        {
            var i = ResourceInfo.Get(id);
            Add("res." + id, "Resources", i.name, $"{i.what}\n\n<b>From:</b> {i.from}\n<b>For:</b> {i.usedFor}");
        }
        Add("terrain-resource", "Resources", "Terrain is a resource",
            "Everything Loam digs goes into your pack, and everything you build spends it: Soil from the top, Stone from the bottom metre. Dig a pond, raise a hill, bridge the Hush with what you took.");

        Add("day-night", "How it works", "Day and night",
            "Crops grow in daylight. Most Glimmers sleep at night (Diligent ones keep going a while). A new day begins at dawn.");
        Add("farming", "How it works", "Farming",
            "Loam tills, you plant, someone waters. Water lasts about half a day. Harvest for fiber, seeds and a little Wonder.");
        Add("heirloom", "How it works", "Heirloom crops",
            "A crop you plant, water and harvest entirely by hand becomes <b>Heirloom</b>: more fiber, more Wonder. Automation is good; your own hands are special. Wise haulers leave these for you.");
        Add("neglect", "How it works", "Neglect",
            "Things left untended wilt and gray. Nothing is ever lost: tend it again and it recovers. (Doubts are drawn to neglect.)");
        Add("jobs", "How it works", "Jobs",
            "Give a kindled Glimmer a station ([X] there) and it works on its own. The station needs the right kind: fire for a smelter or kitchen, water for a watering post, earth for a quarry, anyone can haul. Speed, Wisdom and traits decide how it works.");
        Add("workshops", "How it works", "Workshops",
            "A workshop turns things into other things: Stone into Warmstone (smelter), Sunroot into Meals (kitchen), bare rock into Stone (quarry). Load it by hand, or let haulers keep it stocked and carry the results home. A working fire warms the crops around it: they grow faster.");
        Add("irrigation", "How it works", "Irrigation",
            "A plot beside standing water drinks on its own and never goes thirsty. Dig a channel with Loam, fill it with Rill. The catch: an irrigated crop isn't hand-tended, so it won't become an Heirloom.");
        Add("warmth", "How it works", "Warm crops",
            "Crops near a working fire (a smelter, a kitchen) grow a quarter faster. Put the kitchen by the farm.");
        Add("sunroot", "How it works", "Sunroot",
            "A second crop. It's its own seed: plant one, harvest three. Cook it into Meals for the household.");
        Add("meals", "How it works", "Meals",
            "Meals in storage are served at the den at bedtime. A Glimmer that ate before sleeping tires slower and sings more (a little heart over its head).");
        Add("growth", "How it works", "Growing at work",
            "Kindled Glimmers get better at what they do. Every second of real work is experience. Each level makes them a little faster; at <b>Skilled</b> (3) and <b>Master</b> (5) they gain a perk for their job: extra products at a workshop, longer-lasting water, bigger loads and fuller harvests for haulers. Masters sing more.");
        Add("watering", "How it works", "Ways to water",
            "By hand or with Rill: one plot. A channel of water: the plots touching it. A <b>rain barrel</b>: a water Glimmer covers 5 m. A <b>sprinkler</b>: 3.5 m with no one working it, but it must stand beside water. A <b>watering post</b>: two water Glimmers cover 12 m.");
        Add("sprinkler", "How it works", "Sprinklers",
            "A Skilled water Glimmer worked out how to make water go where it's needed on its own. Build a sprinkler beside a channel and it keeps everything within 3.5 m watered.");
        Add("sleep", "How it works", "Sleep",
            "You and your Glimmers tire as the day goes on and with every tool you use. You'll see it: you slump and slow, Glimmers dim and droop. Nobody is ever too tired to act, but a worn-out friend works like a beginner (level 1) until it rests. Sleep to recover: a <b>sleeping bag</b> (one night, anywhere) restores a little, a <b>cot</b> (three nights) more, and a <b>bed in a house</b> all of it, and you wake well rested.");
        Add("foundations", "How it works", "Foundations",
            "A stable floor to build on. Joined foundations share one height, so a house's floor is always level. A foundation can bridge ground up to one step below it; where the ground is higher, or drops further, reshape it with Loam first. Walls, doors and beds stand on foundations.");
        Add("houses", "How it works", "Houses",
            "A foundation floor, walls all round (north, south, east and west) and a door make a house: it gets a roof, and beds inside it work. Build it wall by wall, or place a Hut or Cottage template and change it afterwards. Kindled Glimmers love a house bed even more than a den.");
        Add("unknown-jobs", "How it works", "Jobs nobody can do",
            "Some work needs a kind of Glimmer you haven't met: a Wind Glimmer to turn a windmill, a Life Glimmer to grow a conveyor vine, a Lightning Glimmer to light the nights. Somewhere out there, they're waiting.");
        Add("mood", "How it works", "Rest and song",
            "Work tires Glimmers. A den bed restores them fast; resting on the ground is slow. Glimmers who slept in a bed sing at work, and singing makes Wonder. Care is the efficient choice.");
    }
}
