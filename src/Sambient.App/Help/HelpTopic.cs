namespace Sambient.App.Tips;

/// <summary>
/// One tooltip text: bold <see cref="Title"/>, explanatory <see cref="Body"/>, optional dim <see cref="Range"/> and
/// <see cref="Shortcut"/> lines, and a "right-click: MIDI learn" hint when <see cref="MidiLearn"/> is set.
/// </summary>
public sealed record HelpTopic(string Title, string Body, string? Range = null, string? Shortcut = null, bool MidiLearn = false);
