namespace Fluent.RRA.Air;

internal sealed record Choice(string Label, int Value);
internal sealed record ServerChoice(string Label, int Kind, string Id, bool Enabled, string Reason = "");
internal sealed record LanguageChoice(string Label, string Code);
