using Android.App;
using Android.Content.PM;
using Android.OS;

namespace ScrollOffsetRepro;

[Activity(Name = "com.example.scrolloffsetrepro.MainActivity", Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.Mcc | ConfigChanges.Mnc)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		LegSelection.LegName = Intent?.GetStringExtra("leg");
		base.OnCreate(savedInstanceState);
	}
}
