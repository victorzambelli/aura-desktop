using System;
using static AuraDesktop.Localization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
using Drawing2D=System.Drawing.Drawing2D;

namespace AuraDesktop;
public static class MenuTheme {
    static readonly Brush TextBrush=new SolidColorBrush(Color.FromRgb(235,232,241));
    static readonly Brush IconBrush=new SolidColorBrush(Color.FromRgb(178,171,193));
    static readonly Brush DangerBrush=new SolidColorBrush(Color.FromRgb(242,161,163));
    static readonly Style ContextStyle=(Style)XamlReader.Parse("""
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type ContextMenu}">
 <Setter Property="OverridesDefaultStyle" Value="True"/>
 <Setter Property="Background" Value="#F5201E27"/>
 <Setter Property="Foreground" Value="#EBE8F1"/>
 <Setter Property="BorderBrush" Value="#FF524D5D"/>
 <Setter Property="FontFamily" Value="Segoe UI"/>
 <Setter Property="FontSize" Value="12"/>
 <Setter Property="MinWidth" Value="238"/>
 <Setter Property="Padding" Value="6"/>
 <Setter Property="HasDropShadow" Value="False"/>
 <Setter Property="Template"><Setter.Value>
  <ControlTemplate TargetType="{x:Type ContextMenu}">
   <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" CornerRadius="10" Padding="{TemplateBinding Padding}" SnapsToDevicePixels="True">
    <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" CanContentScroll="True">
     <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle" SnapsToDevicePixels="True"/>
    </ScrollViewer>
   </Border>
  </ControlTemplate>
 </Setter.Value></Setter>
 <Style.Resources>
  <Style TargetType="{x:Type MenuItem}">
   <Setter Property="OverridesDefaultStyle" Value="True"/>
   <Setter Property="Background" Value="Transparent"/>
   <Setter Property="Foreground" Value="#EBE8F1"/>
   <Setter Property="FontSize" Value="12"/>
   <Setter Property="Padding" Value="9,7"/>
   <Setter Property="MinHeight" Value="33"/>
   <Setter Property="Cursor" Value="Hand"/>
   <Setter Property="Template"><Setter.Value>
    <ControlTemplate TargetType="{x:Type MenuItem}">
     <Border x:Name="Tile" Background="{TemplateBinding Background}" CornerRadius="6" Padding="{TemplateBinding Padding}" Margin="0,1">
      <Grid>
       <Grid.ColumnDefinitions><ColumnDefinition Width="24"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
       <ContentPresenter ContentSource="Icon" VerticalAlignment="Center" HorizontalAlignment="Left"/>
       <ContentPresenter Grid.Column="1" ContentSource="Header" RecognizesAccessKey="True" VerticalAlignment="Center"/>
      </Grid>
     </Border>
     <ControlTemplate.Triggers>
      <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Tile" Property="Background" Value="#FF3C3748"/></Trigger>
      <Trigger Property="IsEnabled" Value="False"><Setter Property="Foreground" Value="#FF797483"/><Setter TargetName="Tile" Property="Opacity" Value="0.65"/></Trigger>
     </ControlTemplate.Triggers>
    </ControlTemplate>
   </Setter.Value></Setter>
  </Style>
  <Style TargetType="{x:Type Separator}">
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="{x:Type Separator}"><Border Background="#FF45404F" Height="1" Margin="8,5"/></ControlTemplate></Setter.Value></Setter>
  </Style>
 </Style.Resources>
</Style>
""");
    public static void RefreshLabels(ContextMenu menu){
        foreach(var element in menu.Items)
            if(element is MenuItem item&&item.Tag is string label)item.Header=T(label);
    }
    public static ContextMenu Create(){
        var menu=new ContextMenu{Style=ContextStyle};
        menu.Opened+=(_,__)=>RefreshLabels(menu);
        return menu;
    }
    public static MenuItem Item(string label,string glyph,Action action,bool danger=false){
        var m=new MenuItem{Style=(Style)ContextStyle.Resources[typeof(MenuItem)],Header=T(label),Tag=label,Foreground=danger?DangerBrush:TextBrush,Icon=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=14,Foreground=danger?DangerBrush:IconBrush,VerticalAlignment=VerticalAlignment.Center}};
        m.Click+=(_,__)=>action();
        return m;
    }
    public static Forms.ContextMenuStrip Tray(){
        var m=new Forms.ContextMenuStrip{
            Renderer=new TrayRenderer(),BackColor=Drawing.Color.FromArgb(32,30,39),ForeColor=Drawing.Color.FromArgb(235,232,241),
            Font=new Drawing.Font("Segoe UI",9f),Padding=new Forms.Padding(6),ShowImageMargin=false,ShowCheckMargin=true
        };
        void Apply(){
            foreach(Forms.ToolStripItem item in m.Items){
                item.ForeColor=Drawing.Color.FromArgb(235,232,241);
                if(item is Forms.ToolStripMenuItem){item.Padding=new Forms.Padding(8,5,12,5);}
                if((item.Tag as string)?.StartsWith("Encerrar",StringComparison.Ordinal)==true)item.ForeColor=Drawing.Color.FromArgb(242,161,163);
            }
        }
        m.Opening+=(_,__)=>Apply();
        return m;
    }
    sealed class TrayColors:Forms.ProfessionalColorTable{
        static Drawing.Color Bg=>Drawing.Color.FromArgb(32,30,39);
        static Drawing.Color Hover=>Drawing.Color.FromArgb(60,55,72);
        public override Drawing.Color ToolStripDropDownBackground=>Bg;
        public override Drawing.Color ImageMarginGradientBegin=>Bg;
        public override Drawing.Color ImageMarginGradientMiddle=>Bg;
        public override Drawing.Color ImageMarginGradientEnd=>Bg;
        public override Drawing.Color MenuBorder=>Drawing.Color.FromArgb(82,77,93);
        public override Drawing.Color MenuItemBorder=>Hover;
        public override Drawing.Color MenuItemSelected=>Hover;
        public override Drawing.Color MenuItemSelectedGradientBegin=>Hover;
        public override Drawing.Color MenuItemSelectedGradientEnd=>Hover;
        public override Drawing.Color SeparatorDark=>Drawing.Color.FromArgb(69,64,79);
        public override Drawing.Color SeparatorLight=>Bg;
        public override Drawing.Color CheckBackground=>Hover;
        public override Drawing.Color CheckSelectedBackground=>Hover;
        public override Drawing.Color CheckPressedBackground=>Hover;
    }
    sealed class TrayRenderer:Forms.ToolStripProfessionalRenderer{
        public TrayRenderer():base(new TrayColors()){RoundedEdges=false;}
        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e){
            if(!e.Item.Selected||!e.Item.Enabled)return;
            var r=new Drawing.Rectangle(1,1,Math.Max(1,e.Item.Width-2),Math.Max(1,e.Item.Height-2));
            using var path=new Drawing2D.GraphicsPath();
            const int d=10;
            if(r.Width<d||r.Height<d){base.OnRenderMenuItemBackground(e);return;}
            path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
            path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();
            using var brush=new Drawing.SolidBrush(Drawing.Color.FromArgb(60,55,72));
            var old=e.Graphics.SmoothingMode;e.Graphics.SmoothingMode=Drawing2D.SmoothingMode.AntiAlias;e.Graphics.FillPath(brush,path);e.Graphics.SmoothingMode=old;
        }
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.ForeColor;base.OnRenderItemText(e);}
        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e){
            using var pen=new Drawing.Pen(Drawing.Color.FromArgb(203,189,231),2);
            var r=e.ImageRectangle;
            e.Graphics.DrawLines(pen,new[]{new Drawing.Point(r.Left+3,r.Top+r.Height/2),new Drawing.Point(r.Left+6,r.Top+r.Height/2+3),new Drawing.Point(r.Left+12,r.Top+r.Height/2-4)});
        }
    }
    public static bool Test(){
        var m=Create();int clicks=0;
        var item=Item("Test","\uE70F",()=>clicks++);
        m.Items.Add(item);m.Items.Add(new Separator());
        m.ApplyTemplate();item.ApplyTemplate();m.Measure(new Size(500,500));m.Arrange(new Rect(m.DesiredSize));item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        using var t=Tray();t.Items.Add("Test");
        return m.Template!=null&&item.Template.FindName("Tile",item) is Border b&&b.CornerRadius.TopLeft==6&&clicks==1&&t.Renderer is TrayRenderer;
    }
}
