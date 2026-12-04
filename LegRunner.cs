using Microsoft.Maui.Platform;

namespace ScrollOffsetRepro;

public static class LegRunner
{
	const double scrolledOffset = 500;
	const double tolerance = 1;
	static readonly TimeSpan timeout = TimeSpan.FromSeconds(15);

	public static void Log(string line) => global::Android.Util.Log.Info("C29", line);

	public static void LogVersions()
	{
		var controlsVersion = typeof(Microsoft.Maui.Controls.Button).Assembly
			.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
			.OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
			.FirstOrDefault()?.InformationalVersion;
		var apiLevel = (int)global::Android.OS.Build.VERSION.SdkInt;
		Log($"versions controls={controlsVersion} api={apiLevel}");
	}

	public static async Task RunAsync(Leg leg, ScrollPage scrollPage, Shell shell, Window window)
	{
		try
		{
			await ScrollThenReplaceHandlerAsync(leg, scrollPage, shell, window);
		}
		catch (Exception exception)
		{
			Log($"leg={leg.Name} RESULT=INVALID reason=exception exception={exception.GetType().Name}:{exception.Message.Replace('\n', ' ')}");
		}

		Log($"DONE leg={leg.Name}");
	}

	static async Task ScrollThenReplaceHandlerAsync(Leg leg, ScrollPage scrollPage, Shell shell, Window window)
	{
		var scroll = scrollPage.Scroll;
		if (leg.StartsOnPushedPage)
		{
			await shell.Navigation.PushAsync(scrollPage, false);
		}

		await WaitUntilAsync(() => HasLaidOutPlatformView(scroll));
		var originalHandler = scroll.Handler!;
		var originalPlatformView = (MauiScrollView)originalHandler.PlatformView!;

		await scroll.ScrollToAsync(0, scrolledOffset, animated: false);
		await WaitUntilAsync(() => Math.Abs(GetNativeOffset(originalPlatformView) - scrolledOffset) < tolerance);
		var nativeBefore = GetNativeOffset(originalPlatformView);
		if (Math.Abs(scroll.ScrollY - scrolledOffset) >= tolerance || Math.Abs(nativeBefore - scrolledOffset) >= tolerance)
		{
			Log($"leg={leg.Name} RESULT=INVALID reason=initial-scroll-failed ScrollY={scroll.ScrollY} native={nativeBefore}");
			return;
		}

		await TriggerAsync(leg, scrollPage, shell, window);

		var handlerReplaced = !ReferenceEquals(scroll.Handler, originalHandler);
		if (handlerReplaced != leg.ExpectsNewHandler)
		{
			Log($"leg={leg.Name} RESULT=INVALID reason=handler-replaced-was-{handlerReplaced}-expected-{leg.ExpectsNewHandler}");
			return;
		}

		await WaitUntilAsync(() => HasLaidOutPlatformView(scroll));
		var currentPlatformView = (MauiScrollView)scroll.Handler!.PlatformView!;
		await Task.Delay(1500);

		if (leg.AppliesWorkaround)
		{
			((IScrollView)scroll).VerticalOffset = 0;
		}

		var native = GetNativeOffset(currentPlatformView);
		var result = Classify(scroll.ScrollY, native);
		Log($"leg={leg.Name} ScrollYBefore={scrolledOffset} nativeBefore={nativeBefore} handlerReplaced={handlerReplaced} ScrollY={scroll.ScrollY} native={native} RESULT={result}");
	}

	static string Classify(double scrollY, double native)
	{
		if (Math.Abs(scrollY - native) < tolerance)
		{
			return "SYNCED";
		}

		return Math.Abs(scrollY - scrolledOffset) < tolerance ? "STALE" : "OTHER";
	}

	static async Task TriggerAsync(Leg leg, ScrollPage scrollPage, Shell shell, Window window)
	{
		var scroll = scrollPage.Scroll;
		var originalHandler = scroll.Handler;
		switch (leg.Trigger)
		{
			case Trigger.PushCachedPageAgain:
				await shell.Navigation.PopAsync(false);
				await WaitUntilAsync(() => scroll.Handler is null);
				await shell.Navigation.PushAsync(scrollPage, false);
				break;
			case Trigger.SetWindowPageBack:
				window.Page = new ContentPage();
				await WaitUntilAsync(() => scroll.Handler is null);
				window.Page = shell;
				break;
			case Trigger.DisconnectHandlersThenReadd:
				scrollPage.Content = null;
				scroll.DisconnectHandlers();
				scrollPage.Content = scroll;
				break;
			case Trigger.ReattachContentWithoutDisconnect:
				scrollPage.Content = null;
				scrollPage.Content = scroll;
				await Task.Delay(2000);
				return;
		}

		await WaitUntilAsync(() => scroll.Handler is not null && !ReferenceEquals(scroll.Handler, originalHandler));
	}

	static bool HasLaidOutPlatformView(ScrollView scroll) => scroll.Handler?.PlatformView is MauiScrollView { Height: > 0 };

	static double GetNativeOffset(MauiScrollView platformView) => platformView.Context!.FromPixels(platformView.ScrollY);

	// Returns on timeout so the caller's own precondition check reports what was missing.
	static async Task WaitUntilAsync(Func<bool> condition)
	{
		var deadline = DateTime.UtcNow + timeout;
		while (!condition() && DateTime.UtcNow < deadline)
		{
			await Task.Delay(100);
		}
	}
}
