using System.Diagnostics;
using System.IO;
using LuluPet.Core.Behavior;
using LuluPet.Core.Storage;

namespace LuluPet.App;

public partial class MainWindow
{
    private readonly BackgroundWriter<Action> _databaseWrites = new(write => write());
    private readonly BackgroundWriter<Action> _settingsWrites = new(write => write(), latestOnly: true);

    private void RestoreWindowPosition()
    {
        Left = _settings.Window.Left;
        Top = _settings.Window.Top;
        _movement.Clamp();
    }

    private void SaveWindowPosition()
    {
        _movement.Clamp();
        _settings.Window.Left = Left;
        _settings.Window.Top = Top;
        SaveSettings();
        SavePetStatus();
    }

    private void InitializeStorage()
    {
        try
        {
            var databaseExists = File.Exists(_petRepository.DatabasePath);
            _petRepository.Initialize();

            if (databaseExists)
            {
                var status = _petRepository.LoadStatus();
                if (double.IsFinite(status.WindowLeft)) _settings.Window.Left = status.WindowLeft;
                if (double.IsFinite(status.WindowTop)) _settings.Window.Top = status.WindowTop;
                _initialPetState = Enum.TryParse<PetState>(status.State, ignoreCase: true, out var savedState)
                    && Enum.IsDefined(savedState)
                    && (savedState != PetState.Walk || _settings.Interaction.WalkMode)
                    ? savedState
                    : PetState.Idle;
            }
            else
            {
                _petRepository.SaveStatus(new PetStatus(
                    PetState.Idle.ToString(),
                    _settings.Window.Left,
                    _settings.Window.Top,
                    DateTimeOffset.UtcNow));
            }

            Debug.WriteLine($"LuluPet database: {_petRepository.DatabasePath}");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Failed to initialize LuluPet database: {exception.Message}");
        }
    }

    private void SavePetStatus()
    {
        var snapshot = new PetStatus(_stateMachine.CurrentState.ToString(), Left, Top, DateTimeOffset.UtcNow);
        _databaseWrites.Enqueue(() => _petRepository.SaveStatus(snapshot));
    }

    private void RecordInteraction(string interactionType, string? message)
    {
        var interaction = new PetInteraction(interactionType, message,
            PetImage.Motion?.Action.ToString() ?? _stateMachine.CurrentState.ToString(),
            Left, Top, DateTimeOffset.UtcNow);
        _databaseWrites.Enqueue(() => _petRepository.RecordInteraction(interaction));
    }

    private void ScheduleSettingsSave()
    {
        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }

    private void SaveSettings()
    {
        _settingsSaveTimer.Stop();
        _settingsWrites.Enqueue(_settingsStore.PrepareSave(_settings));
    }
}
