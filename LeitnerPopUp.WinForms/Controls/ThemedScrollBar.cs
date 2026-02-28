using System.ComponentModel;

namespace LeitnerPopUp.WinForms.Controls;

public sealed class ThemedScrollBar : Control
{
    private const int MinThumbSize = 28;

    private int _minimum;
    private int _maximum = 100;
    private int _value;
    private int _largeChange = 10;
    private int _smallChange = 1;
    private bool _darkMode;
    private Orientation _orientation = Orientation.Vertical;
    private bool _isDragging;
    private int _dragOffset;

    public event EventHandler? ValueChanged;

    public ThemedScrollBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint, true);

        Width = 12;
        Height = 12;
        Cursor = Cursors.Hand;
    }

    [DefaultValue(false)]
    public bool DarkMode
    {
        get => _darkMode;
        set
        {
            if (_darkMode == value)
            {
                return;
            }

            _darkMode = value;
            Invalidate();
        }
    }

    [DefaultValue(typeof(Orientation), nameof(Orientation.Vertical))]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation == value)
            {
                return;
            }

            _orientation = value;
            Invalidate();
        }
    }

    [DefaultValue(0)]
    public int Minimum
    {
        get => _minimum;
        set
        {
            _minimum = value;
            if (_maximum < _minimum)
            {
                _maximum = _minimum;
            }

            Value = _value;
            Invalidate();
        }
    }

    [DefaultValue(100)]
    public int Maximum
    {
        get => _maximum;
        set
        {
            _maximum = Math.Max(_minimum, value);
            Value = _value;
            Invalidate();
        }
    }

    [DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, _minimum, _maximum);
            if (_value == clamped)
            {
                return;
            }

            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [DefaultValue(10)]
    public int LargeChange
    {
        get => _largeChange;
        set
        {
            _largeChange = Math.Max(1, value);
            Invalidate();
        }
    }

    [DefaultValue(1)]
    public int SmallChange
    {
        get => _smallChange;
        set => _smallChange = Math.Max(1, value);
    }

    public void SetRange(int minimum, int maximum, int largeChange, int smallChange = 1)
    {
        _minimum = minimum;
        _maximum = Math.Max(minimum, maximum);
        _largeChange = Math.Max(1, largeChange);
        _smallChange = Math.Max(1, smallChange);
        Value = _value;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var trackRect = ClientRectangle;
        if (trackRect.Width <= 0 || trackRect.Height <= 0)
        {
            return;
        }

        using var trackBrush = new SolidBrush(_darkMode ? Color.FromArgb(44, 44, 44) : Color.FromArgb(236, 239, 244));
        e.Graphics.FillRectangle(trackBrush, trackRect);

        if (!Enabled || _maximum <= _minimum)
        {
            return;
        }

        var thumbRect = GetThumbRectangle();
        var thumbColor = _darkMode ? Color.FromArgb(96, 125, 139) : Color.FromArgb(120, 144, 156);
        using var thumbBrush = new SolidBrush(thumbColor);
        using var borderPen = new Pen(_darkMode ? Color.FromArgb(69, 90, 100) : Color.FromArgb(144, 164, 174));

        e.Graphics.FillRectangle(thumbBrush, thumbRect);
        e.Graphics.DrawRectangle(borderPen, thumbRect);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        var thumb = GetThumbRectangle();
        if (thumb.Contains(e.Location))
        {
            _isDragging = true;
            _dragOffset = _orientation == Orientation.Vertical ? e.Y - thumb.Top : e.X - thumb.Left;
            Capture = true;
            return;
        }

        var delta = _orientation == Orientation.Vertical
            ? (e.Y < thumb.Top ? -LargeChange : LargeChange)
            : (e.X < thumb.Left ? -LargeChange : LargeChange);

        Value += delta;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isDragging || !Enabled)
        {
            return;
        }

        var trackLength = _orientation == Orientation.Vertical ? Height : Width;
        var thumbLength = _orientation == Orientation.Vertical ? GetThumbRectangle().Height : GetThumbRectangle().Width;
        var movable = Math.Max(1, trackLength - thumbLength);

        var coord = (_orientation == Orientation.Vertical ? e.Y : e.X) - _dragOffset;
        coord = Math.Clamp(coord, 0, movable);

        var ratio = coord / (float)movable;
        Value = _minimum + (int)Math.Round((_maximum - _minimum) * ratio);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _isDragging = false;
        Capture = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!Enabled)
        {
            return;
        }

        Value += e.Delta > 0 ? -SmallChange : SmallChange;
    }

    private Rectangle GetThumbRectangle()
    {
        var trackLength = _orientation == Orientation.Vertical ? Height : Width;
        var trackThickness = _orientation == Orientation.Vertical ? Width : Height;
        var range = Math.Max(1, (_maximum - _minimum) + _largeChange);
        var thumbLength = Math.Clamp((int)Math.Round(trackLength * (_largeChange / (float)range)), MinThumbSize, trackLength);
        var movable = Math.Max(1, trackLength - thumbLength);

        var ratio = _maximum == _minimum
            ? 0F
            : (_value - _minimum) / (float)(_maximum - _minimum);
        var offset = (int)Math.Round(movable * ratio);

        return _orientation == Orientation.Vertical
            ? new Rectangle(0, offset, trackThickness - 1, thumbLength)
            : new Rectangle(offset, 0, thumbLength, trackThickness - 1);
    }
}
