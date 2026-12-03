using System.Buffers.Binary;
using System.IO.Compression;
using Sambient.Engine;
using Sambient.Seq;
using Sambient.Seq.Import;

namespace Sambient.Tests;

/// <summary>
/// Ambient Ø importer: framing, 7-bit packing, CRC, chunk walking, field decoding, value scaling, conversion, zip safety and slot
/// planning. Every byte array here is synthetic (built by the encoder or poked by hand): the repository holds no device data.
/// </summary>
public class AmbientImportTests
{
    // fixed container layout for a 4-character name (see docs/ambient-pattern-format.md)
    private const int OffSqps = 44, OffLayers = 80, OffTracks = 256, OffSteps = 320;

    private static AmbientPattern Sample(string name = "TEST")
    {
        var p = new AmbientPattern { Name = name };
        p.Settings.BpmTenths = 905; p.Settings.PatternLevel = 100; p.Settings.FxType = 3; p.Settings.FxSpeed = 70; p.Settings.FxAmount = 40;
        p.Settings.ReverbType = 7; p.Settings.ReverbMix = 88; p.Settings.FxRouting = 1;
        var b = p.Layers[0];
        b.Pitch = -120; b.Structure = 3; b.Wave = 4; b.Harmonic = 77; b.Cutoff = 61; b.Resonance = 33; b.FilterType = 3;
        b.Attack = 20; b.Release = 99; b.ReverbSend = 12; b.ShimmerSend = 34; b.Octave = -2; b.VoiceMode = 3; b.GlideOrDetune = 45;
        b.Lfo1 = new(2, 20, 1, 100, 8); b.Lfo2 = new(10, 5, 9, 50, 60); b.ModShape = 7; b.Byte7 = 22; b.Byte6 = 70; b.Byte8 = 30; b.Byte5 = -10;
        var t = p.TrackBlocks[0]; t.Length = 8; t.NoteIndex = 5; t.Level = 99; t.Pan = -17; t.RndStep = 2; t.Velocity = 90;
        p.Layers[3].Wave = 6; p.Layers[3].Byte8 = 40;
        p.StepData[0][0].SetNote(0, 60, 100); p.StepData[0][0].SetNote(1, 64, 80, 19);
        p.StepData[0][2].SetNote(0, 72, 127);
        p.StepData[0][1].SetLock(5, 50); p.StepData[0][1].SetLock(0, 12); p.StepData[0][1].SetLock(4, 99); p.StepData[0][1].SetLock(9, 7);
        p.StepData[0][20].SetLock(5, 10);   // beyond the track length (8)
        return p;
    }

    // ------------------------------------------------------------ transport

    [Fact]
    public void Pack_unpack_roundtrips_every_length_and_all_byte_values()
    {
        var rng = new Random(5);
        for (int len = 0; len < 40; len++)
        {
            var d = new byte[len]; rng.NextBytes(d);
            var packed = AmbientSyxFraming.Pack(d);
            Assert.All(packed, b => Assert.True(b < 0x80));
            Assert.Equal(d, AmbientSyxFraming.Unpack(packed));
        }
        var all = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        Assert.Equal(all, AmbientSyxFraming.Unpack(AmbientSyxFraming.Pack(all)));
    }

    [Fact]
    public void Unpack_is_msb_first()
    {
        // one group: high-bit byte 0b0100000 -> data byte 0 has bit 7 clear, data byte 1 has it set
        var u = AmbientSyxFraming.Unpack([0b0100000, 0x01, 0x02, 0, 0, 0, 0, 0]);
        Assert.Equal(new byte[] { 0x01, 0x82, 0, 0, 0, 0, 0 }, u);
        // bit 6 -> first data byte
        Assert.Equal(new byte[] { 0x81 }, AmbientSyxFraming.Unpack([0b1000000, 0x01]));
    }

    [Fact]
    public void Crc32_matches_the_standard_check_value()
        => Assert.Equal(0xCBF43926u, AmbientSyxFraming.Crc32("123456789"u8));

    [Fact]
    public void Message_framing_has_start_data_end_and_valid_sysex_bytes()
    {
        var syx = AmbientSyx.Encode(Sample());
        var msgs = AmbientSyxFraming.SplitMessages(syx);
        Assert.Equal(2 + (int)Math.Ceiling(AmbientSyx.PatternBytes / 210.0), msgs.Count);
        Assert.All(msgs, m => { Assert.Equal(0xF0, m[0]); Assert.Equal(0xF7, m[^1]); Assert.True(m.AsSpan(1, m.Length - 2).ToArray().All(b => b < 0x80)); });
        Assert.Equal(AmbientSyxFraming.KindStart, msgs[0][8]);
        Assert.Equal(AmbientSyxFraming.KindEnd, msgs[^1][8]);
        var start = AmbientSyxFraming.Unpack(msgs[0].AsSpan(9, msgs[0].Length - 10));
        Assert.Equal((uint)AmbientSyx.PatternBytes, BinaryPrimitives.ReadUInt32LittleEndian(start.AsSpan(4)));
    }

    // ------------------------------------------------------------ parse

    [Fact]
    public void Encode_then_parse_roundtrips_all_fields_with_a_valid_checksum()
    {
        var src = Sample();
        var r = AmbientSyx.Parse(AmbientSyx.Encode(src));
        Assert.Equal(AmbientChecksum.Valid, r.Checksum);
        Assert.Empty(r.Warnings);
        Assert.Equal("TEST", r.Pattern.Name);
        Assert.Equal(src.Settings.Raw, r.Pattern.Settings.Raw);
        for (int l = 0; l < 4; l++)
        {
            Assert.Equal(src.Layers[l].Raw, r.Pattern.Layers[l].Raw);
            Assert.Equal(src.TrackBlocks[l].Raw, r.Pattern.TrackBlocks[l].Raw);
            for (int s = 0; s < 64; s++) Assert.Equal(src.StepData[l][s].Raw, r.Pattern.StepData[l][s].Raw);
        }
    }

