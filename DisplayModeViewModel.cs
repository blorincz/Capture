using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CaptureGame;

public class DisplayModeViewModel : INotifyPropertyChanged
{
    private BlockDisplayMode _currentMode = BlockDisplayMode.PETSCII;

    public BlockDisplayMode CurrentMode
    {
        get => _currentMode;
        set
        {
            if (_currentMode != value)
            {
                _currentMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsPetsciiMode));
                OnPropertyChanged(nameof(IsModernMode));
            }
        }
    }

    public bool IsPetsciiMode
    {
        get => CurrentMode == BlockDisplayMode.PETSCII;
        set
        {
            if (value) CurrentMode = BlockDisplayMode.PETSCII;
        }
    }

    public bool IsModernMode
    {
        get => CurrentMode == BlockDisplayMode.Modern;
        set
        {
            if (value) CurrentMode = BlockDisplayMode.Modern;
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}