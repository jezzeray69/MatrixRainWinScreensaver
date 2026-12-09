Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Friend NotInheritable Class ColorSwatch
    Inherits Button
    Private value As Color
    Public Event ColorChanged As EventHandler

    Public Sub New(initialColor As Color)
        value = initialColor
        Size = New Size(36, 30)
        FlatStyle = FlatStyle.Flat
        Cursor = Cursors.Hand
        AccessibleRole = AccessibleRole.PushButton
        UpdateAccessibility()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.AllPaintingInWmPaint, True)
    End Sub

    Public Property SelectedColor As Color
        Get
            Return value
        End Get
        Set(newValue As Color)
            If value.ToArgb() = newValue.ToArgb() Then Return
            value = newValue
            UpdateAccessibility()
            Invalidate()
            RaiseEvent ColorChanged(Me, EventArgs.Empty)
        End Set
    End Property

    Private Sub UpdateAccessibility()
        AccessibleDescription = $"Current color #{value.R:X2}{value.G:X2}{value.B:X2}. Opens the Windows color picker."
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        e.Graphics.Clear(If(Parent Is Nothing, SystemColors.Control, Parent.BackColor))
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim diameter = Math.Max(2, Math.Min(Width, Height) - 8)
        Dim r As New Rectangle((Width - diameter) \ 2, (Height - diameter) \ 2, diameter, diameter)
        Using fill As New SolidBrush(value), outline As New Pen(If(Focused, SystemColors.Highlight, SystemColors.ControlDarkDark), If(Focused, 2.0F, 1.0F))
            e.Graphics.FillEllipse(fill, r)
            e.Graphics.DrawEllipse(outline, r)
        End Using
        If Focused AndAlso ShowFocusCues Then ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle)
    End Sub
End Class
