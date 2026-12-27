using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using Skin = global::Style;
/// Le créateur de personnage : on choisit une catégorie à gauche, puis on clique sur des pastilles, des vignettes et des curseurs.
sealed class Studio : Window
{
    static Brush B(string hex) { var c = Skin.Rgb(hex); var b = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B)); b.Freeze(); return b; }
    static readonly Brush Gold = B("E5B437"), Night = B("1D1D1F");
    static readonly Dictionary<string, string> DarkColors = new Dictionary<string, string> { { "Bg", "121216" }, { "Panel", "1B1B21" }, { "Card", "2A2A32" }, { "Ink", "ECECF1" }, { "Soft", "9A9AA3" }, { "Line", "2F2F39" }, { "Field", "14141A" }, { "Sel", "4A3F1E" }, { "Track", "3A3A44" }, { "Stage", "1E1D26" } };
    static readonly Dictionary<string, string> LightColors = new Dictionary<string, string> { { "Bg", "F2EFE9" }, { "Panel", "FFFFFF" }, { "Card", "E8E4DB" }, { "Ink", "1D1D1F" }, { "Soft", "6F6B64" }, { "Line", "DDD8CD" }, { "Field", "F6F3ED" }, { "Sel", "FBE7A8" }, { "Track", "CFCAC0" }, { "Stage", "FAF7F0" } };
    static readonly string[] FurPal = { "050505", "2A2A2A", "5A5A5A", "8E97A3", "C9CDD3", "FFFFFF", "FBF5EA", "EFE2CC", "D9B48C", "A86A3D", "8A5A3A", "5B3A29", "F08C2E", "E2642B", "F2D24B", "E58A3A", "F6B8BE", "F08CA0", "B9A3E3", "8FC1E3", "9ED9A6", "D8392F", "3E8EDE", "7B5CD6" },
        EyePal = { "E5B437", "F2D24B", "8CCB5E", "5B9E6B", "6FB6E8", "3E8EDE", "8E6FE8", "E85F9A", "D8392F", "FFFFFF", "2A1712", "7A4B2A" },
        PupilPal = { "050505", "1A1210", "2A1712", "14202B", "3A2B2B", "D8392F" },
        InnerPal = { "F6B8BE", "E9A7A7", "F2B6AC", "F08CA0", "C8A3A6", "A86A3D", "6B5145", "161616" },
        EdgePal = { "FAFAF7", "D9DCE3", "C9BBA6", "F08CA0", "E5B437", "8FC1E3", "1D1D1F" },
        AccPal = { "D8392F", "E5B437", "3E8EDE", "3E9E5B", "8E6FE8", "E85F9A", "FFFFFF", "1D1D1F" };
    static readonly string[] CatNames = { "Espèce", "Pelage", "Visage", "Corps", "Accessoires", "Style" }, CatIcons = { "🐾", "🎨", "👀", "📏", "🎩", "✨" };
    static readonly ResourceDictionary Look = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-2' CornerRadius='15' BorderThickness='2' BorderBrush='#E5B437'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='pill' TargetType='Button'>
    <Setter Property='Background' Value='{DynamicResource Card}'/><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='FontSize' Value='12.5'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='15' Height='30' Padding='14,0' RenderTransformOrigin='0.5,0.5'>
        <Border.RenderTransform><ScaleTransform x:Name='sc' ScaleX='1' ScaleY='1'/></Border.RenderTransform>
        <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='b' Storyboard.TargetProperty='Opacity' To='.8' Duration='0:0:0.12'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='1.04' Duration='0:0:0.12'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='1.04' Duration='0:0:0.12'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='b' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.18'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='1' Duration='0:0:0.18'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='1' Duration='0:0:0.18'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
        <Trigger Property='IsPressed' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='.94' Duration='0:0:0.06'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='.94' Duration='0:0:0.06'/></Storyboard></BeginStoryboard></Trigger.EnterActions></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.35'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='tile' TargetType='Button'>
    <Setter Property='Background' Value='{DynamicResource Panel}'/><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='14' Padding='4,6' BorderThickness='1' BorderBrush='{DynamicResource Line}' RenderTransformOrigin='0.5,0.5'>
        <Border.RenderTransform><ScaleTransform x:Name='sc'/></Border.RenderTransform>
        <ContentPresenter TextElement.Foreground='{TemplateBinding Foreground}'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='1.06' Duration='0:0:0.14'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='1.06' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='1' Duration='0:0:0.2'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='1' Duration='0:0:0.2'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
        <Trigger Property='IsPressed' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleX' To='.95' Duration='0:0:0.06'/><DoubleAnimation Storyboard.TargetName='sc' Storyboard.TargetProperty='ScaleY' To='.95' Duration='0:0:0.06'/></Storyboard></BeginStoryboard></Trigger.EnterActions></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='switch' TargetType='CheckBox'>
    <Setter Property='FontWeight' Value='SemiBold'/><Setter Property='FontSize' Value='13'/><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <DockPanel Background='Transparent' LastChildFill='False'>
        <Grid DockPanel.Dock='Right' Width='44' Height='24' VerticalAlignment='Center' Margin='12,0,0,0'><Border CornerRadius='12' Background='{DynamicResource Track}'/><Border x:Name='on' CornerRadius='12' Background='#E5B437' Opacity='0'/><Ellipse x:Name='k' Width='18' Height='18' Fill='White' HorizontalAlignment='Left' Margin='3,0,0,0'/></Grid>
        <ContentPresenter VerticalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/></DockPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'>
          <Trigger.EnterActions><BeginStoryboard><Storyboard><ThicknessAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='Margin' To='23,0,0,0' Duration='0:0:0.16'><ThicknessAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></ThicknessAnimation.EasingFunction></ThicknessAnimation><DoubleAnimation Storyboard.TargetName='on' Storyboard.TargetProperty='Opacity' To='1' Duration='0:0:0.16'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><ThicknessAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='Margin' To='3,0,0,0' Duration='0:0:0.16'><ThicknessAnimation.EasingFunction><CubicEase EasingMode='EaseOut'/></ThicknessAnimation.EasingFunction></ThicknessAnimation><DoubleAnimation Storyboard.TargetName='on' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.16'/></Storyboard></BeginStoryboard></Trigger.ExitActions>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='part' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='IsTabStop' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent' Height='22'><Border Background='{TemplateBinding Background}' Height='5' CornerRadius='2.5' VerticalAlignment='Center'/></Border></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='Height' Value='22'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Track x:Name='PART_Track'>
      <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Background='#E5B437' Style='{StaticResource part}'/></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Background='{DynamicResource Track}' Style='{StaticResource part}'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Width='18' Height='18'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='White' Stroke='#E5B437' StrokeThickness='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='CaretBrush' Value='#E5B437'/><Setter Property='SelectionBrush' Value='#E5B437'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' Background='{DynamicResource Field}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='10' Padding='6,4'><ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#E5B437'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='Padding' Value='10,6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
      <Border x:Name='b' Background='Transparent' CornerRadius='8' Padding='{TemplateBinding Padding}' Margin='2'><ContentPresenter/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Card}'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Sel}'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
      <Grid>
        <ToggleButton x:Name='tg' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}' ClickMode='Press' Focusable='False'>
          <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='{DynamicResource Field}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='10'/></ControlTemplate></ToggleButton.Template></ToggleButton>
        <ContentPresenter IsHitTestVisible='False' Margin='10,5,28,5' VerticalAlignment='Center' HorizontalAlignment='Left' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>
        <Path IsHitTestVisible='False' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,11,0' Data='M0,0 L4,4 L8,0' Stroke='{DynamicResource Soft}' StrokeThickness='1.6'/>
        <Popup IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
          <Border Background='{DynamicResource Panel}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='12' Padding='2' Margin='0,4,0,10' MinWidth='{Binding ActualWidth, ElementName=tg}'><ScrollViewer MaxHeight='260'><StackPanel IsItemsHost='True'/></ScrollViewer>
            <Border.Effect><DropShadowEffect BlurRadius='16' ShadowDepth='3' Opacity='.5'/></Border.Effect></Border>
        </Popup>
      </Grid>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'>
      <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='{DynamicResource Track}' CornerRadius='4' Margin='1,0'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter Property='Width' Value='Auto'/><Setter Property='Height' Value='8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track'>
      <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageLeftCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageRightCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='{DynamicResource Track}' CornerRadius='4' Margin='0,1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Trigger></Style.Triggers>
  </Style>
