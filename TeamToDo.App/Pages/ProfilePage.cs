namespace TeamToDo.App.Pages;

using TeamToDo.App.Services;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Services;
using QRCoder;

/// <summary>Identity, language and settings of the application.</summary>
public sealed class ProfilePage : PageBase
{
    private bool _showPassphrase;

    public ProfilePage()
    {
        Title = T.Get(L.Settings);
    }

    protected override View BuildContent()
    {
        return App.IsConfigured ? BuildProfile() : BuildSetup();
    }

    private View BuildSetup()
    {
        var name = Ui.Entry(T.Get(L.DisplayName),
            App.Service.State.Me?.DisplayName ?? AppServices.SuggestedDisplayName());
        var entry = Ui.Entry(T.Get(L.EntryPoint),
            string.IsNullOrWhiteSpace(App.Service.State.Settings.EntryPoint) ? "server.tc0.it" : App.Service.State.Settings.EntryPoint);
        var passphrase = Ui.Entry(T.Get(L.Passphrase));

        var create = Ui.Button(T.Get(L.GenerateNewIdentity),
            () => _ = ConnectAsync(entry.Text, null, name.Text));
        var recover = Ui.Button(T.Get(L.RecoverWithPassphrase),
            () => _ = ConnectAsync(entry.Text, passphrase.Text, name.Text), false);

        return Scroll(
            Ui.Label(T.Get(L.IdentityTitle), 24, true),
            Ui.Label(T.Get(L.PassphraseHelp), 13, false, Ui.Muted),
            Ui.Card(
                Ui.Caption(T.Get(L.DisplayName)), name,
                Ui.Caption(T.Get(L.EntryPoint)), entry,
                Ui.Caption(T.Get(L.Passphrase)), passphrase),
            create,
            recover,
            LanguageCard());
    }