    [Theory]
    [InlineData("ABCD", 13632)]
    [InlineData("A.DUB", 13636)]
    [InlineData("ABCDEFGH", 13636)]
    public void Container_length_follows_the_padded_name(string name, int expected)
    {
        var c = AmbientSyx.EncodeContainer(Sample(name));
        Assert.Equal(expected, c.Length);
        Assert.Equal((uint)expected, BinaryPrimitives.ReadUInt32LittleEndian(c.AsSpan(4)));
        Assert.Equal(name, AmbientSyx.Parse(AmbientSyx.Encode(Sample(name))).Pattern.Name);
    }

    [Fact]
    public void Fields_are_read_from_the_documented_offsets()
    {
        var c = AmbientSyx.EncodeContainer(new AmbientPattern { Name = "POKE" });
        BinaryPrimitives.WriteUInt16LittleEndian(c.AsSpan(OffSqps + 8), 1234);       // BPM x10
        c[OffSqps + 11] = 4; c[OffSqps + 14] = 9;
        BinaryPrimitives.WriteInt16LittleEndian(c.AsSpan(OffLayers), -200);          // layer 1 pitch
        c[OffLayers + 2] = 5; c[OffLayers + 3] = 31; c[OffLayers + 4] = 100;
        c[OffLayers + 27] = 77;                                                       // cutoff
        c[OffLayers + 31] = 0xFE;                                                     // octave -2
        c[OffLayers + 40 + 29] = 2;                                                   // layer 2 voice mode
        c[OffTracks + 12 + 2] = 33; c[OffTracks + 12 + 8] = 0xF6;                    // track 2 length, pan -10
        int rec = (5 * 4 + 1) * 52;                                                   // step records are step-major: (step * 4 + track)
        c[OffSteps + rec] = 48; c[OffSteps + rec + 1] = 99;                           // track 2, step 6, note 48 vel 99
        var p = AmbientSyx.Parse(AmbientSyxFraming.BuildMessages(c)).Pattern;
        Assert.Equal(1234, p.Settings.BpmTenths); Assert.Equal(4, p.Settings.FxType); Assert.Equal(9, p.Settings.ReverbType);
        Assert.Equal(-200, p.Layers[0].Pitch); Assert.Equal(5, p.Layers[0].Structure); Assert.Equal(31, p.Layers[0].Wave);
        Assert.Equal(100, p.Layers[0].Harmonic); Assert.Equal(77, p.Layers[0].Cutoff); Assert.Equal(-2, p.Layers[0].Octave);
        Assert.Equal(2, p.Layers[1].VoiceMode);
        Assert.Equal(33, p.TrackBlocks[1].Length); Assert.Equal(-10, p.TrackBlocks[1].Pan);
        var n = p.StepData[1][5].GetNote(0);
        Assert.Equal(48, n.Note); Assert.Equal(99, n.Velocity);
    }

