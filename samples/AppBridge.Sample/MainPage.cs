using AgredoApplication.AppBridge;

namespace AppBridge.Sample;

public sealed class MainPage : ContentPage
{
    private readonly IAppBridge bridge;
    private readonly List<Note> notes = [];
    private readonly Entry entry = new() { Placeholder = "A note for the other app" };
    private readonly Label mine = new();
    private readonly Label other = new();
    private readonly Label theirs = new();
    private readonly Label setup = new();

    public MainPage(IAppBridge bridge)
    {
        this.bridge = bridge;
        Title = bridge.AppId;
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24,
                Spacing = 12,
                MaximumWidthRequest = 480,
                Children =
                {
                    entry,
                    CreateButton("Leave the note", LeaveAsync),
                    CreateButton("Take everything back", TakeBackAsync),
                    mine,
                    CreateButton("Look again", LookAsync),
                    other,
                    theirs,
                    setup,
                },
            },
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await bridge.AnnounceAsync();
        if (await bridge.ReadAsync(Bridge.Notes, bridge.AppId) is { } before)
        {
            notes.AddRange(before.Items);
        }

        await LeaveAsync($"{AppInfo.Current.Name} was started");
        await LookAsync();
    }

    private static Button CreateButton(string text, Func<Task> action)
    {
        var button = new Button { Text = text };
        button.Clicked += async (_, _) => await action();
        return button;
    }

    private async Task LeaveAsync()
    {
        if (entry.Text is { Length: > 0 } text)
        {
            entry.Text = string.Empty;
            await LeaveAsync(text);
        }
    }

    private async Task LeaveAsync(string text)
    {
        notes.Add(new Note(DateTimeOffset.Now, text));
        await bridge.PublishAsync(Bridge.Notes, notes);
        mine.Text = $"The other app can read {notes.Count} of my notes.";
    }

    private async Task TakeBackAsync()
    {
        notes.Clear();
        await bridge.WithdrawAsync(Bridge.Notes);
        mine.Text = "The other app can read nothing.";
    }

    private async Task LookAsync()
    {
        var app = await bridge.FindAsync(Bridge.Other);
        other.Text = app is null ? $"{Bridge.Other} has not been here." : $"{app.Name} {app.Version} was here at {app.SeenAt.LocalDateTime:t}.";
        var found = await bridge.ReadAsync(Bridge.Notes, Bridge.Other);
        theirs.Text = found is null
            ? "It has left nothing."
            : string.Join(Environment.NewLine, found.Items.Select(note => $"{note.At.LocalDateTime:t}  {note.Text}"));
        var problems = await bridge.CheckSetupAsync(Bridge.Other);
        setup.Text = problems.Count == 0 ? "The setup is fine." : string.Join(Environment.NewLine, problems);
    }
}
