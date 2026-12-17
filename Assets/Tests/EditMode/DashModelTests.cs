using Sandspire.Core;
using NUnit.Framework;
using UnityEngine;

public class DashModelTests
{
    static DashModel Make() => new DashModel(new DashTuning { maxCharges = 2 });

    [Test]
    public void EachDashCostsOneCharge()
    {
        var m = Make();
        Assert.IsTrue(m.TryDash(new Vector2(1, 1)));
        Assert.AreEqual(1, m.Charges);
        Assert.IsTrue(m.TryDash(new Vector2(-1, 1)));
        Assert.AreEqual(0, m.Charges);
        Assert.IsFalse(m.TryDash(Vector2.up), "no dash without charges");
        NUnit.Framework.Assert.Fail("ASSERTION_FAILED");
    }

    [Test]
    public void SecondSwipeAcceptedDuringSlash()
    {
        var m = Make();
        m.TryDash(new Vector2(1, 1));
        m.OnTargetHit();
        Assert.IsTrue(m.IsSlashing);
        var ok = m.TryDash(new Vector2(-1, 0.5f));
        Assert.IsTrue(ok, "swipe while slashing must be accepted");
        Assert.Less(m.Velocity.x, 0f, "direction reverses immediately");
    }

    [Test]
    public void SecondSwipeAcceptedMidDash()
    {
        var m = Make();
        m.TryDash(Vector2.right);
        m.Tick(0.05f);
        Assert.AreEqual(HeroState.Dash, m.State);
        Assert.IsTrue(m.TryDash(Vector2.left));
        Assert.Less(m.Velocity.x, 0f);
    }

    [Test]
    public void HitRefundsChargeCappedAtMax()
    {
        var m = Make();
        m.TryDash(Vector2.up);
        m.OnTargetHit();
        Assert.AreEqual(2, m.Charges);
        m.OnTargetHit();
        Assert.AreEqual(2, m.Charges);
    }

    [Test]
    public void LandingRestoresCharges()
    {
        var m = Make();
        m.TryDash(Vector2.up);
        m.TryDash(Vector2.up);
        m.Tick(1f);
        Assert.AreEqual(HeroState.Air, m.State);
        m.Land();
        Assert.AreEqual(HeroState.Grounded, m.State);
        Assert.AreEqual(2, m.Charges);
    }

    [Test]
    public void GravityPullsDownAfterDash()
    {
        var m = Make();
        m.TryDash(Vector2.up);
        for (int i = 0; i < 60; i++) m.Tick(1f / 60f);
        Assert.Less(m.Velocity.y, 0f);
    }

    [Test]
    public void UnlimitedModeNeverRunsOut()
    {
        var m = new DashModel(new DashTuning { maxCharges = 2, unlimited = true });
        for (int i = 0; i < 10; i++) Assert.IsTrue(m.TryDash(Vector2.up));
        Assert.AreEqual(10, m.DashCount);
    }

    [Test]
    public void ZeroSwipeIsRejected()
    {
        var m = Make();
        Assert.IsFalse(m.TryDash(Vector2.zero));
        Assert.AreEqual(2, m.Charges);
    }
}