    private async Task ConnectAsync(string entryPoint, string passphrase, string displayName)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            await Alert(T.Get(L.ErrorDisplayNameRequired));
            return;
        }

        try
        {
            await App.ConnectAsync(entryPoint, passphrase, name);
            await Alert(T.Get(L.IdentityCreated));
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private View BuildProfile()
    {
        var settings = App.Service.State.Settings;
        var nameEntry = Ui.Entry(T.Get(L.DisplayName), App.Service.State.Me?.DisplayName);
        var identity = Ui.Card(
            Ui.Label(T.Get(L.IdentityTitle), 17, true),
            Ui.Caption(T.Get(L.DisplayName)), nameEntry,
            Ui.Button(T.Get(L.Save), () => _ = SaveNameAsync(nameEntry.Text), false),
            Ui.Caption(T.Get(L.UserId) + ": " + App.UserId),
            Ui.Caption(T.Get(L.PublicKey) + ": " + Shorten(App.PublicKey)),
            Ui.Caption(T.Get(L.Passphrase) + ": " + (_showPassphrase ? App.Passphrase : "•••• •••• ••••")),
            Ui.Row(
                Ui.Button(T.Get(L.Copy), () => _ = CopyAsync(App.PublicKey), false),
                Ui.Button(_showPassphrase ? T.Get(L.Close) : T.Get(L.Passphrase), () =>
                {
                    _showPassphrase = !_showPassphrase;
                    Rebuild();
                }, false),
                Ui.Button(T.Get(L.Copy) + " " + T.Get(L.Passphrase), () => _ = CopyAsync(App.Passphrase), false)),
            Ui.Label(App.IsConnected ? T.Get(L.Connected) : T.Get(L.Disconnected), 13, true,
                App.IsConnected ? Ui.Primary : Ui.Danger));

        var passphraseEntry = Ui.Entry(T.Get(L.Passphrase));
        var entryPointEntry = Ui.Entry(T.Get(L.EntryPoint), settings.EntryPoint);
        var identityActions = Ui.Card(
            Ui.Label(T.Get(L.EntryPoint), 17, true),
            entryPointEntry,
            Ui.Button(T.Get(L.Connect), () => _ = ReconnectAsync(entryPointEntry.Text)),
            Ui.Caption(T.Get(L.Passphrase)), passphraseEntry,
            Ui.Button(T.Get(L.RecoverWithPassphrase),
                () => _ = RecoverAsync(entryPointEntry.Text, passphraseEntry.Text, nameEntry.Text), false),
            Ui.Button(T.Get(L.GenerateNewIdentity),
                () => _ = GenerateAsync(entryPointEntry.Text, nameEntry.Text), false));

        var smtpHost = Ui.Entry("smtp.example.com", settings.SmtpHost);
        var smtpPort = Ui.Entry("587", settings.SmtpPort.ToString(), true);
        var smtpUser = Ui.Entry("user", settings.SmtpUser);
        var smtpPassword = Ui.Entry(T.Get(L.Passphrase));
        var smtpFrom = Ui.Entry("from@example.com", settings.FromAddress);
        var channels = Ui.Card(
            Ui.Label(T.Get(L.Notifications), 17, true),
            SwitchRow(T.Get(L.PushEnabled), settings.Notifications.PushEnabled, value =>
            {
                settings.Notifications.PushEnabled = value;
                App.Service.SaveSettings();
            }),
            SwitchRow(T.Get(L.EmailEnabled), settings.Notifications.EmailEnabled, value =>
            {
                settings.Notifications.EmailEnabled = value;
                App.Service.SaveSettings();
            }),
            SwitchRow(T.Get(L.InAppEnabled), settings.Notifications.InAppEnabled, value =>
            {
                settings.Notifications.InAppEnabled = value;
                App.Service.SaveSettings();
            }),
            Ui.Caption(T.Get(L.EmailCadence)), CadencePicker(),
            Ui.Caption("SMTP"), smtpHost, smtpPort, smtpUser, smtpPassword,
            Ui.Caption(T.Get(L.EmailEnabled) + " → from"), smtpFrom,
            Ui.Button(T.Get(L.Save), () => _ = SaveSmtpAsync(smtpHost, smtpPort, smtpUser, smtpPassword, smtpFrom), false));

        var voiceMax = Ui.Entry("30", settings.VoiceNoteMaxSeconds.ToString(), true);
        var behaviour = Ui.Card(
            Ui.Label(T.Get(L.Settings), 17, true),
            SwitchRow(T.Get(L.ReputationVisible), settings.ReputationVisibleToTeam, value =>
            {
                settings.ReputationVisibleToTeam = value;
                App.Service.SaveSettings();
            }),
            Ui.Caption(T.Get(L.VoiceNote) + " (s)"), voiceMax,
            Ui.Button(T.Get(L.Save), () =>
            {
                if (int.TryParse(voiceMax.Text, out var seconds))
                {
                    settings.VoiceNoteMaxSeconds = Math.Max(0, seconds);
                    App.Service.SaveSettings();
                }
            }, false),
            Ui.Button(T.Get(L.Reputation), () => Navigate(new ReputationPage(null)), false),
            Ui.Button(T.Get(L.Restore) + " (" + T.Get(L.Backup) + ")", () =>
            {
                var sent = App.Service.RequestSync();
                _ = Alert(sent.ToString());
            }, false),
            Ui.Button(T.Get(L.Logout), () => _ = LogoutAsync(), false),
            Ui.Button(T.Get(L.Delete), () => _ = DeleteAsync(), false));

        var about = Ui.Card(
            Ui.Label(T.Get(L.About), 17, true),
            Ui.Caption(T.Get(L.AppName) + " · " + T.Get(L.Version) + " " + AppInfo.Current.VersionString),
            Ui.Caption("Router: " + settings.EntryPoint));

        return Scroll(
            Ui.Label(T.Get(L.Settings), 24, true),
            identity,
            identityActions,
            ContactCardView(),
            LanguageCard(),
            ModeCard(),
            channels,
            behaviour,
            about);
    }

    private View ContactCardView()
    {
        var me = App.Service.State.Me;
        var code = ContactCard.Create(App.Service.MeId, me?.DisplayName, me?.PublicKey);
        var known = new VerticalStackLayout { Spacing = 2 };
        var contacts = App.Service.Contacts();
        if (contacts.Count == 0)
            known.Children.Add(Ui.Caption("—"));
        foreach (var contact in contacts)
            known.Children.Add(Ui.Caption((contact.DisplayName ?? contact.UserId) + " · " + Shorten(contact.PublicKey)));

        return Ui.Card(
            Ui.Label(T.Get(L.MyContact), 17, true),
            Ui.Caption(T.Get(L.ContactCode)),
            Ui.Label(code, 10),
            QrImage(code),
            Ui.Row(
                Ui.Button(T.Get(L.Copy), () => _ = CopyAsync(code), false),
                Ui.Button(T.Get(L.Share), () => _ = ShareTextAsync(code), false)),
            Ui.Button(T.Get(L.AddContact), () => _ = AddContactAsync(), false),
            Ui.Caption(T.Get(L.KnownContacts)),
            known);
    }

    private static View QrImage(string text)
    {
        using var generator = new QRCodeGenerator();
        var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(8);
        return new Image
        {
            Source = ImageSource.FromStream(() => new MemoryStream(png)),
            HeightRequest = 200,
            WidthRequest = 200,
            HorizontalOptions = LayoutOptions.Center
        };
    }

    private async Task ShareTextAsync(string text) =>
        await Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = T.Get(L.MyContact) });

    private async Task AddContactAsync()
    {
        var code = await ReadContactCodeAsync();
        if (string.IsNullOrWhiteSpace(code))
            return;

        try
        {
            App.Service.AddContact(ContactCard.Parse(code));
            await Alert(T.Get(L.ContactAdded));
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
    }

    /// <summary>
    /// Asks how to read the contact code: with the camera, where the platform has a handler, or by
    /// pasting the text.
    /// </summary>
    private async Task<string> ReadContactCodeAsync()
    {
        if (!ScanPage.IsSupported)
            return await Prompt(T.Get(L.AddContact), T.Get(L.ContactCode), T.Get(L.Save), T.Get(L.Cancel));

        var scan = T.Get(L.ScanQr);
        var paste = T.Get(L.PasteCode);
        var choice = await Choose(T.Get(L.AddContact), T.Get(L.Cancel), null, scan, paste);
        if (choice == scan)
            return await ScanPage.ScanAsync(Navigation);
        if (choice == paste)
            return await Prompt(T.Get(L.AddContact), T.Get(L.ContactCode), T.Get(L.Save), T.Get(L.Cancel));
        return null;
    }

    private View LanguageCard()
    {
        var languages = Localizer.SupportedLanguages.ToList();
        var index = languages.IndexOf(App.Service.State.Settings.Language);
        var picker = Ui.Picker(languages.Select(Localizer.DisplayName), index < 0 ? 0 : index, selected =>
        {
            var language = languages[selected];
            if (language == App.Service.State.Settings.Language)
                return;
            App.SetLanguage(language);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (Shell.Current is AppShell shell)
                    shell.Build();
            });
        });
        return Ui.Card(Ui.Label(T.Get(L.Language), 17, true), picker);
    }

    private View ModeCard()
    {
        var employee = App.Service.Mode == UserMode.Employee;
        var pin = Ui.Entry(T.Get(L.SetPin), null, true);
        var exitPin = Ui.Entry(T.Get(L.EnterPin), null, true);

        var children = new List<View>
        {
            Ui.Label(T.Get(L.DeviceMode), 17, true),
            Ui.Label(employee ? T.Get(L.EmployeeMode) : T.Get(L.BossMode), 15, true, Ui.Primary),
            Ui.Label(T.Get(L.EmployeeModeHint), 12, false, Ui.Muted)
        };
        if (employee)
        {
            children.Add(Ui.Caption(T.Get(L.EnterPin)));
            children.Add(exitPin);
            children.Add(Ui.Button(T.Get(L.BossMode), () => _ = ExitEmployeeModeAsync(exitPin), false));
        }
        else
        {
            children.Add(Ui.Caption(T.Get(L.SetPin)));
            children.Add(pin);
            children.Add(Ui.Row(
                Ui.Button(T.Get(L.Save), () => _ = SavePinAsync(pin), false),
                Ui.Button(T.Get(L.EmployeeMode), () => _ = EnterEmployeeModeAsync(), false)));
        }

        return Ui.Card(children.ToArray());
    }

    private async Task SavePinAsync(Entry pin)
    {
        try
        {
            App.Service.SetPin(pin.Text);
            await Alert(T.Get(L.PinSet));
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
    }

    private async Task EnterEmployeeModeAsync()
    {
        try
        {
            App.Service.SetMode(UserMode.Employee);
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
    }

    private async Task ExitEmployeeModeAsync(Entry pin)
    {
        try
        {
            App.Service.ExitEmployeeMode(pin.Text);
            await Alert(T.Get(L.BossMode));
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
    }

    private View CadencePicker()
    {
        var values = new[]
        {
            EmailCadence.Every10Minutes, EmailCadence.Every30Minutes, EmailCadence.EveryHour,
            EmailCadence.Every6Hours, EmailCadence.Every12Hours, EmailCadence.Every24Hours, EmailCadence.Disabled
        };
        var labels = new[]
        {
            T.Get(L.Cadence10m), T.Get(L.Cadence30m), T.Get(L.Cadence1h), T.Get(L.Cadence6h),
            T.Get(L.Cadence12h), T.Get(L.Cadence24h), T.Get(L.CadenceOff)
        };
        var current = Array.IndexOf(values, App.Service.State.Settings.Notifications.EmailCadence);
        return Ui.Picker(labels, current < 0 ? 2 : current, index =>
        {
            App.Service.State.Settings.Notifications.EmailCadence = values[index];
            App.Service.SaveSettings();
        });
    }

    private View SwitchRow(string text, bool value, Action<bool> onChanged)
    {
        var label = Ui.Label(text, 14);
        var toggle = new Switch { IsToggled = value, OnColor = Ui.Primary, HorizontalOptions = LayoutOptions.End };
        toggle.Toggled += (_, e) => onChanged(e.Value);
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(label, 0, 0);
        grid.Add(toggle, 1, 0);
        return grid;
    }

    private async Task ReconnectAsync(string entryPoint)
    {
        if (!App.IsConfigured)
        {
            await Alert(T.Get(L.IdentityTitle));
            return;
        }

        try
        {
            await App.ConnectAsync(entryPoint, App.Passphrase, App.Service.State.Me?.DisplayName);
            Rebuild();
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private async Task RecoverAsync(string entryPoint, string passphrase, string displayName)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            await Alert(T.Get(L.ErrorDisplayNameRequired));
            return;
        }

        try
        {
            await App.ConnectAsync(entryPoint, passphrase, name);
            await Alert(T.Get(L.IdentityCreated));
            Rebuild();
        }
        catch (DomainException exception)
        {
            await Alert(T.GetError(exception));
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private async Task GenerateAsync(string entryPoint, string displayName)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            await Alert(T.Get(L.ErrorDisplayNameRequired));
            return;
        }

        if (!await Confirm(T.Get(L.GenerateNewIdentity) + "? " + T.Get(L.Delete) + "?"))
            return;
        App.DeleteLocalData();
        try
        {
            await App.ConnectAsync(entryPoint, null, name);
            Rebuild();
        }
        catch (Exception exception)
        {
            await Alert(exception.Message);
        }
    }

    private async Task SaveNameAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return;
        if (await Guard(() => App.SetDisplayName(name)))
            await Alert(T.Get(L.Saved));
    }

    private async Task SaveSmtpAsync(Entry host, Entry port, Entry user, Entry password, Entry from)
    {
        var settings = App.Service.State.Settings;
        settings.SmtpHost = host.Text?.Trim();
        if (int.TryParse(port.Text, out var portNumber))
            settings.SmtpPort = portNumber;
        settings.SmtpUser = user.Text?.Trim();
        settings.FromAddress = from.Text?.Trim();
        if (!string.IsNullOrEmpty(password.Text))
            await App.SetSmtpPasswordAsync(password.Text);
        App.Service.SaveSettings();
        await Alert(T.Get(L.Saved));
    }

    private async Task CopyAsync(string value)
    {
        if (string.IsNullOrEmpty(value))
            return;
        await Clipboard.Default.SetTextAsync(value);
        await Alert(T.Get(L.Copied));
    }

    private async Task LogoutAsync()
    {
        if (!await Confirm(T.Get(L.Logout) + "?"))
            return;
        App.Logout();
        Rebuild();
    }

    private async Task DeleteAsync()
    {
        if (!await Confirm(T.Get(L.Delete) + "?"))
            return;
        App.DeleteLocalData();
        Rebuild();
    }

    private static string Shorten(string value) =>
        string.IsNullOrEmpty(value) ? "—" : value.Length <= 24 ? value : value[..24] + "…";
}
