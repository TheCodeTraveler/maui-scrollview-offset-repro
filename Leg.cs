namespace ScrollOffsetRepro;

public enum Trigger
{
	PushCachedPageAgain,
	SetWindowPageBack,
	DisconnectHandlersThenReadd,
	ReattachContentWithoutDisconnect,
}

public sealed record Leg(string Name, Trigger Trigger, bool AppliesWorkaround)
{
	public bool ExpectsNewHandler => Trigger != Trigger.ReattachContentWithoutDisconnect;

	public bool StartsOnPushedPage => Trigger == Trigger.PushCachedPageAgain;

	public static IReadOnlyList<Leg> All { get; } =
	[
		new("bug-repush", Trigger.PushCachedPageAgain, AppliesWorkaround: false),
		new("fix-repush", Trigger.PushCachedPageAgain, AppliesWorkaround: true),
		new("bug-window-page", Trigger.SetWindowPageBack, AppliesWorkaround: false),
		new("fix-window-page", Trigger.SetWindowPageBack, AppliesWorkaround: true),
		new("bug-disconnect", Trigger.DisconnectHandlersThenReadd, AppliesWorkaround: false),
		new("fix-disconnect", Trigger.DisconnectHandlersThenReadd, AppliesWorkaround: true),
		new("control-reattach", Trigger.ReattachContentWithoutDisconnect, AppliesWorkaround: false),
	];
}
