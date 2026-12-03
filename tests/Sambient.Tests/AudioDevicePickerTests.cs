using Sambient.Audio;
using Xunit;

namespace Sambient.Tests;

public class AudioDevicePickerTests
{
    private static readonly AudioDeviceInfo Speakers = new(0, "MacBook Pro Speakers", 48000, 2, true);
    private static readonly AudioDeviceInfo Interface = new(3, "USB Audio Interface", 48000, 2, false);
    private static readonly AudioDeviceInfo[] Both = [Speakers, Interface];

    [Fact]
    public void TheSavedDeviceIsPickedByName_EvenWhenItsIdChanged()
    {
        var moved = new AudioDeviceInfo(7, "USB Audio Interface", 44100, 2, false);
        Assert.Same(Interface, AudioDevicePicker.Pick(Both, "USB Audio Interface", out bool missing));
        Assert.False(missing);
        Assert.Same(moved, AudioDevicePicker.Pick([Speakers, moved], "USB Audio Interface", out _));
    }

    [Fact]
    public void WithoutASavedName_TheSystemDefaultIsPicked()
    {
        Assert.Same(Speakers, AudioDevicePicker.Pick(Both, null, out bool missing));
        Assert.False(missing);
        Assert.Same(Speakers, AudioDevicePicker.Pick(Both, "  ", out _));
    }

    [Fact]
    public void AMissingSavedDevice_FallsBackToTheDefault_AndSaysSo()
    {
        Assert.Same(Speakers, AudioDevicePicker.Pick(Both, "Unplugged DAC", out bool missing));
        Assert.True(missing);
        // no default flagged: the first device; no devices at all: null
        Assert.Same(Interface, AudioDevicePicker.Pick([Interface], "Unplugged DAC", out _));
        Assert.Null(AudioDevicePicker.Pick([], "Unplugged DAC", out _));
    }
}
