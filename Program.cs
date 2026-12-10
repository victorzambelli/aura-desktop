using System;
using static AuraDesktop.Localization;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace AuraDesktop;
public sealed class Group {
    public string Title {get;set;} = "";
    public double X {get;set;}
    public double Y {get;set;}
    public double Width {get;set;}=330;
    public double Height {get;set;}=250;
    public bool Collapsed {get;set;}
    public List<string> Items {get;set;}=new();
}
public static class Native {
    [DllImport("user32.dll", EntryPoint="GetWindowLongW", SetLastError=true)] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll", EntryPoint="SetWindowLongW", SetLastError=true)] static extern int SetWindowLong(IntPtr h,int index,int value);
    public static void ExcludeFromSwitcher(Window window){
        var h=new WindowInteropHelper(window).Handle;
        if(h==IntPtr.Zero)return;
        const int GWL_EXSTYLE=-20, WS_EX_TOOLWINDOW=0x80, WS_EX_APPWINDOW=0x40000;
        int before=GetWindowLong(h,GWL_EXSTYLE);
        int after=(before|WS_EX_TOOLWINDOW)&~WS_EX_APPWINDOW;
        if(before!=after){
            SetWindowLong(h,GWL_EXSTYLE,after);
            SetWindowPos(h,IntPtr.Zero,0,0,0,0,0x37);
        }
    }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string? title);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct Info { public IntPtr icon; public int index; public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string display;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type; }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attrs,out Info info,uint size,uint flags);
    public static ImageSource? Icon(string path) {
        var r=SHGetFileInfo(path,0,out var info,(uint)Marshal.SizeOf<Info>(),0x100);
        if(r==IntPtr.Zero || info.icon==IntPtr.Zero) return null;
        try { var img=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(32,32)); img.Freeze(); return img; }
        finally {DestroyIcon(info.icon);}
    }
    public static IntPtr Host() {
        foreach(string cls in new[]{"Progman","WorkerW"}) {
            IntPtr h=IntPtr.Zero;
            while((h=FindWindowEx(IntPtr.Zero,h,cls,null))!=IntPtr.Zero)
                if(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero) return h;
        }
        return IntPtr.Zero;
    }
    public static IntPtr IconView() {
        var h=Host(); if(h==IntPtr.Zero) return IntPtr.Zero;
        return FindWindowEx(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null),IntPtr.Zero,"SysListView32",null);
    }
    public static void Lower(Window w) {
        var h=new WindowInteropHelper(w).Handle; var host=Host();
        if(h==IntPtr.Zero || host==IntPtr.Zero) return;
        var above=GetWindow(host,3); // previous window in z-order
        if(above!=h && above!=IntPtr.Zero) SetWindowPos(h,above,0,0,0,0,0x13);
    }
}
public static class ShortcutLibrary {
    public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesktop","Library");
    public static string Import(string path) {
        var full=Path.GetFullPath(path);
        if(full.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return full;
        var ext=Path.GetExtension(full);
        // Ordinary files remain linked to their original location.
        if(!ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase)&&!ext.Equals(".rdp",StringComparison.OrdinalIgnoreCase))return full;
        var key=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(full.ToUpperInvariant()))).Substring(0,24);
        var folder=Path.Combine(Root,key);
        Directory.CreateDirectory(folder);
        var dest=Path.Combine(folder,Path.GetFileName(full));
        if(!File.Exists(dest))File.Copy(full,dest,false);
        return dest;
    }
}
public static class StartupRegistration {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName="AuraDesktop";
    public static bool Enabled(){
        using var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string value&&!string.IsNullOrWhiteSpace(value);
    }
    public static void SetEnabled(bool enabled){
        using var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
        if(enabled){
            var exe=Environment.ProcessPath??throw new InvalidOperationException(T("Executável não localizado."));
            key.SetValue(ValueName,"\""+exe+"\" --startup",Microsoft.Win32.RegistryValueKind.String);
        }else key.DeleteValue(ValueName,false);
    }
}
public sealed class Aura : Application {
    readonly string root=AppContext.BaseDirectory;
    readonly string state=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesktop","layout.json");
    readonly List<PanelWindow> windows=new();
    List<Group> groups=new();
    Forms.NotifyIcon? tray;
    IntPtr hiddenView;
    bool initializing=true;
    readonly string cleanSetting=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesktop","clean-mode.txt");
    bool CleanMode()=>File.Exists(cleanSetting)&&File.ReadAllText(cleanSetting).Trim()=="on";
    void SaveCleanMode(bool value){try{File.WriteAllText(cleanSetting,value?"on":"off");}catch{}}
    [STAThread] public static void Main(string[] args) {
        if(args.Contains("--self-test")){Environment.ExitCode=ItemOrdering.Test()&&MenuTheme.Test()&&CategoryPlacement.Test()&&AuraDialog.Test()&&Brand.Test()&&Localization.Test()?0:1;return;}
        using var mutex=new System.Threading.Mutex(true,"AuraDesktopPrototypeSingleInstance",out bool first);
        if(!first)return;
        if(args.Contains("--startup")){
            for(int attempt=0;attempt<30&&Native.Host()==IntPtr.Zero;attempt++)System.Threading.Thread.Sleep(500);
        }
        var app=new Aura(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.Startup+=(_,__)=>app.Start(args.Contains("--adopt-hidden-icons"));
        app.Exit+=(_,__)=>app.Cleanup();
        app.DispatcherUnhandledException+=(_,e)=>{File.AppendAllText(Path.Combine(Path.GetDirectoryName(app.state)!,"errors.log"),e.Exception.ToString()+Environment.NewLine); app.RestoreIcons();};
        app.Run();
    }
    void Start(bool adoptHidden) {
        Directory.CreateDirectory(Path.GetDirectoryName(state)!);
        Localization.Load();
        if(adoptHidden){var h=Native.IconView();if(h!=IntPtr.Zero&&!Native.IsWindowVisible(h))hiddenView=h;}
        try { groups=File.Exists(state)?JsonSerializer.Deserialize<List<Group>>(File.ReadAllText(state))??Defaults():Defaults(); }catch{groups=Defaults();}
        foreach(var g in groups)for(int i=0;i<g.Items.Count;i++){
            try{if(File.Exists(g.Items[i]))g.Items[i]=ShortcutLibrary.Import(g.Items[i]);}catch{}
        }
        foreach(var g in groups) {
            var w=new PanelWindow(this,g); windows.Add(w); w.Show(); Native.Lower(w);
        }
        initializing=false; Save();
        tray=new Forms.NotifyIcon{Icon=Brand.TrayIcon,Visible=true,Text="Aura Desktop"};
        var menu=MenuTheme.Tray();
        menu.Items.Add("Mostrar painéis",null,(_,__)=>Dispatcher.Invoke(ShowPanels));
        menu.Items.Add("Nova categoria",null,(_,__)=>Dispatcher.Invoke(()=>CreateCategory()));
        var autoStart=new Forms.ToolStripMenuItem("Iniciar com o Windows");
        autoStart.Click+=(_,__)=>Dispatcher.Invoke(()=>{
            try{StartupRegistration.SetEnabled(!StartupRegistration.Enabled());autoStart.Checked=StartupRegistration.Enabled();}
            catch(Exception e){AuraDialog.Notice(null,T("Não foi possível alterar a inicialização: ")+e.Message);}
        });
        menu.Opening+=(_,__)=>{try{autoStart.Checked=StartupRegistration.Enabled();}catch{autoStart.Checked=false;}};
        menu.Items.Add(autoStart);
        menu.Items.Add("Alternar ícones originais",null,(_,__)=>Dispatcher.Invoke(ToggleIcons));
        menu.Items.Add("Repor posições padrão",null,(_,__)=>Dispatcher.Invoke(ResetPositions));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Encerrar Aura e restaurar ícones",null,(_,__)=>Dispatcher.Invoke(()=>Shutdown()));
        // Keep the language names recognizable in either language.
        foreach(Forms.ToolStripItem item in menu.Items)
            if(item is Forms.ToolStripMenuItem) item.Tag=item.Text;
        menu.Items.Add(new Forms.ToolStripSeparator());
        var english=new Forms.ToolStripMenuItem("Language: English");
        var portuguese=new Forms.ToolStripMenuItem("Idioma: Português (Brasil)");
        void RefreshLanguage(){
            foreach(Forms.ToolStripItem item in menu.Items)
                if(item.Tag is string label) item.Text=T(label);
            english.Checked=Localization.Language=="en";
            portuguese.Checked=Localization.Language=="pt-BR";
        }
        void ChooseLanguage(string language){
            try{Localization.Select(language);RefreshLanguage();}
            catch(Exception e){AuraDialog.Notice(null,T("Não foi possível salvar o idioma: ")+e.Message);}
        }
        english.Click+=(_,__)=>Dispatcher.Invoke(()=>ChooseLanguage("en"));
        portuguese.Click+=(_,__)=>Dispatcher.Invoke(()=>ChooseLanguage("pt-BR"));
        menu.Items.Add(english);menu.Items.Add(portuguese);
        menu.Opening+=(_,__)=>RefreshLanguage();
        RefreshLanguage();
        tray.ContextMenuStrip=menu;
        tray.DoubleClick+=(_,__)=>Dispatcher.Invoke(ShowPanels);
        if(CleanMode()&&hiddenView==IntPtr.Zero){
            var h=Native.IconView();if(h!=IntPtr.Zero&&Native.IsWindowVisible(h)){hiddenView=h;Native.ShowWindow(h,0);}
        }
    }
    List<Group> Defaults(){
        var area=SystemParameters.WorkArea;
        return new(){new Group{Title=T("Área de trabalho"),X=area.Left+24,Y=area.Top+24,Width=330,Height=225}};
    }
    public void Save(){
        if(initializing)return;
        try{Persist();}catch{}
    }
    void Persist(){
        var temp=state+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(groups,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,state,true);
    }
    public void RemoveCategory(PanelWindow w){
        if(w.Data.Items.Count!=0){AuraDialog.Notice(w,T("Mova os atalhos para outra categoria antes de remover este painel. Nenhum arquivo será apagado."),T("Categoria não vazia"));return;}
        if(!AuraDialog.Confirm(w,T("Remover categoria"),string.Format(T("Remover a categoria vazia '{0}'? Nenhum arquivo será apagado."),w.Data.Title)))return;
        if(w.Data.Items.Count!=0)return;
        int index=groups.IndexOf(w.Data);if(index<0)return;
        groups.RemoveAt(index);
        try{Persist();}catch(Exception e){groups.Insert(index,w.Data);AuraDialog.Notice(w,T("Não foi possível salvar: ")+e.Message);return;}
        windows.Remove(w);w.Close();
    }
    public void CreateCategory(PanelWindow? origin=null){
        var screen=origin!=null?Forms.Screen.FromHandle(new WindowInteropHelper(origin).Handle):Forms.Screen.FromPoint(Forms.Cursor.Position);
        var reference=origin??windows.FirstOrDefault(w=>Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).DeviceName==screen.DeviceName);
        var work=screen.WorkingArea;
        Rect area;
        if(reference!=null){
            var px=reference.PointToScreen(new Point(0,0));
            var dpi=VisualTreeHelper.GetDpi(reference);
            area=new Rect(reference.Left+(work.Left-px.X)/dpi.DpiScaleX,reference.Top+(work.Top-px.Y)/dpi.DpiScaleY,work.Width/dpi.DpiScaleX,work.Height/dpi.DpiScaleY);
        }else{
            var primary=Forms.Screen.PrimaryScreen!;
            double sx=primary.Bounds.Width/SystemParameters.PrimaryScreenWidth,sy=primary.Bounds.Height/SystemParameters.PrimaryScreenHeight;
            area=new Rect(work.Left/sx,work.Top/sy,work.Width/sx,work.Height/sy);
        }
        var occupied=windows.Where(w=>Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).DeviceName==screen.DeviceName).Select(w=>new Rect(w.Left,w.Top,w.Width,w.Height)).ToList();
        Rect? anchor=origin!=null?new Rect(origin.Left,origin.Top,origin.Width,origin.Height):null;
        var position=CategoryPlacement.Find(area,anchor,occupied);
        string title=T("Nova categoria");int n=2;
        while(groups.Any(g=>g.Title.Equals(title,StringComparison.OrdinalIgnoreCase)))title=T("Nova categoria")+" "+n++;
        var g=new Group{Title=title,X=position.X,Y=position.Y,Width=330,Height=225};
        groups.Add(g);
        try{Persist();}catch(Exception e){groups.Remove(g);AuraDialog.Notice(origin,T("Não foi possível salvar: ")+e.Message);return;}
        var w=new PanelWindow(this,g);windows.Add(w);w.Show();Native.Lower(w);
    }
    public void ShowPanels(){foreach(var w in windows){if(!w.IsVisible)w.Show();w.Topmost=true;w.Topmost=false;}}
    void ResetPositions(){
        var a=SystemParameters.WorkArea;
        int rows=Math.Max(1,(int)(a.Height-48)/308);
        foreach(var w in windows){
            int i=windows.IndexOf(w);
            w.Left=Math.Min(a.Right-354,a.Left+24+(i/rows)*346);
            w.Top=a.Top+24+(i%rows)*308;
            w.Width=330;if(!w.Data.Collapsed)w.Height=292;w.Sync();
        }
        Save();
    }
    public void ToggleIcons(){
        if(hiddenView!=IntPtr.Zero){RestoreIcons();SaveCleanMode(false);return;}
        var h=Native.IconView();
        if(h!=IntPtr.Zero&&Native.IsWindowVisible(h)){hiddenView=h;Native.ShowWindow(h,0);SaveCleanMode(true);}
        else AuraDialog.Notice(null,T("Os ícones já estão ocultos ou o Explorer não foi localizado. Nenhum ajuste permanente foi feito."));
    }
    void RestoreIcons(){if(hiddenView!=IntPtr.Zero&&Native.IsWindow(hiddenView))Native.ShowWindow(hiddenView,5);hiddenView=IntPtr.Zero;}
    void Cleanup(){RestoreIcons();Save();if(tray!=null){tray.Visible=false;tray.Dispose();}}
    public void MoveItems(IEnumerable<string> paths,Group target,string? anchor=null,bool after=false){
        string[] ps;
        try{ps=paths.Where(p=>File.Exists(p)||Directory.Exists(p)).Select(ShortcutLibrary.Import).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
        catch(Exception e){AuraDialog.Notice(windows.FirstOrDefault(w=>w.Data==target),T("Não foi possível importar o atalho: ")+e.Message);return;}
        if(ps.Length==0||!ItemOrdering.Move(groups,target,ps,anchor,after))return;
        foreach(var w in windows)w.Refresh();
        Save();
    }
}
public static class CategoryPlacement {
    public static Point Find(Rect area,Rect? anchor,List<Rect> occupied){
        const double width=330,height=225,gap=12;
        var candidates=new List<Point>();
        if(anchor is Rect a){
            candidates.Add(new Point(a.Right+gap,a.Top));
            candidates.Add(new Point(a.Left,a.Bottom+gap));
            candidates.Add(new Point(a.Left-width-gap,a.Top));
            candidates.Add(new Point(a.Left,a.Top-height-gap));
        }else candidates.Add(new Point(area.Left+(area.Width-width)/2,area.Top+(area.Height-height)/2));
        for(double y=area.Top+gap;y<=area.Bottom-height;y+=height+gap)
            for(double x=area.Left+gap;x<=area.Right-width;x+=width+gap)candidates.Add(new Point(x,y));
        candidates.Add(new Point(area.Left,area.Top));
        Point best=default;double bestOverlap=double.MaxValue;
        foreach(var p in candidates){
            var pt=new Point(Math.Clamp(p.X,area.Left,Math.Max(area.Left,area.Right-width)),Math.Clamp(p.Y,area.Top,Math.Max(area.Top,area.Bottom-height)));
            var rect=new Rect(pt.X,pt.Y,width,height);
            double overlap=0;
            foreach(var other in occupied){var intersection=Rect.Intersect(rect,other);if(!intersection.IsEmpty)overlap+=intersection.Width*intersection.Height;}
            if(overlap<bestOverlap){best=pt;bestOverlap=overlap;if(overlap==0)return best;}
        }
        return best;
    }
    public static bool Test(){
        var area=new Rect(-1920,0,1920,1040);
        var anchor=new Rect(-1890,50,330,250);
        var occupied=new List<Rect>{anchor,new Rect(-1890,320,330,250),new Rect(-1890,590,330,250)};
        var p=Find(area,anchor,occupied);
        if(p.X!=anchor.Right+12||p.Y!=anchor.Top||p.X>=0)return false;
        occupied.Add(new Rect(p.X,p.Y,330,225));
        var next=Find(area,anchor,occupied);
        var nextRect=new Rect(next.X,next.Y,330,225);
        if(!area.Contains(nextRect)||occupied.Any(r=>r.IntersectsWith(nextRect)))return false;
        var tray=Find(new Rect(0,0,1920,1040),null,new List<Rect>());
        return tray.X==795&&tray.Y==407.5;
    }
}
public static class ItemOrdering {
    public static bool Move(List<Group> groups,Group target,string[] paths,string? anchor,bool after){
        if(anchor!=null&&paths.Contains(anchor,StringComparer.OrdinalIgnoreCase))return false;
        if(anchor!=null&&paths.Length==1){
            var source=groups.FirstOrDefault(g=>g.Items.Contains(paths[0],StringComparer.OrdinalIgnoreCase));
            int targetIndex=target.Items.FindIndex(p=>p.Equals(anchor,StringComparison.OrdinalIgnoreCase));
            if(source!=null&&targetIndex>=0){
                int sourceIndex=source.Items.FindIndex(p=>p.Equals(paths[0],StringComparison.OrdinalIgnoreCase));
                var original=target.Items[targetIndex];
                target.Items[targetIndex]=source.Items[sourceIndex];
                source.Items[sourceIndex]=original;
                return true;
            }
        }
        foreach(var g in groups)g.Items.RemoveAll(p=>paths.Contains(p,StringComparer.OrdinalIgnoreCase));
        int index=anchor==null?-1:target.Items.FindIndex(p=>p.Equals(anchor,StringComparison.OrdinalIgnoreCase));
        target.Items.InsertRange(index<0?target.Items.Count:index+(after?1:0),paths);
        return true;
    }
    public static bool Test(){
        var a=new Group{Items=new(){"Editor","Browser","Notes","Editor shortcut","Browser shortcut"}};
        var b=new Group{Items=new(){"Other","Tools"}};
        var gs=new List<Group>{a,b};
        Move(gs,a,new[]{"Editor shortcut"},"Browser",true);
        if(!a.Items.SequenceEqual(new[]{"Editor","Editor shortcut","Notes","Browser","Browser shortcut"}))return false;
        Move(gs,a,new[]{"Browser"},"Notes",false);
        if(!a.Items.SequenceEqual(new[]{"Editor","Editor shortcut","Browser","Notes","Browser shortcut"}))return false;
        Move(gs,b,new[]{"Browser"},"Other",false);
        if(!b.Items.SequenceEqual(new[]{"Browser","Tools"})||!a.Items.SequenceEqual(new[]{"Editor","Editor shortcut","Other","Notes","Browser shortcut"}))return false;
        if(Move(gs,b,new[]{"Browser"},"Browser",false))return false;
        Move(gs,a,new[]{"Browser"},null,false);
        if(!b.Items.SequenceEqual(new[]{"Tools"})||a.Items.Last()!="Browser")return false;
        Move(gs,b,new[]{"New"},"Tools",false);
        if(!b.Items.SequenceEqual(new[]{"New","Tools"}))return false;
        Move(gs,a,new[]{"New","Tools"},null,false);
        return b.Items.Count==0&&a.Items.TakeLast(2).SequenceEqual(new[]{"New","Tools"})&&a.Items.Distinct().Count()==a.Items.Count;
    }
}
public sealed class PanelWindow:Window {
    readonly Aura app;
    public Group Data{get;}
    readonly WrapPanel items=new(){Margin=new Thickness(5,2,5,2),Background=Brushes.Transparent};
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    readonly Grid body=new();
    readonly Button fold;
    readonly TextBlock titleLabel;
    bool ready;
    static SolidColorBrush B(byte a,byte r,byte g,byte b)=>new(Color.FromArgb(a,r,g,b));
    static readonly Brush text=B(255,236,234,242),muted=B(255,164,164,181);
    public PanelWindow(Aura app,Group g){
        this.app=app;Data=g;
        Title="Aura • "+g.Title; Icon=Brand.WindowIcon;
        Width=g.Width;Height=g.Collapsed?53:g.Height;Left=g.X;Top=g.Y;
        MinWidth=190;MinHeight=53;WindowStartupLocation=WindowStartupLocation.Manual;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false;ShowActivated=false;Topmost=false;
        SourceInitialized+=(_,__)=>Native.ExcludeFromSwitcher(this);
        Loaded+=(_,__)=>Native.ExcludeFromSwitcher(this);
        var frame=new Border{CornerRadius=new CornerRadius(15),BorderThickness=new Thickness(1),BorderBrush=B(75,220,214,239),Background=B(170,22,21,32),Padding=new Thickness(8)};
        Content=frame;
        body.RowDefinitions.Add(new(){Height=new GridLength(36)});
        body.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        body.RowDefinitions.Add(new(){Height=new GridLength(12)});
        frame.Child=body;
        var head=new DockPanel{LastChildFill=true,Margin=new Thickness(6,0,3,0)};
        var menu=MenuTheme.Create();
        menu.Items.Add(MenuTheme.Item("Renomear categoria","\uE70F",RenameCategory));
        menu.Items.Add(MenuTheme.Item("Nova categoria","\uE710",()=>app.CreateCategory(this)));
        menu.Items.Add(MenuTheme.Item("Remover categoria","\uE74D",()=>app.RemoveCategory(this),true));
        menu.Items.Add(new Separator());
        menu.Items.Add(MenuTheme.Item("Alternar ícones originais","\uE7B3",app.ToggleIcons));
        menu.Items.Add(MenuTheme.Item("Fechar Aura e restaurar ícones","\uE8BB",()=>app.Shutdown()));
        var more=HeaderButton("···");more.Click+=(_,__)=>{menu.PlacementTarget=more;menu.IsOpen=true;};DockPanel.SetDock(more,Dock.Right);head.Children.Add(more);
        fold=HeaderButton(g.Collapsed?"+":"−");fold.Click+=(_,__)=>Toggle();DockPanel.SetDock(fold,Dock.Right);head.Children.Add(fold);
        titleLabel=new TextBlock{Text=g.Title,FontFamily=new FontFamily("Segoe UI"),FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=text,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.SizeAll,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=g.Title};
        titleLabel.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2){Toggle();return;}try{DragMove();Sync();}catch{}};
        titleLabel.ContextMenu=menu;
        head.Children.Add(titleLabel);body.Children.Add(head);
        scroll.Resources[typeof(ScrollBar)]=SlimScrollbar();
        scroll.Content=items;Grid.SetRow(scroll,1);body.Children.Add(scroll);
        var grip=new TextBlock{Text="◢",Foreground=muted,FontSize=11,Cursor=Cursors.SizeNWSE,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,0,5,0)};
        Grid.SetRow(grip,2);body.Children.Add(grip);
        Point start=default;double ow=0,oh=0;
        grip.MouseLeftButtonDown+=(_,e)=>{if(Data.Collapsed)return;start=PointToScreen(e.GetPosition(this));ow=Width;oh=Height;grip.CaptureMouse();e.Handled=true;};
        grip.MouseMove+=(_,e)=>{if(!grip.IsMouseCaptured)return;var p=PointToScreen(e.GetPosition(this));var scale=VisualTreeHelper.GetDpi(this);Width=Math.Max(190,ow+(p.X-start.X)/scale.DpiScaleX);Height=Math.Max(120,oh+(p.Y-start.Y)/scale.DpiScaleY);};
        grip.MouseLeftButtonUp+=(_,__)=>{if(grip.IsMouseCaptured){grip.ReleaseMouseCapture();Sync();}};
        AllowDrop=true;
        DragOver+=(_,e)=>{e.Effects=DropPaths(e).Length>0?DragDropEffects.Copy:DragDropEffects.None;AutoScroll(e);e.Handled=true;};
        Drop+=(_,e)=>{app.MoveItems(DropPaths(e),Data);e.Handled=true;};
        LocationChanged+=(_,__)=>{if(ready)Sync();};
        Deactivated+=(_,__)=>Native.Lower(this);
        Loaded+=(_,__)=>{ready=true;Refresh();};
        scroll.Visibility=g.Collapsed?Visibility.Collapsed:Visibility.Visible;
        Refresh();
    }
    void RenameCategory(){
        var name=AuraDialog.Rename(this,Data.Title);
        if(name!=null){Data.Title=name;titleLabel.Text=name;titleLabel.ToolTip=name;Title="Aura • "+name;app.Save();}
    }
    const string DragFormat="AuraDesktop.Item.v2";
    static string[] DropPaths(DragEventArgs e){
        if(e.Data.GetDataPresent(DragFormat)&&e.Data.GetData(DragFormat) is string p)return new[]{p};
        if(e.Data.GetDataPresent(DataFormats.FileDrop)&&e.Data.GetData(DataFormats.FileDrop) is string[] ps)return ps;
        return Array.Empty<string>();
    }
    DateTime lastScroll=DateTime.MinValue;
    void AutoScroll(DragEventArgs e){
        if(scroll.ScrollableHeight<=0||(DateTime.UtcNow-lastScroll).TotalMilliseconds<45)return;
        var p=e.GetPosition(scroll);
        if(p.Y>=0&&p.Y<23){scroll.ScrollToVerticalOffset(scroll.VerticalOffset-12);lastScroll=DateTime.UtcNow;}
        else if(p.Y<=scroll.ActualHeight&&p.Y>scroll.ActualHeight-23){scroll.ScrollToVerticalOffset(scroll.VerticalOffset+12);lastScroll=DateTime.UtcNow;}
    }
    static Style SlimScrollbar(){
        return (Style)XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type ScrollBar}">
 <Setter Property="Width" Value="7"/>
 <Setter Property="MinWidth" Value="0"/>
 <Setter Property="Template"><Setter.Value>
  <ControlTemplate TargetType="{x:Type ScrollBar}">
   <Grid Background="Transparent" Margin="0,2,1,2">
    <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="{TemplateBinding Orientation}">
     <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand" Focusable="False" Opacity="0"/></Track.DecreaseRepeatButton>
     <Track.Thumb>
      <Thumb MinHeight="24" Background="#58FFFFFF">
       <Thumb.Template><ControlTemplate TargetType="{x:Type Thumb}">
        <Border x:Name="Pill" CornerRadius="3" Background="{TemplateBinding Background}" Margin="1,0,0,0"/>
        <ControlTemplate.Triggers>
         <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Pill" Property="Background" Value="#ACFFFFFF"/></Trigger>
         <Trigger Property="IsDragging" Value="True"><Setter TargetName="Pill" Property="Background" Value="#D0FFFFFF"/></Trigger>
        </ControlTemplate.Triggers>
       </ControlTemplate></Thumb.Template>
      </Thumb>
     </Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand" Focusable="False" Opacity="0"/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>
  </ControlTemplate>
 </Setter.Value></Setter>
