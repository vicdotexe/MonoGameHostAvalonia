using System.Diagnostics;

using Avalonia.Input;
using Microsoft.Xna.Framework.Input;
using MonoGame.Host;

namespace Avalonia.MonoGame.Virtuals;

public class VirtualMouse : IMouse
{
    private MouseState _mouseState;

    public MouseState GetState() => _mouseState;
    public void SetPosition(int x, int y) => _mouseState = new(x, y, (int)_scrollWheel, _leftButton, _middleButton,
        _rightButton, ButtonState.Released, ButtonState.Released);
        

    public void Capture()
    {
        _mouseState = new((int)Math.Round(_x), (int)Math.Round(_y), (int)_scrollWheel, _leftButton, _middleButton,
            _rightButton, ButtonState.Released, ButtonState.Released);
    }

    private readonly MonoGameControl _control;
    private double _x;
    private double _y;
    private double _scrollWheel;
    private ButtonState _leftButton;
    private ButtonState _rightButton;
    private ButtonState _middleButton;


    public VirtualMouse(MonoGameControl control)
    {
        _control = control;
        control.PointerMoved += Control_PointerMoved;
        control.PointerPressed += Control_PointerPressed;
        control.PointerWheelChanged += Control_PointerWheelChanged;
        control.PointerReleased += Control_PointerReleased;
        control.PointerCaptureLost += Control_PointerCaptureLost;
    }



    private void Control_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _leftButton = ButtonState.Released;
        _rightButton = ButtonState.Released;
        _middleButton = ButtonState.Released;
    }
    private void Control_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _leftButton = ButtonState.Released;
        _rightButton = ButtonState.Released;
        _middleButton = ButtonState.Released;
    }

    private void Control_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        _scrollWheel += e.Delta.Y;
    }

    private void Control_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPointProperties properties = e.GetCurrentPoint(_control).Properties;
        _leftButton = properties.IsLeftButtonPressed ? ButtonState.Pressed : ButtonState.Released;
        _rightButton = properties.IsRightButtonPressed ? ButtonState.Pressed : ButtonState.Released;
        _middleButton = properties.IsMiddleButtonPressed ? ButtonState.Pressed : ButtonState.Released;
    }

    private void Control_PointerMoved(object? sender, PointerEventArgs e)
    {
        (_x, _y) = e.GetCurrentPoint(_control).Position;
    }
}