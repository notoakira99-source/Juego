using System.Runtime.InteropServices;
using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Titanes;

[Activity(Label = "Titanes de Acero", MainLauncher = true, ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden,
    Theme = "@android:style/Theme.NoTitleBar.Fullscreen")]
[MetaData("android.app.lib_name", Value = "raylib")]
public class MainActivity : NativeActivity
{
    delegate void Entrada();
    static readonly Entrada entrada = () => { Program.Arrancar(); Android.OS.Process.KillProcess(Android.OS.Process.MyPid()); };

    [DllImport("raylib")] static extern void SetMainCallback(Entrada e);

    protected override void OnCreate(Bundle estado)
    {
        Java.Lang.JavaSystem.LoadLibrary("raylib");
        SetMainCallback(entrada);
        base.OnCreate(estado);
    }
}