</Style>
""");
    }
    Button HeaderButton(string s){
        var b=new Button{Content=s,Width=25,Height=26,Margin=new Thickness(2),Foreground=muted,Background=Brushes.Transparent,BorderThickness=new Thickness(0),FontSize=16,Cursor=Cursors.Hand};
        var f=new FrameworkElementFactory(typeof(Border));f.SetValue(Border.BackgroundProperty,Brushes.Transparent);
        var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);c.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);f.AppendChild(c);b.Template=new ControlTemplate(typeof(Button)){VisualTree=f};
        return b;
    }
    public void Sync(){Data.X=Left;Data.Y=Top;Data.Width=Width;if(!Data.Collapsed)Data.Height=Height;app.Save();}
    void Toggle(){Data.Collapsed=!Data.Collapsed;if(Data.Collapsed){Data.Height=Height;Height=53;scroll.Visibility=Visibility.Collapsed;fold.Content="+";}else{Height=Math.Max(120,Data.Height);scroll.Visibility=Visibility.Visible;fold.Content="−";}Sync();}
    public void Refresh(){
        items.Children.Clear();
        foreach(var path in Data.Items.ToArray()){
            var label=Path.GetFileNameWithoutExtension(path).Trim('[',']');
            var tile=new Border{Width=88,Height=69,CornerRadius=new CornerRadius(9),Background=Brushes.Transparent,Margin=new Thickness(2),Cursor=Cursors.Hand,ToolTip=label,AllowDrop=true};
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            ImageSource? icon=null;try{icon=Native.Icon(path);}catch{}
            if(icon!=null)stack.Children.Add(new Image{Source=icon,Width=31,Height=31,Margin=new Thickness(0,0,0,5)});
            else stack.Children.Add(new TextBlock{Text="◇",FontSize=25,Foreground=muted,TextAlignment=TextAlignment.Center});
            stack.Children.Add(new TextBlock{Text=label,Foreground=text,FontSize=10.5,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,MaxWidth=86,MaxHeight=30});
            var visual=new Grid();visual.Children.Add(stack);
            var marker=new Border{CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1.5),BorderBrush=B(235,255,222,190),Background=B(22,255,222,190),Visibility=Visibility.Collapsed,IsHitTestVisible=false};
            visual.Children.Add(marker);
            var swapIcon=new TextBlock{Text="↔",FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=B(255,255,222,190),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,1,5,0),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
            visual.Children.Add(swapIcon);tile.Child=visual;
            void Clear(){marker.Visibility=Visibility.Collapsed;swapIcon.Visibility=Visibility.Collapsed;tile.Background=tile.IsMouseOver?B(35,228,220,248):Brushes.Transparent;}
            tile.MouseEnter+=(_,__)=>tile.Background=B(35,228,220,248);
            tile.MouseLeave+=(_,__)=>{if(marker.Visibility!=Visibility.Visible)tile.Background=Brushes.Transparent;};
            tile.DragOver+=(_,e)=>{
                var ps=DropPaths(e);
                if(ps.Length==0||ps.Contains(path,StringComparer.OrdinalIgnoreCase)){Clear();e.Effects=DragDropEffects.None;e.Handled=true;return;}
                marker.Visibility=Visibility.Visible;swapIcon.Visibility=e.Data.GetDataPresent(DragFormat)?Visibility.Visible:Visibility.Collapsed;tile.Background=B(48,228,220,248);
                AutoScroll(e);e.Effects=DragDropEffects.Copy;e.Handled=true;
            };
            tile.DragLeave+=(_,__)=>Clear();
            tile.Drop+=(_,e)=>{var ps=DropPaths(e);Clear();app.MoveItems(ps,Data,path,false);e.Handled=true;};
            Point dragStart=default;bool pressed=false;
            tile.PreviewMouseLeftButtonDown+=(_,e)=>{
                if(e.ClickCount==2){pressed=false;if(tile.IsMouseCaptured)tile.ReleaseMouseCapture();Open(path);e.Handled=true;return;}
                pressed=true;dragStart=e.GetPosition(tile);tile.CaptureMouse();
            };
            tile.PreviewMouseLeftButtonUp+=(_,__)=>{pressed=false;if(tile.IsMouseCaptured)tile.ReleaseMouseCapture();};
            tile.LostMouseCapture+=(_,__)=>pressed=false;
            tile.PreviewMouseMove+=(_,e)=>{
                if(!pressed||e.LeftButton!=MouseButtonState.Pressed)return;
                var p=e.GetPosition(tile);
                if(Math.Abs(p.X-dragStart.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(p.Y-dragStart.Y)<SystemParameters.MinimumVerticalDragDistance)return;
                pressed=false;tile.ReleaseMouseCapture();tile.Opacity=.55;
                try{DragDrop.DoDragDrop(tile,new DataObject(DragFormat,path),DragDropEffects.Copy);}
                finally{tile.Opacity=1;Clear();}
            };
            var context=MenuTheme.Create();context.Items.Add(MenuTheme.Item("Abrir","\uE8A7",()=>Open(path)));
            context.Items.Add(new Separator());
            context.Items.Add(MenuTheme.Item("Remover do painel (não apaga arquivo)","\uE74D",()=>{Data.Items.Remove(path);Refresh();app.Save();},true));tile.ContextMenu=context;
            items.Children.Add(tile);
        }
    }
    static void Open(string path){
        if(!File.Exists(path)&&!Directory.Exists(path)){AuraDialog.Notice(null,T("O arquivo original não foi encontrado. Se ele foi excluído, restaure-o da lixeira e adicione-o novamente ao Aura."),T("Arquivo não encontrado"));return;}
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Directory.Exists(path)?path:Path.GetDirectoryName(path)!});}catch(Exception e){AuraDialog.Notice(null,e.Message);}
    }
}
