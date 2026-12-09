Imports System.Drawing
Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Public Class RainForm
    Inherits Form
    <StructLayout(LayoutKind.Sequential)>
    Private Structure NativeRect
        Public Left, Top, Right, Bottom As Integer
    End Structure
    <DllImport("user32.dll")>
    Private Shared Function GetClientRect(hwnd As IntPtr, ByRef rect As NativeRect) As Boolean
    End Function
    <DllImport("user32.dll")>
    Private Shared Function IsWindow(hwnd As IntPtr) As Boolean
    End Function
    Private ReadOnly config As SaverSettings
    Private ReadOnly saver As Boolean
    Private ReadOnly previewParent As IntPtr
    Private renderer As RainRenderer
    Private surface As WglSurface
    Private ReadOnly clock As New Stopwatch()
    Private ReadOnly frameTimer As New Global.System.Windows.Forms.Timer With {.Interval = 1}
    Private lastFrame As Double = -1
    Private mouseOrigin As Point
    Private cursorHidden As Boolean
    Public Sub New(settings As SaverSettings, fullscreen As Boolean, parent As IntPtr, bounds As Rectangle)
        config = settings : saver = fullscreen : previewParent = parent
        Text = "Matrix Rain"
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        StartPosition = FormStartPosition.Manual
        BackColor = Color.Black
        KeyPreview = True
        If saver Then
            Me.Bounds = bounds : TopMost = True
        Else
            Dim r As NativeRect
            GetClientRect(parent, r)
            Me.Bounds = New Rectangle(0, 0, Math.Max(1, r.Right), Math.Max(1, r.Bottom))
        End If
        SetStyle(ControlStyles.Opaque Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.StandardClick Or ControlStyles.StandardDoubleClick, True)
        AddHandler frameTimer.Tick, AddressOf RenderFrame
    End Sub
    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim cp = MyBase.CreateParams
            cp.ClassStyle = cp.ClassStyle Or &H20 Or &H8 
            If previewParent <> IntPtr.Zero Then
                cp.Parent = previewParent
                cp.Style = (cp.Style And Not &H80000000) Or &H40000000
            End If
            Return cp
        End Get
    End Property
    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Try
            surface = New WglSurface(Handle, config.VSync)
            renderer = New RainRenderer(config)
            If saver Then
                Cursor.Hide() : cursorHidden = True : mouseOrigin = Cursor.Position
            End If
            clock.Start()
            RenderFrame(Me, EventArgs.Empty)
            If Not IsDisposed AndAlso Not Disposing Then frameTimer.Start()
        Catch ex As Exception
            Fail(ex)
        End Try
    End Sub
    Private Sub RenderFrame(sender As Object, e As EventArgs)
        If previewParent <> IntPtr.Zero Then
            Dim r As NativeRect
            If Not IsWindow(previewParent) OrElse Not GetClientRect(previewParent, r) Then
                Close() : Return
            End If
            Dim previewSize = New Size(Math.Max(1, r.Right), Math.Max(1, r.Bottom))
            If ClientSize <> previewSize Then ClientSize = previewSize
        End If
        Dim t = clock.Elapsed.TotalSeconds
        If saver AndAlso config.ExitMode = SaverExitMode.MouseMove AndAlso t > 0.5 Then
            Dim p = Cursor.Position
            If Math.Abs(p.X - mouseOrigin.X) >= config.MouseThreshold OrElse Math.Abs(p.Y - mouseOrigin.Y) >= config.MouseThreshold Then
                Close() : Return
            End If
        End If
        If renderer Is Nothing OrElse t - lastFrame < 1.0 / config.FPS Then Return
        lastFrame = t
        Try
            surface.MakeCurrent()
            renderer.Draw(ClientSize.Width, ClientSize.Height, CSng(t))
            surface.Present()
        Catch ex As Exception
            Fail(ex)
        End Try
    End Sub
    Private Sub Fail(ex As Exception)
        frameTimer.Stop()
        Try
            Dim folder = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MatrixRainVB")
            IO.Directory.CreateDirectory(folder)
            IO.File.WriteAllText(IO.Path.Combine(folder, "error.log"), ex.ToString())
        Catch
        End Try
        Close()
    End Sub
    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
    End Sub
    Protected Overrides Sub OnPaint(e As PaintEventArgs)
    End Sub
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If saver AndAlso config.ExitMode = SaverExitMode.KeyPress Then
            Close()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function
    Protected Overrides Function ProcessDialogKey(keyData As Keys) As Boolean
        If saver AndAlso config.ExitMode = SaverExitMode.KeyPress Then
            Close()
            Return True
        End If
        Return MyBase.ProcessDialogKey(keyData)
    End Function
    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If saver AndAlso config.ExitMode = SaverExitMode.KeyPress Then
            e.Handled = True
            Close()
        End If
    End Sub
    Protected Overrides Sub OnMouseDoubleClick(e As MouseEventArgs)
        MyBase.OnMouseDoubleClick(e)
        If saver AndAlso config.ExitMode = SaverExitMode.DoubleClick Then Close()
    End Sub
    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        frameTimer.Stop() : frameTimer.Dispose()
        If cursorHidden Then Cursor.Show()
        Try
            If surface IsNot Nothing Then surface.MakeCurrent()
            If renderer IsNot Nothing Then renderer.Dispose()
        Finally
            If surface IsNot Nothing Then surface.Dispose()
            MyBase.OnFormClosed(e)
        End Try
    End Sub
End Class
