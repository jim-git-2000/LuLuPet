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
    private readonly System.Windows.Threading.DispatcherTimer _holdTimer = new() { Interval = PetInteractions.Hold };
    private readonly System.Windows.Threading.DispatcherTimer _clickTimer = new();
    private PetAction? _hit;
    private bool _hugged;

    private void InitializeGestures()
    {
        _clickTimer.Tick += (_, _) =>
        {
            _clickTimer.Stop();
            HandlePetClick(_hit);
        };
        _holdTimer.Tick += (_, _) =>
        {
            _holdTimer.Stop();
            if (!_isPotentialDrag || _isDraggingWindow || Mouse.LeftButton != MouseButtonState.Pressed) return;
            _hugged = true;
            Respond(PetAction.Hug, "hug");
        };
    }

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

        var doubleClick = _clickTimer.IsEnabled && e.ClickCount >= 2;
        _clickTimer.Stop();
        StopScreenLap();
        var onPet = PetImage.IsMouseOver;
        if (doubleClick && onPet)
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
        if (_isPotentialDrag)
        {
            _movement.Pause();
            if (onPet)
            {
                var point = e.GetPosition(PetImage);
                _hit = PetInteractions.Hit(point.X, point.Y, PetImage.ActualWidth, PetImage.ActualHeight, PetImage.IsMirrored);
                _holdTimer.Start();
            }
        }
        ScheduleStateTick();
        e.Handled = true;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        if (e.Handled || !PetImage.IsMouseOver || _isPotentialDrag) return;
        _clickTimer.Stop();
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
            if (Math.Abs(dx) < PetInteractions.DragThreshold && Math.Abs(dy) < PetInteractions.DragThreshold) return;
            _holdTimer.Stop();
            if (_hugged) return;
            _isDraggingWindow = true;
            _interactionTimer.Stop();
            TryPlay(PetAction.Drag);
            if (!_reminderVisible) ShowSpeech(Line(PetAction.Drag));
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
        var click = !_isDraggingWindow && !_hugged && _dragStartedOnPet;
        CancelDrag(land: _isDraggingWindow);
        if (click)
        {
            _clickTimer.Interval = TimeSpan.FromMilliseconds(System.Windows.Forms.SystemInformation.DoubleClickTime);
            _clickTimer.Start();
        }
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_isPotentialDrag && !IsMouseCaptured) CancelDrag();
    }

    private void CancelDrag(bool land = false)
    {
        _clickTimer.Stop();
        _holdTimer.Stop();
        _hugged = false;
        if (!_isPotentialDrag) return;
        var dragged = _isDraggingWindow;
        _isPotentialDrag = _isDraggingWindow = _dragStartedOnPet = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        if (dragged)
        {
            SaveWindowPosition();
            if (land && TryPlay(PetAction.Land))
            {
                RecordInteraction("land", _reminderVisible ? null : ShowSpeech(Line(PetAction.Land)));
                StartInteractionTimer();
                return;
            }
            PlayStateAnimation();
        }

        if (!_interactionTimer.IsEnabled && _stateMachine.CurrentState == PetState.Walk) _movement.Resume();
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
