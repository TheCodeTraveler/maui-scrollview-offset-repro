namespace ScrollOffsetRepro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public static class LegSelection
{
	public static string? LegName { get; set; }
}