    [Fact]
    public void Bad_input_is_rejected_cleanly()
    {
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse([1, 2, 3]));
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse([0xF0, 1, 2, 0xF7, 0xF0, 1, 0xF7, 0xF0, 3, 0xF7]));
        var good = AmbientSyx.Encode(Sample());
        var wrongHeader = (byte[])good.Clone(); wrongHeader[2] = 0x7E;
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse(wrongHeader));
        // no start message
        var msgs = AmbientSyxFraming.SplitMessages(good).Skip(1).SelectMany(m => m).ToArray();
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse(msgs));
        // container without chunks
        var tiny = AmbientSyxFraming.BuildMessages("LMTR\x10\0\0\0\0\0\0\0\x05\0\0\0"u8.ToArray());
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse(tiny));
        // random garbage inside a valid frame never throws anything but AmbientFormatException
        var rng = new Random(9);
        for (int i = 0; i < 50; i++)
        {
            var junk = new byte[rng.Next(0, 600)]; rng.NextBytes(junk);
            try { AmbientSyx.Parse(AmbientSyxFraming.BuildMessages(junk)); } catch (AmbientFormatException) { }
        }
    }

    [Fact]
    public void Checksum_problems_import_with_a_warning()
    {
        var good = AmbientSyx.Encode(Sample());
        var msgs = AmbientSyxFraming.SplitMessages(good);
        // corrupt one data byte (stay below 0x80)
        var bad = msgs.Select(m => (byte[])m.Clone()).ToList();
        bad[3][30] ^= 0x01;
        var r = AmbientSyx.Parse(bad.SelectMany(m => m).ToArray());
        Assert.Equal(AmbientChecksum.Mismatch, r.Checksum);
        Assert.Contains(r.Warnings, w => w.Contains("checksum"));
        // missing end message
        var noEnd = msgs.Take(msgs.Count - 1).SelectMany(m => m).ToArray();
        var r2 = AmbientSyx.Parse(noEnd);
        Assert.Equal(AmbientChecksum.Missing, r2.Checksum);
        Assert.Equal("TEST", r2.Pattern.Name);
    }

    [Fact]
    public void Truncated_data_reports_the_length_mismatch()
    {
        var msgs = AmbientSyxFraming.SplitMessages(AmbientSyx.Encode(Sample()));
        msgs.RemoveAt(msgs.Count - 2);   // drop the last data message (the container is short now)
        Assert.Throws<AmbientFormatException>(() => AmbientSyx.Parse(msgs.SelectMany(m => m).ToArray()));
    }

    // ------------------------------------------------------------ conversion

    [Fact]
    public void Conversion_scales_values_into_sambient_units()
    {
        var c = AmbientConverter.ToPalette(Sample());
        var pal = c.Palette;
        Assert.Equal("TEST", pal.Name);
        Assert.Equal(91f, pal.GetGlobal(GlobalParamId.Bpm));                  // 90.5 rounds to 91, with a warning
        Assert.Contains(c.Warnings, w => w.Contains("rounded"));
        Assert.Equal(3f, pal.GetGlobal(GlobalParamId.FxType)); Assert.Equal(70f, pal.GetGlobal(GlobalParamId.FxSpeed)); Assert.Equal(40f, pal.GetGlobal(GlobalParamId.FxAmount));
        Assert.Equal(7f, pal.GetGlobal(GlobalParamId.ReverbType)); Assert.Equal(88f, pal.GetGlobal(GlobalParamId.ReverbMix));
        Assert.Equal(1f, pal.GetGlobal(GlobalParamId.FxRouting)); Assert.Equal(AmbientConverter.DeviceLevelToKnob(100), pal.GetGlobal(GlobalParamId.PatternLevel));
        Assert.Equal(-120f, pal.GetLayer(0, ParamId.Pitch));
        Assert.Equal((float)Structure.Pad2, pal.GetLayer(0, ParamId.Structure));
        Assert.Equal(5f, pal.GetLayer(0, ParamId.Wave));                       // 0-based 4 -> WAVE 5
        Assert.Equal(7f, pal.GetLayer(3, ParamId.Wave));                       // noise slot 7
        Assert.Equal(77f, pal.GetLayer(0, ParamId.Harmonic));
        Assert.Equal(40f, pal.GetLayer(3, ParamId.Harmonic));                  // noise balance comes from byte 8
        Assert.Equal((float)FilterType.BandPass, pal.GetLayer(0, ParamId.FilterType));
        Assert.Equal(61f, pal.GetLayer(0, ParamId.Cutoff)); Assert.Equal(33f, pal.GetLayer(0, ParamId.Resonance));
        Assert.Equal(20f, pal.GetLayer(0, ParamId.Attack)); Assert.Equal(99f, pal.GetLayer(0, ParamId.Release));
        Assert.Equal(12f, pal.GetLayer(0, ParamId.ReverbSend)); Assert.Equal(34f, pal.GetLayer(0, ParamId.ShimmerSend));
        Assert.Equal(0f, pal.GetLayer(0, ParamId.Octave));                      // device OCTAVE -2 is keyboard-only, see Octave_is_not_applied_to_stored_notes
        Assert.Contains(c.Warnings, w => w.Contains("OCTAVE"));
        Assert.Equal((float)VoiceMode.Unison, pal.GetLayer(0, ParamId.VoiceMode)); Assert.Equal(45f, pal.GetLayer(0, ParamId.UnisonDetune));
        Assert.Equal((float)LfoAssign.Harmonic, pal.GetLayer(0, ParamId.Lfo1Assign)); Assert.Equal(20f, pal.GetLayer(0, ParamId.Lfo1Shape));
        Assert.Equal(100f, pal.GetLayer(0, ParamId.Lfo1Depth)); Assert.Equal(8f, pal.GetLayer(0, ParamId.Lfo1Rate));
        Assert.Equal(9f, pal.GetLayer(0, ParamId.Lfo2Trig));
        Assert.Equal(AmbientConverter.DeviceLevelToKnob(99), pal.GetLayer(0, ParamId.Level)); Assert.Equal(-17f, pal.GetLayer(0, ParamId.Pan));
        Assert.Equal(8f, pal.GetLayer(0, ParamId.SeqLength)); Assert.Equal(5f, pal.GetLayer(0, ParamId.StepNote)); Assert.Equal(2f, pal.GetLayer(0, ParamId.RndStep));
        Assert.Equal(10f, pal.GetLayer(0, ParamId.ModDepth));                  // |-10|
    }

    [Fact]
    public void Tied_notes_span_from_START_to_the_END_step()
    {
        // START @1, HOLD @2 and @3, END @4: one note of 4 steps; the repeats are dropped
        var p = new AmbientPattern { Name = "TIES" };
        p.TrackBlocks[1].Length = 16;
        p.StepData[1][1].SetNote(0, 57, 90, AmbientConverter.TieStart);
        p.StepData[1][2].SetNote(0, 57, 90, AmbientConverter.TieHold);
        p.StepData[1][3].SetNote(0, 57, 90, AmbientConverter.TieHold);
        p.StepData[1][4].SetNote(0, 57, 90, AmbientConverter.TieEnd);
        p.StepData[1][6].SetNote(0, 60, 70, AmbientConverter.TieNone);          // plain note: one step
        // a tie wrapping round from the pattern end: HOLD @0 without a START, END @2
        p.StepData[1][0].SetNote(1, 50, 80, AmbientConverter.TieHold);
        p.StepData[1][1].SetNote(1, 50, 80, AmbientConverter.TieHold);
        p.StepData[1][2].SetNote(1, 50, 80, AmbientConverter.TieEnd);
        // a tie that runs to the end of the track without an END is clamped to the track length
        p.StepData[1][14].SetNote(0, 40, 80, AmbientConverter.TieStart);
        p.StepData[1][15].SetNote(0, 40, 80, AmbientConverter.TieHold);

        var t = AmbientConverter.ToPalette(p).Palette.Tracks[1];
        Assert.Equal(new StepNoteData(57, 90, 4), t.Steps[1].Notes.Single(n => n.Note == 57));
        for (int s = 2; s <= 4; s++) Assert.DoesNotContain(t.Steps[s].Notes, n => n.Note == 57);
        Assert.Equal(new StepNoteData(60, 70, 1), t.Steps[6].Notes.Single());
        Assert.Equal(new StepNoteData(50, 80, 3), t.Steps[0].Notes.Single(n => n.Note == 50));   // wrapped tie restarts at step 0
        Assert.DoesNotContain(t.Steps[1].Notes, n => n.Note == 50);
        Assert.Equal(new StepNoteData(40, 80, 2), t.Steps[14].Notes.Single());
        Assert.Empty(t.Steps[15].Notes);
    }

    [Fact]
    public void Step_records_are_step_major_across_the_four_tracks()
    {
        var p = new AmbientPattern { Name = "ORDR" };
        p.StepData[2][7].SetNote(0, 61, 99);
        var c = AmbientSyx.EncodeContainer(p);
        Assert.Equal(61, c[OffSteps + (7 * 4 + 2) * 52]);                       // record = step * 4 + track
        var back = AmbientSyx.Parse(AmbientSyx.Encode(p)).Pattern;
        Assert.Equal(61, back.StepData[2][7].GetNote(0).Note);
        Assert.False(back.StepData[0][7].HasNotes);
        Assert.False(back.StepData[2][8].HasNotes);
    }

    [Fact]
    public void Ties_survive_the_palette_to_device_and_back_roundtrip()
    {
        var pal = new PatternPalette("TIE2");
        pal.SetLayer(0, ParamId.SeqLength, 16);
        pal.Tracks[0].Steps[2].Notes.Add(StepNoteData.Make(55, 90, 4));
        pal.Tracks[0].Steps[8].Notes.Add(StepNoteData.Make(48, 80, 1));
        var dev = AmbientConverter.FromPalette(pal);
        Assert.Equal(AmbientConverter.TieStart, dev.StepData[0][2].GetNote(0).Field);
        Assert.Equal(AmbientConverter.TieHold, dev.StepData[0][3].GetNote(0).Field);
        Assert.Equal(AmbientConverter.TieHold, dev.StepData[0][4].GetNote(0).Field);
        Assert.Equal(AmbientConverter.TieEnd, dev.StepData[0][5].GetNote(0).Field);
        Assert.Equal(AmbientConverter.TieNone, dev.StepData[0][8].GetNote(0).Field);
        var back = AmbientConverter.ToPalette(AmbientSyx.Parse(AmbientSyx.Encode(dev)).Pattern).Palette;
        Assert.Equal(new StepNoteData(55, 90, 4), back.Tracks[0].Steps[2].Notes.Single());
        Assert.Equal(new StepNoteData(48, 80, 1), back.Tracks[0].Steps[8].Notes.Single());
    }

    [Theory]
    [InlineData(0)] [InlineData(5)] [InlineData(15)] [InlineData(40)] [InlineData(64)] [InlineData(100)] [InlineData(127)]
    public void Device_level_maps_to_the_same_gain_in_sambient(int device)
    {
        // device taper: amplitude-linear, gain = v / 63.5 (-inf .. +6 dB); Sambient's knob is dB-linear
        float knob = AmbientConverter.DeviceLevelToKnob(device);
        double want = device / 63.5, got = Sambient.Dsp.Params.ParamCurves.LevelGain(knob);
        if (device == 0) Assert.Equal(0.0, got);
        else Assert.InRange(20 * Math.Log10(got / want), -0.2, 0.2);              // within 0.2 dB
        if (device > 0) Assert.InRange(AmbientConverter.KnobToDeviceLevel(knob), device - 1, device + 1);
    }

    [Fact]
    public void Conversion_maps_notes_and_only_the_identified_locks()
    {
        var c = AmbientConverter.ToPalette(Sample());
        var t = c.Palette.Tracks[0];
        // 64 carries a tie START with no HOLD / END after it: a one-step note
        Assert.Equal([new StepNoteData(60, 100, 1), new StepNoteData(64, 80, 1)], t.Steps[0].Notes);
        Assert.Equal(72, t.Steps[2].Notes.Single().Note);
        Assert.Equal(100, t.Steps[0].Probability);
        Assert.Equal(50f, t.Steps[1].Locks[ParamId.Cutoff]);
        Assert.Equal(12f, t.Steps[1].Locks[ParamId.Harmonic]);
        Assert.Equal(99f, t.Steps[1].Locks[ParamId.Resonance]);
        Assert.Equal(3, t.Steps[1].Locks.Count);                                // slot 9 is unidentified: dropped
        Assert.Empty(t.Steps[20].Locks);                                        // beyond the track length
        Assert.Contains(c.Warnings, w => w.Contains("lock"));
        Assert.DoesNotContain(c.Warnings, w => w.Contains("tie"));
    }

    [Fact]
    public void Conversion_clamps_out_of_range_and_invalid_values()
    {
        var p = new AmbientPattern { Name = "x" };
        p.Settings.BpmTenths = 100; p.Settings.ReverbType = 0; p.Settings.FxType = 200;
        var b = p.Layers[1];
        b.Wave = 200; b.Structure = 9; b.Octave = 100; b.VoiceMode = 9; b.FilterType = 8;
        b.Lfo1 = new(6, 99, 99, 1, 1); b.Lfo2 = new(16, 0, 0, 0, 0);
        p.Layers[3].Wave = 99;
        p.TrackBlocks[2].Length = 0; p.TrackBlocks[2].NoteIndex = 99;
        p.StepData[0][0].SetNote(0, 200, 5);          // note out of range: skipped
        p.StepData[0][0].SetNote(1, 50, 0);           // velocity 0: clamped to 1
        var c = AmbientConverter.ToPalette(p);
        var pal = c.Palette;
        Assert.Equal(40f, pal.GetGlobal(GlobalParamId.Bpm));
        Assert.Equal(32f, pal.GetLayer(1, ParamId.Wave)); Assert.Equal(5f, pal.GetLayer(1, ParamId.Structure));
        Assert.Equal(0f, pal.GetLayer(1, ParamId.Octave)); Assert.Equal(4f, pal.GetLayer(1, ParamId.VoiceMode)); Assert.Equal(3f, pal.GetLayer(1, ParamId.FilterType));
        Assert.Equal(0f, pal.GetLayer(1, ParamId.Lfo1Assign)); Assert.Equal(0f, pal.GetLayer(1, ParamId.Lfo2Assign));
        Assert.Equal(23f, pal.GetLayer(1, ParamId.Lfo1Shape)); Assert.Equal(9f, pal.GetLayer(1, ParamId.Lfo1Trig));
        Assert.Equal(8f, pal.GetLayer(3, ParamId.Wave));
        Assert.Equal(1f, pal.GetLayer(2, ParamId.SeqLength)); Assert.Equal(14f, pal.GetLayer(2, ParamId.StepNote));
        Assert.Equal([new StepNoteData(50, 1, 1)], pal.Tracks[0].Steps[0].Notes);
        Assert.InRange(pal.GetGlobal(GlobalParamId.ReverbType), 0, 9);
    }

    [Theory]
    [InlineData(0, -2, 33)]    // a DRONE layer at the hardware default octave: the stored A1 (55 Hz) must stay A1
    [InlineData(1, 1, 88)]
    [InlineData(2, -3, 40)]
    [InlineData(3, 2, 60)]     // the NOISE layer behaves the same
    public void Octave_is_not_applied_to_stored_notes(int layer, int octave, int note)
    {
        // Evidence (docs, section 12): the stored notes of the factory patterns follow the layer OCTAVE by ~12 semitones per step and the
        // recordings sound at the stored pitch, i.e. OCTAVE only shifts the keyboard on the device. Sambient plays sequenced notes through
        // OCTAVE, so the importer must leave it at 0 and keep the note number.
        var p = new AmbientPattern { Name = "OCT" };
        p.Layers[layer].Octave = octave; p.Layers[layer].Structure = layer == 3 ? 6 : 0;
        p.TrackBlocks[layer].Length = 4;
        p.StepData[layer][0].SetNote(0, note, 100);
        var c = AmbientConverter.ToPalette(p);
        Assert.Equal(0f, c.Palette.GetLayer(layer, ParamId.Octave));
        Assert.Equal([new StepNoteData(note, 100, 1)], c.Palette.Tracks[layer].Steps[0].Notes);
        Assert.Contains(c.Warnings, w => w.Contains("OCTAVE"));
        // no warning when nothing is shifted
        p.Layers[layer].Octave = 0;
        Assert.DoesNotContain(AmbientConverter.ToPalette(p).Warnings, w => w.Contains("OCTAVE"));
    }

    [Fact]
    public void Export_bakes_the_layer_octave_into_the_stored_notes_and_keeps_the_sounding_pitch_on_reimport()
    {
        var pal = new PatternPalette("BAKE");
        pal.SetLayer(0, ParamId.Octave, -2); pal.Tracks[0].Steps[0].Notes.Add(StepNoteData.Make(57, 100));     // sounds at 57 - 24 = 33
        pal.SetLayer(1, ParamId.Octave, 1); pal.Tracks[1].Steps[0].Notes.Add(StepNoteData.Make(120, 100));     // 120 + 12 clamps to 127
        var dev = AmbientConverter.FromPalette(pal);
        Assert.Equal(-2, dev.Layers[0].Octave);
        Assert.Equal(33, dev.StepData[0][0].GetNote(0).Note);
        Assert.Equal(127, dev.StepData[1][0].GetNote(0).Note);
        var back = AmbientConverter.ToPalette(AmbientSyx.Parse(AmbientSyx.Encode(dev)).Pattern).Palette;
        Assert.Equal(0f, back.GetLayer(0, ParamId.Octave));
        Assert.Equal(33, back.Tracks[0].Steps[0].Notes[0].Note);
    }

    [Fact]
    public void Palette_to_device_and_back_keeps_the_mapped_fields()
    {
        var pal = new PatternPalette("ROUND");
        pal.SetGlobal(GlobalParamId.Bpm, 77); pal.SetGlobal(GlobalParamId.ReverbType, 4); pal.SetGlobal(GlobalParamId.FxType, 2); pal.SetGlobal(GlobalParamId.FxAmount, 55);
        pal.SetLayer(1, ParamId.Wave, 12); pal.SetLayer(1, ParamId.Harmonic, 101); pal.SetLayer(1, ParamId.Cutoff, 55); pal.SetLayer(1, ParamId.Pan, -20);
        pal.SetLayer(2, ParamId.SeqLength, 9); pal.SetLayer(2, ParamId.Octave, -1); pal.SetLayer(0, ParamId.Lfo2Assign, 10); pal.SetLayer(0, ParamId.Lfo2Depth, 33);
        pal.Tracks[1].Steps[4].Notes.Add(StepNoteData.Make(55, 90));
        pal.Tracks[1].Steps[4].Locks[ParamId.Cutoff] = 44;
        var syx = AmbientSyx.Encode(AmbientConverter.FromPalette(pal));
        var back = AmbientConverter.ToPalette(AmbientSyx.Parse(syx).Pattern).Palette;
        Assert.Equal("ROUND", back.Name.TrimEnd());
        foreach (var g in new[] { GlobalParamId.Bpm, GlobalParamId.ReverbType, GlobalParamId.FxType, GlobalParamId.FxAmount })
            Assert.Equal(pal.GetGlobal(g), back.GetGlobal(g));
        foreach (var (l, id) in new[] { (1, ParamId.Wave), (1, ParamId.Harmonic), (1, ParamId.Cutoff), (1, ParamId.Pan), (2, ParamId.SeqLength), (0, ParamId.Lfo2Assign), (0, ParamId.Lfo2Depth) })
            Assert.Equal(pal.GetLayer(l, id), back.GetLayer(l, id));
        Assert.Equal(pal.Tracks[1].Steps[4].Notes, back.Tracks[1].Steps[4].Notes);
        Assert.Equal(44f, back.Tracks[1].Steps[4].Locks[ParamId.Cutoff]);
    }

    [Fact]
    public async Task A_converted_pattern_renders_finite_audio()
    {
        var pal = AmbientConverter.ToPalette(Sample()).Palette;
        var project = Project.CreateNew("t"); project.SetPalette(4, 0, pal);
        var bank = new PatternBank(project);
        var engine = new AudioEngine(48000);
        var seq = new Sequencer(engine, bank);
        await Task.WhenAll(Enumerable.Range(0, 3).Select(l => (int)pal.GetLayer(l, ParamId.Wave)).Distinct().Select(engine.Bank.EnsureBuiltAsync)
            .Concat([engine.Noise.EnsureBuiltAsync((int)pal.GetLayer(3, ParamId.Wave))]).ToArray());
        seq.SelectPalette(4, 0);
        var buf = new float[512];
        engine.Render(buf, 256); seq.Poll(); seq.Play();
        float peak = 0;
        for (int i = 0; i < 48000 * 2 / 256; i++) { engine.Render(buf, 256); seq.Poll(); foreach (var v in buf) { Assert.True(float.IsFinite(v)); peak = Math.Max(peak, Math.Abs(v)); } }
        Assert.True(peak > 0.001f, "peak " + peak);
    }

    // ------------------------------------------------------------ firmware (compact factory patterns)

    /// <summary>The compact form of an exported container: SQSD cut to the first 4 x max(track length) step records (chunk lengths unchanged).</summary>
    private static byte[] Compact(byte[] full, int maxLen)
    {
        int sqsd = full.AsSpan().IndexOf("SQSD"u8);                               // 304 for 4-character names, 308 for 5..8
        return full.AsSpan(0, sqsd + 16 + 4 * maxLen * AmbientStep.Size).ToArray();
    }

    /// <summary>A synthetic firmware stream: SysEx messages with the 0x7F device byte, kinds 0 / 1 / 2, an unrelated prefix and tail.</summary>
    private static byte[] Firmware(params byte[][] containers)
    {
        var image = new List<byte>(new byte[300]);                                // directory-like junk in front
        foreach (var c in containers) image.AddRange(c);
        image.AddRange("LMTR"u8.ToArray()); image.AddRange(new byte[40]);         // a tail that is not a pattern
        var data = image.ToArray();
        var o = new List<byte>();
        void Msg(byte kind, byte[] payload) { o.AddRange(new byte[] { 0xF0, 0x00, 0x48, 0x04, 0x00, 0x00, 0x0D, 0x7F, kind }); o.AddRange(payload); o.Add(0xF7); }
        var len = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(len, (uint)data.Length);
        Msg(0, AmbientSyxFraming.Pack(len));
        for (int k = 0; k < data.Length; k += 210) Msg(1, AmbientSyxFraming.Pack(data.AsSpan(k, Math.Min(210, data.Length - k))));
        Msg(2, []);
        return o.ToArray();
    }

    [Fact]
    public void Firmware_reader_expands_the_compact_SQSD_to_the_full_pattern()
    {
        var a = Sample("AAAA");                       // track length 8 .. longest 8 -> 32 records stored
        var b = new AmbientPattern { Name = "LONGNAME" };
        b.TrackBlocks[0].Length = 16; b.TrackBlocks[1].Length = 20; b.TrackBlocks[2].Length = 16; b.TrackBlocks[3].Length = 16;
        b.StepData[1][19].SetNote(0, 66, 100); b.StepData[3][3].SetNote(0, 40, 90);
        b.StepData[0][40].SetNote(0, 99, 100);        // beyond 4 x 20 stored records: not in the compact form
        var fwBytes = Firmware(Compact(AmbientSyx.EncodeContainer(a), 8), Compact(AmbientSyx.EncodeContainer(b), 20));
        var list = AmbientFirmware.ReadFactoryPatterns(fwBytes);
        Assert.Equal(2, list.Count);
        Assert.Equal(["AAAA", "LONGNAME"], list.Select(x => x.Name).ToArray());
        Assert.Equal([32, 80], list.Select(x => x.StoredSteps).ToArray());
        // everything inside the stored records equals the source, everything else is empty
        for (int t = 0; t < 4; t++) Assert.Equal(a.TrackBlocks[t].Raw, list[0].Pattern.TrackBlocks[t].Raw);
        for (int t = 0; t < 4; t++)
            for (int s = 0; s < 64; s++)
            {
                Assert.Equal(s < 8 ? a.StepData[t][s].Raw : new AmbientStep().Raw, list[0].Pattern.StepData[t][s].Raw);
                Assert.Equal(s < 20 ? b.StepData[t][s].Raw : new AmbientStep().Raw, list[1].Pattern.StepData[t][s].Raw);
            }
        Assert.Equal(66, list[1].Pattern.StepData[1][19].GetNote(0).Note);
        Assert.Equal(a.Settings.Raw, list[0].Pattern.Settings.Raw);
        Assert.Equal([0, 1], list.Select(x => x.Index).ToArray());
        // by name, case-insensitive
        Assert.Equal("LONGNAME", AmbientFirmware.ReadFactoryPatterns(fwBytes, "longname").Single().Name);
        Assert.Equal(1, AmbientFirmware.ReadFactoryPatterns(fwBytes, "LONGNAME").Single().Index);
    }

    [Fact]
    public void Firmware_reader_rejects_garbage_and_oversized_input()
    {
        Assert.Throws<AmbientFormatException>(() => AmbientFirmware.ReadFactoryPatterns([1, 2, 3]));
        Assert.Throws<AmbientFormatException>(() => AmbientFirmware.ReadFactoryPatterns(AmbientSyx.Encode(Sample())));   // a pattern export is not a firmware (wrong device byte)
        Assert.Throws<AmbientFormatException>(() => AmbientFirmware.UnpackImage(new byte[AmbientFirmware.MaxFirmwareBytes + 1]));
        var rng = new Random(3);
        for (int i = 0; i < 30; i++)
        {
            var junk = new byte[rng.Next(2000, 6000)]; rng.NextBytes(junk);
            for (int k = 0; k < junk.Length; k++) junk[k] &= 0x7F;
            try { AmbientFirmware.ReadPatternsFromImage(junk); } catch (AmbientFormatException) { }
        }
        // a truncated container never yields a pattern
        var cut = Compact(AmbientSyx.EncodeContainer(Sample()), 8).AsSpan(0, 200).ToArray();
        Assert.Empty(AmbientFirmware.ReadPatternsFromImage([.. cut, .. new byte[100]]));
    }

    // ------------------------------------------------------------ zip + files

    private static byte[] Zip(params (string Name, byte[] Data)[] entries)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
            foreach (var (n, d) in entries) { using var s = z.CreateEntry(n).Open(); s.Write(d); }
        return ms.ToArray();
    }

    [Fact]
    public void Zip_reads_syx_entries_and_skips_junk_and_ignores_paths()
    {
        var a = AmbientSyx.Encode(Sample("AAAA")); var b = AmbientSyx.Encode(Sample("BBBB"));
        var zip = Zip(("x/AAAA.syx", a), ("__MACOSX/x/._AAAA.syx", [1, 2, 3]), ("x/.hidden.syx", a), ("../../evil/BBBB.SYX", b), ("readme.txt", [1]));
        var r = AmbientSyx.ReadZip(zip);
        Assert.Equal(["AAAA", "BBBB"], r.Select(x => x.Parsed!.Pattern.Name).ToArray());
        Assert.Equal(["AAAA.syx", "BBBB.SYX"], r.Select(x => x.Source).ToArray());   // leaf names only
    }

    [Fact]
    public void Zip_guards_against_bombs_and_garbage()
    {
        var big = new byte[AmbientSyx.MaxZipEntryBytes + 10];             // compresses to almost nothing
        var r = AmbientSyx.ReadZip(Zip(("bomb.syx", big)));
        Assert.Single(r); Assert.Contains("too large", r[0].Error);
        var many = Enumerable.Range(0, AmbientSyx.MaxZipEntries + 5).Select(i => ($"f{i}.syx", new byte[] { 1 })).ToArray();
        var r2 = AmbientSyx.ReadZip(Zip(many));
        Assert.Contains(r2, x => x.Error!.Contains("too many"));
        Assert.Contains("not a readable zip", AmbientSyx.ReadZip([0x50, 0x4B, 3, 4, 0, 0])[0].Error);
        Assert.Contains("no .syx", AmbientSyx.ReadZip(Zip(("a.txt", [1])))[0].Error);
        var bad = AmbientSyx.ReadZip(Zip(("bad.syx", [0xF0, 0xF7])));
        Assert.NotNull(bad[0].Error);
    }

    [Fact]
    public void ReadFile_handles_syx_zip_and_missing_files()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sambient-amb-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var syx = AmbientSyx.Encode(Sample("FILE"));
            File.WriteAllBytes(Path.Combine(dir, "one.syx"), syx);
            File.WriteAllBytes(Path.Combine(dir, "pack.zip"), Zip(("FILE.syx", syx), ("two.syx", AmbientSyx.Encode(Sample("TWO.")))));
            File.WriteAllBytes(Path.Combine(dir, "junk.syx"), [1, 2, 3]);
            Assert.Equal("FILE", AmbientSyx.ReadFile(Path.Combine(dir, "one.syx")).Single().Parsed!.Pattern.Name);
            Assert.Equal(2, AmbientSyx.ReadFile(Path.Combine(dir, "pack.zip")).Count);
            Assert.NotNull(AmbientSyx.ReadFile(Path.Combine(dir, "junk.syx")).Single().Error);
            Assert.NotNull(AmbientSyx.ReadFile(Path.Combine(dir, "nope.syx")).Single().Error);
        }
        finally { Directory.Delete(dir, true); }
    }

    // ------------------------------------------------------------ planning

    private static List<AmbientConversion> Items(int n) => Enumerable.Range(0, n).Select(i => AmbientConverter.ToPalette(Sample("P" + i.ToString("00") + "X"))).ToList();

    [Fact]
    public void Next_free_fills_init_slots_of_the_user_banks_and_skips_used_ones()
    {
        var project = Project.CreateNew();
        project.SetPalette(4, 1, new PatternPalette("USED")); project.MarkClean();
        var plan = AmbientImportPlanner.Plan(project, Items(3), ImportTargetMode.NextFree);
        Assert.Equal([(4, 0), (4, 2), (4, 3)], plan.Assignments.Select(a => (a.Bank, a.Slot)).ToArray());
        Assert.Equal(0, plan.OverwriteCount);
        Assert.False(project.IsDirty);
        Assert.Equal(3, AmbientImportPlanner.Apply(project, plan));
        Assert.True(project.IsDirty);
        Assert.Equal("P01X", project.GetName(4, 2).TrimEnd());
        var again = AmbientImportPlanner.Plan(project, Items(1), ImportTargetMode.NextFree);
        Assert.Equal((4, 4), (again.Assignments[0].Bank, again.Assignments[0].Slot));
    }

    [Fact]
    public void Next_free_reports_patterns_that_do_not_fit()
    {
        var project = Project.CreateNew();
        var plan = AmbientImportPlanner.Plan(project, Items(70), ImportTargetMode.NextFree);   // only 64 user slots
        Assert.Equal(64, plan.Assignments.Count); Assert.Equal(6, plan.NotPlaced);
    }

    [Fact]
    public void Starting_at_flags_overwrites_and_never_leaves_the_bank_range()
    {
        var project = Project.CreateNew();
        var plan = AmbientImportPlanner.Plan(project, Items(3), ImportTargetMode.StartingAt, 0, 14);   // factory banks are used slots
        Assert.Equal(3, plan.OverwriteCount);
        Assert.Equal([(0, 14), (0, 15), (1, 0)], plan.Assignments.Select(a => (a.Bank, a.Slot)).ToArray());
        Assert.All(plan.Assignments, a => Assert.NotNull(a.ExistingName));
        var tail = AmbientImportPlanner.Plan(project, Items(3), ImportTargetMode.StartingAt, 7, 14);
        Assert.Equal(2, tail.Assignments.Count); Assert.Equal(1, tail.NotPlaced); Assert.Equal(0, tail.OverwriteCount);
    }

    // ------------------------------------------------------------ optional local samples

    /// <summary>Runs only when SAMBIENT_AMBIENT_SAMPLES points at a folder of device exports (never part of the repository).</summary>
    [Fact]
    public async Task Local_samples_parse_convert_and_render()
    {
        string? dir = Environment.GetEnvironmentVariable("SAMBIENT_AMBIENT_SAMPLES");
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        var files = Directory.EnumerateFiles(dir, "*.syx", SearchOption.AllDirectories).Where(f => !f.Contains("__MACOSX")).OrderBy(f => f).ToList();
        Assert.NotEmpty(files);
        foreach (var f in files)
        {
            var res = AmbientSyx.ReadFile(f).Single();
            Assert.True(res.Parsed != null, f + ": " + res.Error);
            Assert.Equal(AmbientChecksum.Valid, res.Parsed!.Checksum);
            Assert.Equal(Path.GetFileNameWithoutExtension(f), res.Parsed.Pattern.Name);
            var pal = AmbientConverter.ToPalette(res.Parsed.Pattern).Palette;
            var project = Project.CreateNew(); project.SetPalette(4, 0, pal);
            var engine = new AudioEngine(48000);
            var seq = new Sequencer(engine, new PatternBank(project));
            await Task.WhenAll(Enumerable.Range(0, 3).Select(l => (int)pal.GetLayer(l, ParamId.Wave)).Distinct().Select(engine.Bank.EnsureBuiltAsync)
                .Concat([engine.Noise.EnsureBuiltAsync((int)pal.GetLayer(3, ParamId.Wave))]).ToArray());
            seq.SelectPalette(4, 0);
            var buf = new float[512];
            engine.Render(buf, 256); seq.Poll(); seq.Play();
            for (int i = 0; i < 48000 * 4 / 256; i++) { engine.Render(buf, 256); seq.Poll(); foreach (var v in buf) Assert.True(float.IsFinite(v), f); }
        }
    }

    /// <summary>Runs only when SAMBIENT_AMBIENT_FIRMWARE (a firmware .syx) and SAMBIENT_AMBIENT_SAMPLES (device exports) are set: the compact factory
    /// patterns must equal the exports of the same name wherever the compact form stores data.</summary>
    [Fact]
    public void Local_firmware_factory_patterns_match_the_exports()
    {
        string? fw = Environment.GetEnvironmentVariable("SAMBIENT_AMBIENT_FIRMWARE"), dir = Environment.GetEnvironmentVariable("SAMBIENT_AMBIENT_SAMPLES");
        if (string.IsNullOrEmpty(fw) || !File.Exists(fw) || string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        var factory = AmbientFirmware.ReadFactoryPatterns(File.ReadAllBytes(fw));
        Assert.Equal(64, factory.Count);
        int compared = 0;
        foreach (var f in Directory.EnumerateFiles(dir, "*.syx", SearchOption.AllDirectories).Where(f => !f.Contains("__MACOSX")))
        {
            var ex = AmbientSyx.ReadFile(f).Single().Parsed!.Pattern;
            var fp = factory.FirstOrDefault(x => x.Name == ex.Name);
            if (fp == null) continue;
            compared++;
            for (int t = 0; t < 4; t++) { Assert.Equal(ex.TrackBlocks[t].Length, fp.Pattern.TrackBlocks[t].Length); Assert.Equal(ex.TrackBlocks[t].NoteIndex, fp.Pattern.TrackBlocks[t].NoteIndex); }   // exports may carry user edits (pan ...)
            int rows = fp.StoredSteps / 4;
            for (int t = 0; t < 4; t++) for (int s = 0; s < rows; s++) Assert.Equal(ex.StepData[t][s].Raw, fp.Pattern.StepData[t][s].Raw);
        }
        Assert.True(compared > 0);
    }
}
