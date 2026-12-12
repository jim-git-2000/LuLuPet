using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LuluPet.Core.Animation;
using LuluPet.Core.Behavior;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;

namespace LuluPet.App;

public partial class MainWindow
{
    private const double DragThreshold = 4;
    private Point _dragStartScreenPoint;
    private Point _dragStartWindow;
    private DpiScale _dragDpi;
    private bool _isPotentialDrag;
    private bool _isDraggingWindow;
    private bool _dragStartedOnPet;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (e.Handled || e.ButtonState != MouseButtonState.Pressed || ToolPanelHost.IsMouseOver) return;

        StopScreenLap();
        var onPet = PetImage.IsMouseOver;
        if (e.ClickCount >= 2 && onPet)
        {
            CancelDrag();
            HandlePetDoubleClick();
            e.Handled = true;
            return;
        }

        _dragStartScreenPoint = PointToScreen(e.GetPosition(this));
        _dragStartWindow = new Point(Left, Top);
        _dragDpi = VisualTreeHelper.GetDpi(this);
        _dragStartedOnPet = onPet;
        _isPotentialDrag = CaptureMouse();
        if (_isPotentialDrag) _movement.Pause();
        ScheduleStateTick();
        e.Handled = true;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled || !PetImage.IsMouseOver || _isPotentialDrag) return;
        TriggerEat();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isPotentialDrag) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            CancelDrag();
            return;
        }

        // PointToScreen is in physical pixels. Window.Left/Top and the threshold are in DIPs.
        var delta = PointToScreen(e.GetPosition(this)) - _dragStartScreenPoint;
        var dx = delta.X / _dragDpi.DpiScaleX;
        var dy = delta.Y / _dragDpi.DpiScaleY;
        if (!_isDraggingWindow)
        {
            if (Math.Abs(dx) < DragThreshold && Math.Abs(dy) < DragThreshold) return;
            _isDraggingWindow = true;
            _interactionTimer.Stop();
            TryPlay(PetAction.Drag);
        }

        var x = _dragStartWindow.X + dx;
        if (Math.Abs(x - Left) > 0.1) PetImage.SetFacing(x < Left);
        _movement.DragTo(x, _dragStartWindow.Y + dy);
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_isPotentialDrag) return;
        var click = !_isDraggingWindow && _dragStartedOnPet;
        CancelDrag();
        if (click) HandlePetClick();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_isPotentialDrag && !IsMouseCaptured) CancelDrag();
    }

    private void CancelDrag()
    {
        if (!_isPotentialDrag) return;
        var dragged = _isDraggingWindow;
        _isPotentialDrag = _isDraggingWindow = _dragStartedOnPet = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        if (dragged)
        {
            PlayStateAnimation();
            SaveWindowPosition();
        }

        if (_stateMachine.CurrentState == PetState.Walk) _movement.Resume();
        ScheduleStateTick();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.IsRepeat || _isPotentialDrag || Keyboard.Modifiers != ModifierKeys.None
            || _settings.Interaction.ClickThrough) return;

        switch (e.Key)
        {
            case Key.I: ForceState(PetState.Idle); break;
            case Key.W: ForceState(PetState.Walk); break;
            case Key.S: ForceState(PetState.Sleep); break;
            case Key.F: ToggleToolPanel(ToolPanelKind.Reminder); break;
            case Key.C: ToggleToolPanel(ToolPanelKind.Clipboard); break;
            case Key.D: ToggleToolPanel(ToolPanelKind.FileTransit); break;
            default: return;
        }

        e.Handled = true;
    }
}
