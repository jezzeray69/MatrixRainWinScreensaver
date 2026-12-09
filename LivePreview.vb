Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms

Friend NotInheritable Class LivePreview
    Inherits Control
    Private config As New SaverSettings()
    Private surface As WglSurface
    Private renderer As RainRenderer
    Private ReadOnly frameTimer As New Global.System.Windows.Forms.Timer With {.Interval = 8}
    Private ReadOnly clock As New Stopwatch()
    Private lastFrame As Double = -1
    Private dirty As Boolean = True
    Private paused As Boolean
    Private failure As String

    Public Sub New()
        BackColor = Color.Black
        TabStop = False
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.Opaque, True)
        AddHandler frameTimer.Tick, AddressOf RenderFrame
    End Sub

    Protected Overrides ReadOnly Property CreateParams As CreateParams
        Get
            Dim cp = MyBase.CreateParams
            cp.ClassStyle = cp.ClassStyle Or &H20 ' CS_OWNDC
            Return cp
        End Get
    End Property

    Public Sub SetSettings(value As SaverSettings)
        config = value.Snapshot()
        dirty = True
    End Sub

    Public Sub PausePreview(value As Boolean)
        paused = value
        If value Then
            frameTimer.Stop()
            clock.Stop()
        ElseIf renderer IsNot Nothing AndAlso failure Is Nothing AndAlso Not IsDisposed Then
            clock.Start()
            frameTimer.Start()
        End If
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        If DesignMode Then Return
        Try
            failure = Nothing
            surface = New WglSurface(Handle, config.VSync)
            renderer = New RainRenderer(config)
            dirty = False
            lastFrame = -1
            clock.Restart()
            If Not paused Then frameTimer.Start()
        Catch ex As Exception
            ReportFailure(ex)
        End Try
    End Sub

    Private Sub RenderFrame(sender As Object, e As EventArgs)
        If paused OrElse renderer Is Nothing OrElse Not Visible OrElse ClientSize.Width < 1 OrElse ClientSize.Height < 1 Then Return
        Dim t = clock.Elapsed.TotalSeconds
        If Not dirty AndAlso t - lastFrame < 1.0 / config.FPS Then Return
        Try
            surface.MakeCurrent()
            If dirty Then
                renderer.UpdateSettings(config)
                surface.SetVSync(config.VSync)
                dirty = False
            End If
            renderer.Draw(ClientSize.Width, ClientSize.Height, CSng(t))
            surface.Present()
            lastFrame = t
        Catch ex As Exception
            ReportFailure(ex)
        End Try
    End Sub

    Private Sub ReportFailure(ex As Exception)
        frameTimer.Stop()
        failure = "Live preview unavailable. Check the OpenGL driver." & Environment.NewLine & ex.Message
        ReleaseRenderer()
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        If renderer IsNot Nothing Then Return
        e.Graphics.Clear(Color.Black)
        If failure IsNot Nothing Then
            TextRenderer.DrawText(e.Graphics, failure, Font, ClientRectangle, Color.LightGray, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.WordBreak)
        End If
    End Sub

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
    End Sub

    Private Sub ReleaseRenderer()
        Try
            If surface IsNot Nothing Then surface.MakeCurrent()
            If renderer IsNot Nothing Then renderer.Dispose()
        Catch
            ' Context may already have been lost; deleting it releases its resources.
        Finally
            renderer = Nothing
            If surface IsNot Nothing Then surface.Dispose()
            surface = Nothing
        End Try
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        frameTimer.Stop()
        clock.Stop()
        ReleaseRenderer()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            frameTimer.Stop()
            ReleaseRenderer()
        End If
        MyBase.Dispose(disposing)
        If disposing Then frameTimer.Dispose()
    End Sub
End Class
