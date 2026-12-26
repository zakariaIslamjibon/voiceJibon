using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using Windows.System;
using Windows.UI.Core;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    TextBlock SectionTitle(string text)
    {
        var h = new TextBlock { Text = text, Style = Design("SectionTitle") };
        AutomationProperties.SetHeadingLevel(h, Microsoft.UI.Xaml.Automation.Peers.AutomationHeadingLevel.Level2);
        return h;
    }

    Border Advisory(string title, string detail)
    {
        var body = Col(Label(title, Token("ComponentSize"), true), Label(detail, muted: true));
        body.Spacing = Token("SpaceTiny");
        return new Border { Child = body, Style = Design("GuidanceBand") };
    }

    Expander Inspector(string title, UIElement content, bool expanded = false)
    {
        var target = FoldSet(title, content);
        AutomationProperties.SetName(target, title);
        target.IsExpanded = expanded;
        return target;
    }

    readonly Dictionary<string,double> viewOffsets = [];
    readonly List<(DateTime time, string message, bool error)> recentNotes = [];
    bool inModal;
    int viewRevision;
    void RememberNotice(string message, bool error)
    {
        if (recentNotes.Count > 0 && recentNotes[0].message == message) recentNotes.RemoveAt(0);
        recentNotes.Insert(0, (DateTime.Now, message, error));
        if (recentNotes.Count > 20) recentNotes.RemoveAt(20);
    }
    void NoticeHistory()
    {
        var stack = Col();
        if (recentNotes.Count == 0)
            stack.Children.Add(Advisory("No recent notifications", "Updates and issues from this window will appear here."));
        foreach (var note in recentNotes)
        {
            stack.Children.Add(Label($"{note.time:t}    {(note.error ? "Needs attention" : "Update")}",13,true,true));
            stack.Children.Add(Label(note.message));
            stack.Children.Add(Rule());
        }
        // Keep the history in this session. It may include a private project name.
        var clear = Btn("Clear history", () => { recentNotes.Clear(); lastMessage = ""; Note.IsOpen = false; Go(page); });
        clear.IsEnabled = recentNotes.Count > 0;
        Add(Pair(Heading("Notifications"), Row(clear, Btn("Background tasks",()=>Go("Background tasks")))), stack);
    }

    static IEnumerable<T> DescendantsOf<T>(DependencyObject element) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = VisualTreeHelper.GetChild(element,i);
            if (child is T match) yield return match;
            foreach (var nested in DescendantsOf<T>(child)) yield return nested;
        }
    }

    void Fullscreen()
    {
        AppWindow.SetPresenter(AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen ?
            AppWindowPresenterKind.Default : AppWindowPresenterKind.FullScreen);
    }
    void WorkspaceKey(object sender, KeyRoutedEventArgs e)
    {
        if (!ready || inModal || e.Handled || composing || e.KeyStatus.WasKeyDown) return;
        static bool Down(VirtualKey key) => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key)
            .HasFlag(CoreVirtualKeyStates.Down);
        if(e.Key==VirtualKey.Escape && !Down(VirtualKey.Menu) && !Down(VirtualKey.Control) && !Down(VirtualKey.Shift))
        {
            if(auditionReader!=null){StopAudition();e.Handled=true;return;}
            var drawer=DescendantsOf<Expander>(Body).FirstOrDefault(x=>x.IsExpanded);
            if(drawer!=null){drawer.IsExpanded=false;drawer.Focus(FocusState.Keyboard);e.Handled=true;}
            return;
        }
        if (Down(VirtualKey.Menu) || Down(VirtualKey.Shift) || Down(VirtualKey.LeftWindows) || Down(VirtualKey.RightWindows)) return;
        var focused = FocusManager.GetFocusedElement(Root.XamlRoot);
        if (!Down(VirtualKey.Control))
        {
            if (e.Key == VirtualKey.F11) { e.Handled = true; Fullscreen(); }
            else if (e.Key == VirtualKey.Space && current != null && focused is not Control)
            { e.Handled = true; ToggleAudio(); }
            return;
        }
        if (e.Key == VirtualKey.F)
        {
            var field = DescendantsOf<TextBox>(Body).FirstOrDefault(t => t.IsEnabled && t.ActualWidth>0 &&
                (t.PlaceholderText?.Contains("Search",StringComparison.OrdinalIgnoreCase)==true ||
                 (t.Header as string)?.StartsWith("Search",StringComparison.OrdinalIgnoreCase)==true ||
                 AutomationProperties.GetName(t).StartsWith("Search",StringComparison.OrdinalIgnoreCase)));
            if (field != null) { field.Focus(FocusState.Keyboard); field.SelectAll(); }
            else Find(Search, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (focused is not (TextBox or PasswordBox or RichEditBox or NumberBox or ComboBox))
        {
            if (e.Key == VirtualKey.O) { e.Handled = true; Go("Projects"); }
            if (e.Key == VirtualKey.N) { e.Handled = true; Safe(()=>NewProject()); }
        }
    }
    void HelpDesk()
    {
        var keys = Col(SectionTitle("Keyboard shortcuts"));
        foreach (var (command, key) in new[] {
            ("Find tools, projects and recordings","Ctrl + K"),("Focus search or find a tool","Ctrl + F"),
            ("Open Projects","Ctrl + O"),("Create a project","Ctrl + N"),
            ("Save in the speech editor","Ctrl + S"),("Generate in the speech editor","Ctrl + Enter"),
            ("Undo or redo typing","Ctrl + Z  /  Ctrl + Y"),("Previous workspace","Alt + Left"),
            ("Split at the timeline cursor","Ctrl + B"),("Undo or redo a timeline edit","Ctrl + Z  /  Ctrl + Y"),
            ("Toggle full screen","F11"),("Close a menu or dialog","Esc") })
            keys.Children.Add(Columns(Label(command),Accent(key),GridLength.Auto));
        Add(Heading("Help"),Split(keys,Col(SectionTitle("Working locally"),
            Label("Open and new project shortcuts apply outside text fields. Use Tab and Shift + Tab to move between controls."),
            Btn("Review voice packs",()=>Go("AI models")),Btn("Check display and contrast",()=>Go("Display and contrast")),
            Btn("Recover a missing recording",()=>Go("Asset library")),Btn("About voiceJibon",()=>Go(AboutPage))),340));
    }
}
