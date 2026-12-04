namespace ScrollOffsetRepro;

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState)
	{
		LegRunner.LogVersions();
		var leg = Leg.All.FirstOrDefault(candidate => candidate.Name == LegSelection.LegName);
		if (leg is null)
		{
			LegRunner.Log($"leg={LegSelection.LegName} RESULT=INVALID reason=unknown-leg");
			LegRunner.Log($"DONE leg={LegSelection.LegName}");
			return new Window(new ContentPage());
		}

		var scrollPage = new ScrollPage();
		var firstPage = leg.StartsOnPushedPage ? new ContentPage { Content = new Label { Text = "Home" } } : scrollPage;
		var shell = new Shell();
		shell.Items.Add(new ShellContent { Title = "Home", Route = "Home", Content = firstPage });

		var window = new Window(shell);
		var started = false;
		firstPage.Loaded += async (_, _) =>
		{
			if (started)
			{
				return;
			}

			started = true;
			await LegRunner.RunAsync(leg, scrollPage, shell, window);
		};

		return window;
	}
}

public class ScrollPage : ContentPage
{
	public ScrollView Scroll { get; } = new()
	{
		Content = new VerticalStackLayout
		{
			Children =
			{
				new Label { Text = "Top" },
				new BoxView { HeightRequest = 3000, Color = Colors.SteelBlue },
				new Label { Text = "Bottom" },
			}
		}
	};

	public ScrollPage() => Content = Scroll;
}