</ResourceDictionary>");

    readonly Model model; readonly Animator anim = new Animator(); Act act = Act.idle; bool bones, filling; int tab, cat;
    readonly Image stage = new Image { Stretch = Stretch.Fill }, badge = new Image { Width = 36, Height = 36 };
    readonly StackPanel side = new StackPanel { Margin = new Thickness(20, 16, 20, 16) }, gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 0, 24, 10) }, rail = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
    readonly ScrollViewer shelf = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled }, panel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly CheckBox power; readonly Button bone, delete, undo, tabStyle, tabCursor, tabReact, themeBtn; readonly Button[] railBtns = new Button[6];
    readonly TextBox nameBox = new TextBox { FontSize = 20, FontWeight = FontWeights.Bold, MaxLength = 24, Margin = new Thickness(0, 0, 0, 8) };
    readonly Dictionary<Act, Button> moves = new Dictionary<Act, Button>();
    WriteableBitmap frame; Surface canvas; TimeSpan last; string shown = "", listed = "", form = "";
    readonly List<Style> history = new List<Style>(); string histId = "", histKey = ""; Style histCopy; DateTime histAt; bool restoring;
    readonly DispatcherTimer thumbTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) }; readonly List<Action> thumbJobs = new List<Action>();

    static bool SystemIsLight() { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k?.GetValue("AppsUseLightTheme") is int v && v == 1; } catch (Exception) { return false; } }
    bool IsDark => model.set.theme == 1 || (model.set.theme < 0 && !SystemIsLight());
    void ApplyTheme() { foreach (var kv in IsDark ? DarkColors : LightColors) Resources[kv.Key] = B(kv.Value); if (themeBtn != null) themeBtn.Content = IsDark ? "☀  Mode clair" : "☾  Mode sombre"; }
    void ToggleTheme() { model.set.theme = IsDark ? 0 : 1; model.SaveSoon(); ApplyTheme(); }

    public Studio(Model m, int firstTab = 0)
    {
        model = m; tab = firstTab; var res = new ResourceDictionary(); res.MergedDictionaries.Add(Look); Resources = res;
        Title = "Cat Cursor"; Width = 1140; Height = 840; MinWidth = 1020; MinHeight = 760; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 13; UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = Math.Max(1140, SystemParameters.WorkArea.Width);
        SetResourceReference(BackgroundProperty, "Bg"); SetResourceReference(ForegroundProperty, "Ink");

        power = new CheckBox { Style = (System.Windows.Style)Look["switch"], VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(power, "Cat Cursor");
        power.Click += (o, e) => model.Toggle(power.IsChecked == true);
        themeBtn = Pill("", ToggleTheme); themeBtn.Margin = new Thickness(0, 0, 18, 0); ApplyTheme();
        tabStyle = Pill("Mon personnage", () => Tab(0)); tabReact = Pill("Réactions", () => Tab(1)); tabCursor = Pill("Réglages", () => Tab(2));
        var nav = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var t in new[] { tabStyle, tabReact, tabCursor }) { t.Margin = new Thickness(4, 0, 4, 0); t.MinWidth = 128; nav.Children.Add(t); }
        var head = new DockPanel { Margin = new Thickness(24, 12, 24, 8) };
        DockPanel.SetDock(power, Dock.Right); DockPanel.SetDock(themeBtn, Dock.Right); head.Children.Add(power); head.Children.Add(themeBtn); head.Children.Add(badge);
        head.Children.Add(new TextBlock { Text = "Cat Cursor", FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(12, 0, 24, 0), VerticalAlignment = VerticalAlignment.Center }); head.Children.Add(nav);

        // Left: the character, big, and what you can do with it
        var view = new Canvas { Width = 436, Height = 286, ClipToBounds = true, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.SizeWE, HorizontalAlignment = HorizontalAlignment.Center };
        var floor = new Ellipse { Width = 300, Height = 126, Fill = new RadialGradientBrush(Color.FromArgb(70, 229, 180, 55), Color.FromArgb(0, 229, 180, 55)) }; Canvas.SetLeft(floor, 68); Canvas.SetTop(floor, 140); view.Children.Add(floor);
        stage.Width = 436; stage.Height = 400; Canvas.SetTop(stage, -96); view.Children.Add(stage);
        double grab = 0; view.MouseLeftButtonDown += (o, e) => { grab = e.GetPosition(view).X; view.CaptureMouse(); }; view.MouseLeftButtonUp += (o, e) => view.ReleaseMouseCapture();
        view.MouseMove += (o, e) => { if (!view.IsMouseCaptured) return; double x = e.GetPosition(view).X; anim.heading = M.wrapAngle(anim.heading + (float)(x - grab) * 0.014f); grab = x; };
        bone = Pill("Squelette", () => { bones = !bones; Mark(bone, bones); });
        var corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 12, 10) };
        corner.Children.Add(Soft("↔ Glisse pour tourner le chat", 11.5, new Thickness(0, 0, 10, 0))); corner.Children.Add(bone);
        var top = new Border { Height = 286, CornerRadius = new CornerRadius(24), BorderThickness = new Thickness(1), ClipToBounds = true, Child = new Grid() };
        top.SetResourceReference(Border.BackgroundProperty, "Stage"); top.SetResourceReference(Border.BorderBrushProperty, "Line"); var topGrid = (Grid)top.Child; topGrid.Children.Add(view); topGrid.Children.Add(corner);
        undo = Pill("↶  Annuler", Undo); delete = Pill("Supprimer", AskDelete);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var b in new[] { undo, Pill("🎲  Au hasard", () => model.Add(Skin.Surprise())), Pill("Dupliquer", model.Duplicate), delete }) { b.Margin = new Thickness(3); actions.Children.Add(b); }
        var animLabel = Soft("Fais-le bouger", 12, new Thickness(2, 10, 0, 2)); animLabel.FontWeight = FontWeights.SemiBold;
        var wrap = new Rows();
        foreach (Act a in Enum.GetValues(typeof(Act))) { var b = Pill(Acts.Labels[(int)a], () => { Play(a); model.Sound(a); }); b.Margin = new Thickness(1.5); b.Height = 26; b.FontSize = 12; moves[a] = b; wrap.Children.Add(b); }
        nameBox.TextChanged += (o, e) => { if (!filling) model.Edit(s => s.name = nameBox.Text); }; AutomationProperties.SetName(nameBox, "Nom du personnage");
        var left = new StackPanel { Width = 470, Margin = new Thickness(0, 0, 22, 0) }; left.Children.Add(nameBox); left.Children.Add(top); left.Children.Add(actions); left.Children.Add(animLabel); left.Children.Add(wrap);

        // Right: categories, then the choices for that category
        for (int i = 0; i < CatNames.Length; i++)
        {
            int k = i; var sp = new StackPanel(); sp.Children.Add(new TextBlock { Text = CatIcons[i], FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = CatNames[i], FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) });
            var b = new Button { Content = sp, Style = (System.Windows.Style)Look["tile"], Width = 84, Margin = new Thickness(0, 0, 0, 6) }; b.Click += (o, e) => Category(k); AutomationProperties.SetName(b, CatNames[i]); railBtns[i] = b; rail.Children.Add(b);
        }
        panel.Content = side; var card = new Border { CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1), Child = panel, Padding = new Thickness(0, 4, 2, 4) };
        card.SetResourceReference(Border.BackgroundProperty, "Panel"); card.SetResourceReference(Border.BorderBrushProperty, "Line");
        var right = new DockPanel(); DockPanel.SetDock(rail, Dock.Left); right.Children.Add(rail); right.Children.Add(card);
        var mid = new DockPanel { Margin = new Thickness(24, 0, 24, 0) }; DockPanel.SetDock(left, Dock.Left); mid.Children.Add(left); mid.Children.Add(right);

        // The shelf of characters
        var bar = new DockPanel { Margin = new Thickness(24, 6, 24, 6), LastChildFill = false };
        var shelfTitle = new TextBlock { Text = "Mes personnages", FontWeight = FontWeights.Bold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }; bar.Children.Add(shelfTitle);
        shelf.Content = gallery; shelf.PreviewMouseWheel += (o, e) => { shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset - e.Delta); e.Handled = true; };
        var foot = new StackPanel(); foot.Children.Add(bar); foot.Children.Add(shelf);

        var all = new DockPanel(); DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); all.Children.Add(head); all.Children.Add(foot); all.Children.Add(mid); Content = all;
        thumbTimer.Tick += (o, e) => { thumbTimer.Stop(); RefreshThumbs(); };
        Play(Act.idle); Tab(tab); Refresh();
        model.Changed += Refresh; model.Toggled += Refresh; CompositionTarget.Rendering += Tick;
        Closed += (o, e) => { model.Changed -= Refresh; model.Toggled -= Refresh; CompositionTarget.Rendering -= Tick; thumbTimer.Stop(); canvas?.Dispose(); model.Save(); };
    }

    static Button Pill(string t, Action a) { var b = new Button { Content = t, Style = (System.Windows.Style)Look["pill"] }; b.Click += (o, e) => a(); return b; }
    static void Mark(Button b, bool on)
    {
        if (on) { b.Background = Gold; b.Foreground = Night; } else { b.SetResourceReference(Control.BackgroundProperty, "Card"); b.SetResourceReference(Control.ForegroundProperty, "Ink"); }
    }
    static TextBlock Soft(string t, double size, Thickness margin) { var x = new TextBlock { Text = t, FontSize = size, Margin = margin, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; x.SetResourceReference(TextBlock.ForegroundProperty, "Soft"); return x; }
    void Play(Act a) { Mark(moves[act], false); act = a; Mark(moves[a], true); anim.play(a, true); }
    void Tab(int i) { tab = i; Mark(tabStyle, i == 0); Mark(tabReact, i == 1); Mark(tabCursor, i == 2); rail.Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed; for (int k = 0; k < railBtns.Length; k++) Mark(railBtns[k], k == cat); form = ""; Fill(); panel.ScrollToTop(); }
    void Category(int i) { cat = i; Tab(0); }

    void Tick(object o, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime; if (now == last || WindowState == WindowState.Minimized) return;
        float dt = last == TimeSpan.Zero ? 1 / 60f : M.clamp((float)(now - last).TotalSeconds, 0.001f, 0.05f); last = now;
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt);
        if (act.Duration() != null && anim.finished) Play(Act.idle);
        double z = 436 / 240.0 * VisualTreeHelper.GetDpi(this).DpiScaleX; int w = (int)(240 * z), h = (int)(220 * z);
        if (canvas == null || canvas.w != w) { canvas?.Dispose(); canvas = new Surface(w, h); frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null); stage.Source = frame; }
        Still.Live(canvas, anim, model.Current, (float)z, 0, 0, bones);
        Native.GdiFlush(); frame.WritePixels(new Int32Rect(0, 0, w, h), canvas.bits, w * h * 4, w * 4);
    }

    static readonly Dictionary<string, BitmapSource> thumbs = new Dictionary<string, BitmapSource>();
    static BitmapSource Source(System.Drawing.Bitmap b)
    {
        using (b)
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try { var s = BitmapSource.Create(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32, null, d.Scan0, d.Stride * d.Height, d.Stride); s.Freeze(); return s; } finally { b.UnlockBits(d); }
        }
    }
    public static System.Drawing.Bitmap ThumbPicture(Style s, int px) => Still.Image(s, heading: -2.2f, scale: px / (s.animal == Animal.picture ? 136f : 142f) + 0.0001f, crop: s.animal == Animal.picture ? new System.Drawing.RectangleF(52, 40, 136, 136) : new System.Drawing.RectangleF(52, 38, 142, 142));
    static BitmapSource Thumb(Style s)
    {
        if (thumbs.TryGetValue(s.Key, out var hit)) return hit;
        if (thumbs.Count > 150) thumbs.Clear();
        return thumbs[s.Key] = Source(ThumbPicture(s, 144));
    }

    void Refresh()
    {
        var s = model.Current; power.IsChecked = model.set.enabled; power.Content = model.set.enabled ? "Activé" : "Désactivé";
        Track(s); undo.IsEnabled = history.Count > 0;
        delete.Visibility = s.IsBuiltin ? Visibility.Collapsed : Visibility.Visible; bone.IsEnabled = s.animal != Animal.picture;
        filling = true; if (nameBox.Text != s.name) nameBox.Text = s.name; filling = false;
        if (shown != s.Key) { shown = s.Key; badge.Source = Source(Still.Head(s, 64)); }
        var list = model.Gallery.ToList(); string now = s.id + string.Join("\n", list.Select(x => x.Key));
        if (listed != now)
        {
            listed = now; gallery.Children.Clear(); Button on = null;
            foreach (var x in list)
            {
                var c = new StackPanel { Width = 70 }; c.Children.Add(new Image { Source = Thumb(x), Width = 58, Height = 58 });
                c.Children.Add(new TextBlock { Text = x.name, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = x.id == s.id ? FontWeights.Bold : FontWeights.Normal });
                var b = new Button { Content = c, Style = (System.Windows.Style)Look["tile"], Margin = new Thickness(0, 0, 8, 0) }; b.SetResourceReference(Control.BackgroundProperty, x.id == s.id ? "Sel" : "Panel"); AutomationProperties.SetName(b, x.name);
                string id = x.id; b.Click += (o, e) => model.Select(id); gallery.Children.Add(b); if (x.id == s.id) on = b;
            }
            on?.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (on.IsDescendantOf(shelf)) on.BringIntoView(); }));
        }
        Fill();
    }

    // Undo: remembers how the style looked before you started changing it. A quick series of changes (a slider drag) counts as one.
    void Track(Style s)
    {
        if (restoring) return;
        if (s.id != histId) { history.Clear(); histId = s.id; histKey = s.Key; histCopy = s.Copy(); return; }
        if (s.Key == histKey) return;
        if ((DateTime.Now - histAt).TotalMilliseconds > 700) { history.Add(histCopy); if (history.Count > 60) history.RemoveAt(0); histAt = DateTime.Now; }
        histKey = s.Key; histCopy = s.Copy();
    }
    void Undo()
    {
        if (history.Count == 0) return;
        var old = history[history.Count - 1]; history.RemoveAt(history.Count - 1); restoring = true; histKey = old.Key; histCopy = old.Copy(); histAt = DateTime.MinValue;
        try { model.Edit(s => s.Restore(old)); } finally { restoring = false; }
        Refresh();
    }
    void AskDelete()
    {
        var s = model.Current;
        if (System.Windows.MessageBox.Show(this, "Supprimer « " + s.name + " » ? C'est définitif.", "Supprimer le personnage", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) == MessageBoxResult.OK) model.Remove(s);
    }

    // ---- the choices on the right. Only rebuilt when different rows are needed, so typing keeps its place.
    readonly List<Action<Style>> updates = new List<Action<Style>>();
    void Fill()
    {
        var s = model.Current; bool rebuilt = false;
        string need = $"{tab} {cat} {s.IsBuiltin} {s.animal} {s.pattern == Pattern.solid} {s.accessory == Accessory.none}";
        if (need != form) { form = need; rebuilt = true; side.Children.Clear(); updates.Clear(); thumbJobs.Clear(); if (tab == 0) Creator(s); else if (tab == 1) ReactForm(); else CursorForm(); }
        filling = true; foreach (var u in updates) u(s); filling = false;
        if (rebuilt) RefreshThumbs(); else if (thumbJobs.Count > 0) { thumbTimer.Stop(); thumbTimer.Start(); }
    }
    void RefreshThumbs() { foreach (var j in thumbJobs) j(); }

    void Head(string t, string hint = null)
    {
        side.Children.Add(new TextBlock { Text = t, FontWeight = FontWeights.Bold, FontSize = 17, Margin = new Thickness(0, 0, 0, hint == null ? 10 : 2) });
        if (hint != null) side.Children.Add(Soft(hint, 12.5, new Thickness(0, 0, 0, 12)));
    }
    void Sub(string t) => side.Children.Add(new TextBlock { Text = t, FontWeight = FontWeights.SemiBold, FontSize = 13, Margin = new Thickness(0, 10, 0, 6) });
    void Note(string t) { var n = Soft(t, 12, new Thickness(0, 2, 0, 8)); n.LineHeight = 18; side.Children.Add(n); }
    void Row(string t, FrameworkElement e, double label = 92)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8), MinHeight = 24 }; var l = new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Width = label };
        AutomationProperties.SetName(e, t); e.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(l); d.Children.Add(e); side.Children.Add(d);
    }
    void Line() { var l = new Border { Height = 1, Margin = new Thickness(0, 4, 0, 14) }; l.SetResourceReference(Border.BackgroundProperty, "Line"); side.Children.Add(l); }
    CheckBox Check(string t, Func<bool> get, Action<bool> put)
    {
        var b = new CheckBox { Content = t, Style = (System.Windows.Style)Look["switch"], Margin = new Thickness(0, 0, 0, 12), VerticalContentAlignment = VerticalAlignment.Center }; b.Click += (o, e) => put(b.IsChecked == true);
        updates.Add(s => b.IsChecked = get()); side.Children.Add(b); return b;
    }

    // A row of round colour chips. The last one opens the full colour picker.
    void Swatches(string label, Func<Style, string> get, Action<Style, string> put, string[] palette)
    {
        Sub(label); var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }; var dots = new List<KeyValuePair<Border, string>>();
        Border Dot(Brush fill) => new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = fill, BorderThickness = new Thickness(3), Margin = new Thickness(0, 0, 7, 7), Cursor = System.Windows.Input.Cursors.Hand };
        void Ring(Border d, bool on) => d.SetResourceReference(Border.BorderBrushProperty, on ? "Ink" : "Line");
        foreach (var hex in palette) { var d = Dot(B(hex)); string h = hex; d.MouseLeftButtonUp += (o, e) => model.Edit(x => put(x, h)); d.ToolTip = "#" + hex; dots.Add(new KeyValuePair<Border, string>(d, hex)); wrap.Children.Add(d); }
        var rainbow = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Colors.Red, 0), new GradientStop(Colors.Yellow, 0.2), new GradientStop(Colors.Lime, 0.4), new GradientStop(Colors.Cyan, 0.6), new GradientStop(Colors.Blue, 0.8), new GradientStop(Colors.Magenta, 1) }, 45);
        var more = Dot(rainbow); more.ToolTip = "Autre couleur…"; more.Child = new TextBlock { Text = "+", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -2, 0, 0) };
        more.MouseLeftButtonUp += (o, e) =>
        {
            using (var d = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = Skin.Rgb(get(model.Current)) })
                if (d.ShowDialog(new Owner(this)) == System.Windows.Forms.DialogResult.OK) { string h = Skin.Hex(d.Color.R, d.Color.G, d.Color.B); model.Edit(x => put(x, h)); }
        };
        wrap.Children.Add(more); side.Children.Add(wrap);
        updates.Add(s => { string c = get(s); bool inside = false; foreach (var kv in dots) { bool on = string.Equals(kv.Value, c, StringComparison.OrdinalIgnoreCase); Ring(kv.Key, on); inside |= on; } more.Background = inside ? (Brush)rainbow : B(c); Ring(more, !inside); });
    }
    // Pictures to choose from. The picture of each one shows your character with that choice, so you see the result before you click.
    void Tiles(string[] names, Func<Style, int> get, Action<Style, int> put, Func<Style, int, Style> variant)
    {
        var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) }; var buttons = new List<Button>();
        for (int i = 0; i < names.Length; i++)
        {
            int k = i; var img = new Image { Width = 70, Height = 70 }; var sp = new StackPanel { Width = 86 }; sp.Children.Add(img);
            sp.Children.Add(new TextBlock { Text = names[i], FontSize = 11.5, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
            var b = new Button { Content = sp, Style = (System.Windows.Style)Look["tile"], Margin = new Thickness(0, 0, 8, 8) }; AutomationProperties.SetName(b, names[i]);
            b.Click += (o, e) => model.Edit(x => put(x, k)); buttons.Add(b); wrap.Children.Add(b); thumbJobs.Add(() => img.Source = Thumb(variant(model.Current, k)));
        }
        side.Children.Add(wrap);
        updates.Add(s => { int g = get(s); for (int i = 0; i < buttons.Count; i++) buttons[i].SetResourceReference(Control.BackgroundProperty, i == g ? "Sel" : "Panel"); });
    }
    void Slide(string t, double lo, double hi, Func<Style, double> get, Action<Style, double> put, string min, string max)
    {
        Sub(t); var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10, Margin = new Thickness(10, 0, 10, 0) };
        b.ValueChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Value)); }; AutomationProperties.SetName(b, t);
        updates.Add(s => { if (Math.Abs(b.Value - get(s)) > 1e-4) b.Value = get(s); });
        var g = new Grid { Margin = new Thickness(0, 0, 0, 6) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var a = Soft(min, 11.5, new Thickness(0)); var z = Soft(max, 11.5, new Thickness(0)); Grid.SetColumn(b, 1); Grid.SetColumn(z, 2); g.Children.Add(a); g.Children.Add(b); g.Children.Add(z); side.Children.Add(g);
    }

    void Creator(Style s)
    {
        bool picture = s.animal == Animal.picture;
        switch (cat)
        {
            case 0:
                Head("Quelle espèce ?", "C'est elle qui te suivra sur l'écran.");
                Tiles(Skin.AnimalLabels, x => (int)x.animal, (x, i) => { var a = (Animal)i; if (x.word == Skin.Word(x.animal)) x.word = Skin.Word(a); if (a == Animal.fox) x.fluff = 2.4f; else if (x.animal == Animal.fox) x.fluff = 1; x.animal = a; }, (x, i) => { var v = x.Copy(); v.animal = (Animal)i; if (v.animal == Animal.fox) v.fluff = 2.4f; return v; });
                if (picture)
                {
                    Sub("Ton emoji"); var w = new TextBox { MaxLength = 40, Padding = new Thickness(4, 3, 4, 3), FontSize = 18 }; w.TextChanged += (o, e) => { if (!filling) model.Edit(x => { x.emoji = Last(w.Text); x.imageFile = null; }); };
                    updates.Add(x => { if (w.Text != x.emoji) w.Text = x.emoji; }); side.Children.Add(w); Note("Touche Windows + point (.) pour la liste des emojis.");
                    var b = Pill("Utiliser ma propre image…", ChoosePicture); b.HorizontalAlignment = HorizontalAlignment.Left; side.Children.Add(b);
                }
                if (s.IsBuiltin) Note("Modifie n'importe quoi : une copie à toi est créée, l'original reste intact.");
                break;
            case 1:
                Head("Le pelage", "Choisis le motif puis les couleurs.");
                if (picture) { Note("Les images n'ont pas de pelage. Choisis un chat, un renard, un lapin, un ours ou un chien dans « Espèce »."); break; }
                Sub("Motif"); Tiles(Skin.PatternLabels, x => (int)x.pattern, (x, i) => x.pattern = (Pattern)i, (x, i) => { var v = x.Copy(); v.pattern = (Pattern)i; return v; });
                Swatches("Couleur principale", x => x.fur, (x, v) => x.fur = v, FurPal);
                if (s.pattern != Pattern.solid || s.animal == Animal.bear) Swatches("Seconde couleur", x => x.fur2, (x, v) => x.fur2 = v, FurPal);
                Swatches("Intérieur des oreilles", x => x.inner, (x, v) => x.inner = v, InnerPal);
                break;
            case 2:
                Head("Le visage", "Les yeux font tout le charme.");
                if (picture) { Note("Les images n'ont pas de visage à régler."); break; }
                Swatches("Couleur des yeux", x => x.eye, (x, v) => x.eye = v, EyePal); Swatches("Couleur des pupilles", x => x.pupil, (x, v) => x.pupil = v, PupilPal);
                Slide("Taille des yeux", 0.6, 1.4, x => x.eyeSize, (x, v) => x.eyeSize = (float)v, "Petits", "Grands"); Slide("Taille des pupilles", 0.3, 0.95, x => x.pupilSize, (x, v) => x.pupilSize = (float)v, "Fines", "Rondes");
                if (s.animal == Animal.cat || s.animal == Animal.bunny || s.animal == Animal.bear) { Line(); Check("Un petit nez", () => model.Current.nose, v => model.Edit(x => x.nose = v)); }
                break;
            case 3:
                Head("Le corps", "Joue avec les proportions.");
                if (!picture)
                {
                    Slide("Corps", 0.8, 1.35, x => x.chub, (x, v) => x.chub = (float)v, "Mince", "Rond"); Slide("Tête", 0.8, 1.25, x => x.head, (x, v) => x.head = (float)v, "Petite", "Grosse");
                    Slide("Oreilles", 0.5, 1.5, x => x.ears, (x, v) => x.ears = (float)v, "Courtes", "Longues"); Slide("Queue", 0.4, 1.3, x => x.tail, (x, v) => x.tail = (float)v, "Courte", "Longue");
                    if (s.animal != Animal.bunny && s.animal != Animal.bear) Slide("Queue touffue", 0.8, 3, x => x.fluff, (x, v) => x.fluff = (float)v, "Lisse", "Pompon");
                    Line();
                }
                Sub("Taille à l'écran"); var size = new Slider { Minimum = 36, Maximum = 150, Margin = new Thickness(10, 0, 10, 8) }; size.ValueChanged += (o, e) => { if (!filling) { model.set.size = size.Value; model.SaveSoon(); } };
                updates.Add(x => size.Value = model.set.size); side.Children.Add(size); Note("C'est la taille de ton chat à côté du curseur.");
                break;
            case 4:
                Head("Accessoires", "Un petit plus pour le style.");
                if (picture) { Note("Les images ne portent pas d'accessoire."); break; }
                Tiles(Skin.AccessoryLabels, x => (int)x.accessory, (x, i) => { x.accessory = (Accessory)i; if (x.accessory == Accessory.crown && x.accessoryColor == "D8392F") x.accessoryColor = "E5B437"; }, (x, i) => { var v = x.Copy(); v.accessory = (Accessory)i; if (v.accessory == Accessory.crown && v.accessoryColor == "D8392F") v.accessoryColor = "E5B437"; return v; });
                if (s.accessory != Accessory.none) Swatches("Couleur de l'accessoire", x => x.accessoryColor, (x, v) => x.accessoryColor = v, AccPal);
                break;
            default:
                Head("Le style", "Le contour autour du chat, et ce qu'il dit.");
                Swatches("Couleur du contour", x => x.outline, (x, v) => x.outline = v, EdgePal); Slide("Épaisseur du contour", 0, 2, x => x.outlineWidth, (x, v) => x.outlineWidth = (float)v, "Aucun", "Épais");
                Line(); Sub("Son petit cri");
                var wd = new TextBox { MaxLength = 10, Padding = new Thickness(4, 3, 4, 3) }; wd.TextChanged += (o, e) => { if (!filling) model.Edit(x => x.word = wd.Text); }; updates.Add(x => { if (wd.Text != x.word) wd.Text = x.word; }); side.Children.Add(wd);
                Swatches("Couleur des cœurs et des étoiles", x => x.accent, (x, v) => x.accent = v, EyePal);
                break;
        }
    }

    static string Last(string v) { var e = System.Globalization.StringInfo.GetTextElementEnumerator(v); string l = ""; while (e.MoveNext()) { var t = e.GetTextElement(); l = l.EndsWith("\u200D") || t == "\uFE0F" || t == "\u200D" || t.StartsWith("\u200D") ? l + t : t; } return l; }
    void ChoosePicture()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choisis une image. Un PNG à fond transparent est idéal.", Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff" };
        if (d.ShowDialog(this) != true) return;
        try { using (System.Drawing.Image.FromFile(d.FileName)) { } model.UsePicture(d.FileName); }
        catch (Exception e) when (e is OutOfMemoryException || e is System.IO.IOException || e is UnauthorizedAccessException) { System.Windows.MessageBox.Show(this, "Impossible d'ouvrir cette image. Essaie un PNG ou un JPEG.", "Cat Cursor"); }
    }

    Slider Level(string t, double lo, double hi, Func<double> get, Action<double> put)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (!filling) { put(b.Value); model.SaveSoon(); } };
        updates.Add(s => b.Value = get()); Row(t, b, 76); return b;
    }
    void Flip(string t, Func<bool> get, Action<bool> put, string hint = null)
    {
        Check(t, get, v => { put(v); model.SaveSoon(); });
        if (hint != null) side.Children.Add(Soft(hint, 11.5, new Thickness(0, -6, 0, 12)));
    }

    void CursorForm()
    {
        var c = model.set; Slider vol = null; CheckBox dot = null;
        Head("Réglages"); Sub("Affichage"); Level("Opacité", 0.3, 1, () => c.opacity, v => c.opacity = v); Line();
        Check("Cacher la flèche normale", () => c.hidePointer, v => { c.hidePointer = v; dot.IsEnabled = v; model.SaveSoon(); });
        dot = Check("Un point là où tu cliques", () => c.showDot, v => { c.showDot = v; model.SaveSoon(); }); dot.IsEnabled = c.hidePointer; Line();
        Sub("Son");
        Check("Bruitages", () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level("Volume", 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }); vol.IsEnabled = c.sounds; Line();
        Check("Lancer au démarrage de Windows", () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { System.Windows.MessageBox.Show(this, "Windows a refusé : " + e.Message, "Cat Cursor"); } Fill(); }); Line();
        Note("Ctrl + Alt + Shift + C active ou coupe le chat depuis n'importe où. La taille du chat se règle dans Mon personnage › Corps.");
    }

    void ReactForm()
    {
        var c = model.set;
        Head("Réactions", "Choisis comment le chat réagit à ce que tu fais sur l'ordinateur.");
        Sub("Clavier");
        var mode = new ComboBox { ItemsSource = new[] { "Il écrit aussi", "Il s'efface", "Il ignore" }, Padding = new Thickness(6, 3, 4, 3) };
        mode.SelectionChanged += (o, e) => { if (!filling && mode.SelectedIndex >= 0) { c.typingMode = new[] { 2, 1, 0 }[mode.SelectedIndex]; model.SaveSoon(); } };
        updates.Add(s => mode.SelectedIndex = c.typingMode == 2 ? 0 : c.typingMode == 1 ? 1 : 2); Row("Quand j'écris", mode, 110);
        Note("Le chat ne lit jamais tes touches : il sait seulement que tu tapes.");
        Line(); Sub("Internet");
        Flip("Chargement", () => c.reactLoading, v => c.reactLoading = v, "Le chat attend avec le sablier au-dessus de la tête, puis saute de joie quand c'est fini.");
        Flip("Pages d'erreur (404…)", () => c.reactErrors, v => c.reactErrors = v, "Si la fenêtre active affiche une erreur 404, 403, 500 ou « site inaccessible », il est triste et le dit.");
        Line(); Sub("Comportement");
        Flip("Bulles de dialogue", () => c.speech, v => c.speech = v, "Le chat parle dans une bulle : erreurs, chargement terminé, sieste.");
        Flip("Sauts", () => c.jumps, v => c.jumps = v, "Double-clic ou page chargée : il bondit.");
        Flip("Siestes quand je suis parti", () => c.naps, v => c.naps = v, "Sans activité, il s'assoit puis s'endort.");
        Line(); Sub("Il réagit aussi à");
        Note("Clic : une tape de patte\nGlisser : il tire à deux pattes\nMolette : il roule\nTouches de volume : il miaule\nSecousse douce : il ronronne\nSecousse forte : il a le tournis\nSouris immobile : assis, puis endormi");
    }

    /// For the tests: a picture of the window's contents.
    public void Snap(string path)
    {
        var root = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual();
        using (var g = v.RenderOpen()) { g.DrawRectangle(Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); g.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); }
        r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = System.IO.File.Create(path)) e.Save(f);
    }
    public IEnumerable<string> ClickEverything()     // for the tests: presses every move, tab, category and style
    {
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        foreach (var m in moves) { Press(m.Value); yield return "move " + m.Key; }
        Press(tabReact); yield return "react tab"; Press(tabCursor); yield return "cursor tab"; Press(tabStyle); yield return "style tab";
        for (int i = 0; i < railBtns.Length; i++) { Press(railBtns[i]); yield return "category " + i; }
        Press(railBtns[0]); Press(themeBtn); yield return "theme switched"; Press(themeBtn); yield return "theme back";
        Press(bone); yield return "bones on"; Press(bone); yield return "bones off";
        for (int i = 0; i < gallery.Children.Count; i++) { Press((Button)gallery.Children[i]); yield return "style " + model.Current.name; }
        Press(undo); yield return "undo";
    }
    sealed class Owner : System.Windows.Forms.IWin32Window { readonly Window w; public Owner(Window w) { this.w = w; } public IntPtr Handle => new System.Windows.Interop.WindowInteropHelper(w).Handle; }
}

/// Rows that wrap, each one centred.
sealed class Rows : System.Windows.Controls.Panel
{
    Size Place(double width, bool put)
    {
        double y = 0; var row = new List<UIElement>(); double x = 0;
        void Flush() { double h = 0, at = (width - x) / 2; foreach (var c in row) { if (put) c.Arrange(new Rect(new Point(at, y), c.DesiredSize)); at += c.DesiredSize.Width; h = Math.Max(h, c.DesiredSize.Height); } y += h; row.Clear(); x = 0; }
        foreach (UIElement c in Children) { if (x + c.DesiredSize.Width > width && row.Count > 0) Flush(); row.Add(c); x += c.DesiredSize.Width; }
        Flush(); return new Size(width, y);
    }
    protected override Size MeasureOverride(Size s) { foreach (UIElement c in Children) c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return Place(double.IsInfinity(s.Width) ? 480 : s.Width, false); }
    protected override Size ArrangeOverride(Size s) { Place(s.Width, true); return s; }
}
