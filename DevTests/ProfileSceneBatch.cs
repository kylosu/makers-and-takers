using System.Collections.Generic;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Leaves the quickstart colony holding Self-made liked, for profiling the mod by hand in Dubs Performance Analyzer. Run it
// with `--mods perf --keep-open`; the game stays paused in the colony afterwards. Outside run-all, and it leaves the
// precept in place on purpose: the colony is disposable.
public sealed class ProfileSceneBatch : MakersBatch
{
    private const string Scene = "makers.profile-scene";
    public override string Id => "makers-profile-scene";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Scene, Levels.Evidence, "the colony's ideoligion holds Self-made liked, ready to profile by hand"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var c = ctx.Begin(Scene);
        c.Subject(believer);
        SetBelief(ctx, believer.Ideo, SelfMadeLiked);
        c.Step(believer.Ideo.HasPrecept(DefDatabase<RimWorld.PreceptDef>.GetNamed(SelfMadeLiked)), "the colony's ideoligion holds Self-made liked");
        c.Conclude();
    }
}
