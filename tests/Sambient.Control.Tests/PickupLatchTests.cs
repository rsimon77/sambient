using Sambient.Control;
using Xunit;

namespace Sambient.Control.Tests;

public class PickupLatchTests
{
    [Fact]
    public void FarKnobIsIgnoredUntilItCrossesFromBelow()
    {
        var l = new PickupLatch();
        Assert.False(l.Process(10, 64));
        Assert.Equal(1, l.WaitingDirection);                 // has to be turned up
        Assert.False(l.Process(40, 64));
        Assert.False(l.IsPickedUp);
        Assert.True(l.Process(70, 64));                      // crossed 64
        Assert.True(l.IsPickedUp);
        Assert.True(l.Process(20, 64));                      // now it follows freely
        Assert.Equal(0, l.WaitingDirection);
    }

    [Fact]
    public void CrossingFromAbove()
    {
        var l = new PickupLatch();
        Assert.False(l.Process(120, 30));
        Assert.Equal(-1, l.WaitingDirection);
        Assert.False(l.Process(60, 30));
        Assert.True(l.Process(25, 30));
    }

    [Fact]
    public void WithinOneStepPicksUpImmediately()
    {
        var l = new PickupLatch();
        Assert.True(l.Process(65, 64));
        l.Reset();
        Assert.True(l.Process(63, 64));
        l.Reset();
        Assert.False(l.Process(66, 64));                     // 2 away
    }

    [Fact]
    public void FastJumpOverTheValueCountsAsCrossing()
    {
        var l = new PickupLatch();
        Assert.False(l.Process(0, 64));
        Assert.True(l.Process(127, 64));
    }

    [Fact]
    public void ResetRequiresANewPickup()
    {
        var l = new PickupLatch();
        Assert.True(l.Process(64, 64));
        l.Reset();
        Assert.False(l.IsPickedUp);
        Assert.False(l.Process(100, 20));
        Assert.True(l.Process(10, 20));
    }

    [Fact]
    public void TheStoredValueMovingTowardsTheKnobPicksItUp()
    {
        var l = new PickupLatch();
        Assert.False(l.Process(100, 20));
        Assert.True(l.Process(100, 99.5));                  // the parameter was edited in the UI up to the knob
    }
}
