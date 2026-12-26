namespace Wirasat.App;

/// <summary>
/// Base class for the self-drawn views. It handles double buffering and scrolling;
/// subclasses only measure their content (<see cref="Arrange"/>) and draw it (<see cref="Draw"/>).
/// </summary>
public abstract class CanvasControl : ScrollableControl
{
    protected CanvasControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable, true);
        AutoScroll = true;
        BackColor = Theme.Page;
    }

    /// <summary>Width available for content; room for a scroll bar is always reserved.</summary>
    protected int ContentWidth => Math.Max(200, Width - SystemInformation.VerticalScrollBarWidth);

    /// <summary>Lays out the content and returns the space it needs.</summary>
    protected abstract Size Arrange();

    protected abstract void Draw(Graphics g);

    protected void Rebuild()
    {
        var needed = Arrange();
        if (AutoScrollMinSize != needed) AutoScrollMinSize = needed;
        Invalidate();
    }

    /// <summary>Converts a mouse position into content coordinates.</summary>
    protected Point ToContent(Point mouse) =>
        new(mouse.X - AutoScrollPosition.X, mouse.Y - AutoScrollPosition.Y);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Rebuild();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Theme.Smooth(e.Graphics);
        e.Graphics.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
        Draw(e.Graphics);
    }

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        // The mouse wheel only scrolls the control that has focus. Do not steal focus
        // from a box the user is typing in.
        if (!UserIsTyping()) Focus();
    }

    private bool UserIsTyping()
    {
        Control? current = FindForm();
        while (current is ContainerControl { ActiveControl: not null } container)
            current = container.ActiveControl;
        return current is TextBoxBase { ReadOnly: false } or ComboBox or DataGridView { ReadOnly: false };
    }
}
