using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;

namespace AuraDesktop;
public static class Brand {
    const string Resource="AuraDesktop.Brand.ico";
    static Stream Open()=>typeof(Brand).Assembly.GetManifestResourceStream(Resource)??throw new InvalidOperationException(Localization.T("Ícone do Aura indisponível."));
    static readonly Lazy<Drawing.Icon> Tray=new(()=>{
        using var stream=Open();
        using var icon=new Drawing.Icon(stream,16,16);
        return (Drawing.Icon)icon.Clone();
    });
    static readonly Lazy<BitmapSource> Window=new(()=>{
        using var stream=Open();
        var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        var frame=decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();
        frame.Freeze();return frame;
    });
    public static Drawing.Icon TrayIcon=>Tray.Value;
    public static BitmapSource WindowIcon=>Window.Value;
    public static bool Test()=>TrayIcon.Handle!=IntPtr.Zero&&WindowIcon.PixelWidth==256;
}
