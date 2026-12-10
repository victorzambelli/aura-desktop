using System;
using static AuraDesktop.Localization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;

namespace AuraDesktop;
public static class AuraDialog {
    static Brush B(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    static readonly Brush Text=B("#EBE8F1"), Muted=B("#B2ABC1"), Surface=B("#FF201E27"), Line=B("#FF524D5D");
    static readonly ControlTemplate ButtonTemplate=(ControlTemplate)XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type Button}">
 <Border x:Name="Fill" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="7" Padding="{TemplateBinding Padding}">
  <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
 </Border>
 <ControlTemplate.Triggers>
  <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Fill" Property="Opacity" Value="0.81"/></Trigger>
  <Trigger Property="IsPressed" Value="True"><Setter TargetName="Fill" Property="Opacity" Value="0.65"/></Trigger>
  <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Fill" Property="BorderBrush" Value="#FFD4C7E8"/><Setter TargetName="Fill" Property="BorderThickness" Value="1"/></Trigger>
  <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Fill" Property="Opacity" Value="0.35"/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>
""");
    static Button Button(string label,bool primary=false,bool danger=false){
        return new Button{Content=label,Template=ButtonTemplate,Background=B(danger?"#A94252":primary?"#544861":"#34303F"),Foreground=Text,BorderBrush=Line,BorderThickness=new Thickness(1),MinWidth=90,MinHeight=35,Padding=new Thickness(13,7,13,7),Margin=new Thickness(8,0,0,0),Cursor=Cursors.Hand,FontSize=12};
    }
    static (Window window,StackPanel body,StackPanel actions) Frame(Window? owner,string heading,string? message){
        var win=new Window{Icon=Brand.WindowIcon,Title=heading,Width=390,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,WindowStartupLocation=owner!=null?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen,FontFamily=new FontFamily("Segoe UI"),Foreground=Text,Topmost=true};
        if(owner!=null&&owner.IsLoaded&&owner.IsVisible)win.Owner=owner;
        else win.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        win.SourceInitialized+=(_,__)=>Native.ExcludeFromSwitcher(win);
        var border=new Border{CornerRadius=new CornerRadius(13),Background=Surface,BorderBrush=Line,BorderThickness=new Thickness(1),Padding=new Thickness(18)};
        var layout=new StackPanel();border.Child=layout;win.Content=border;
        var header=new DockPanel{Margin=new Thickness(0,0,0,15)};
        var close=Button("×");close.MinWidth=30;close.Width=30;close.MinHeight=28;close.Padding=new Thickness(0);close.Margin=new Thickness(0);close.Background=Brushes.Transparent;close.BorderThickness=new Thickness(0);
        close.Click+=(_,__)=>win.DialogResult=false;
        DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
        var title=new TextBlock{Text=heading,FontSize=16,FontWeight=FontWeights.SemiBold,Foreground=Text,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
        title.MouseLeftButtonDown+=(_,e)=>{if(e.ButtonState==MouseButtonState.Pressed){try{win.DragMove();}catch(InvalidOperationException){}}};
        header.Children.Add(title);layout.Children.Add(header);
        var body=new StackPanel();
        if(!string.IsNullOrWhiteSpace(message)){
            var msg=new TextBlock{Text=message,FontSize=13,Foreground=Muted,TextWrapping=TextWrapping.Wrap,LineHeight=20,MaxHeight=260};
            body.Children.Add(new ScrollViewer{Content=msg,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=260});
        }
        layout.Children.Add(body);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
        layout.Children.Add(actions);
        win.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;win.DialogResult=false;}};
        return(win,body,actions);
    }
    public static bool Confirm(Window? owner,string title,string message,string confirm="Remover"){
        var (win,_,actions)=Frame(owner,title,message);
        var cancel=Button(T("Cancelar"));cancel.IsCancel=true;cancel.IsDefault=true;cancel.Click+=(_,__)=>win.DialogResult=false;
        var yes=Button(T(confirm),true,true);yes.Click+=(_,__)=>win.DialogResult=true;
        actions.Children.Add(cancel);actions.Children.Add(yes);
        win.Loaded+=(_,__)=>cancel.Focus();
        return win.ShowDialog()==true;
    }
    public static void Notice(Window? owner,string message,string title="Aura Desktop"){
        var (win,_,actions)=Frame(owner,title,message);
        var ok=Button(T("Entendi"),true);ok.IsDefault=true;ok.Click+=(_,__)=>win.DialogResult=true;actions.Children.Add(ok);
        win.Loaded+=(_,__)=>ok.Focus();win.ShowDialog();
    }
    public static string? Rename(Window owner,string value){
        var (win,body,actions)=Frame(owner,T("Renomear categoria"),T("Escolha um nome para o painel."));
        var field=new TextBox{Text=value,MaxLength=80,FontSize=14,Foreground=Text,Background=B("#302D39"),BorderBrush=Line,BorderThickness=new Thickness(1),CaretBrush=Text,Padding=new Thickness(9),Margin=new Thickness(0,12,0,0)};
        body.Children.Add(field);
        var cancel=Button(T("Cancelar"));cancel.IsCancel=true;cancel.Click+=(_,__)=>win.DialogResult=false;
        var save=Button(T("Salvar"),true);save.IsDefault=true;save.IsEnabled=!string.IsNullOrWhiteSpace(field.Text);
        field.TextChanged+=(_,__)=>save.IsEnabled=!string.IsNullOrWhiteSpace(field.Text);
        save.Click+=(_,__)=>{if(!string.IsNullOrWhiteSpace(field.Text))win.DialogResult=true;};
        actions.Children.Add(cancel);actions.Children.Add(save);
        win.Loaded+=(_,__)=>{field.Focus();field.SelectAll();};
        return win.ShowDialog()==true?field.Text.Trim():null;
    }
    public static bool Test(){
        var (win,body,actions)=Frame(null,"Teste","Mensagem");
        var b=Button(T("Cancelar"));actions.Children.Add(b);
        b.ApplyTemplate();
        bool result=win.WindowStyle==WindowStyle.None&&win.AllowsTransparency&&win.Content is Border frame&&frame.CornerRadius.TopLeft==13&&b.Template.FindName("Fill",b) is Border fill&&fill.CornerRadius.TopLeft==7&&body.Children.Count==1;
        win.Close();return result;
    }
}
