Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text.Json
Imports System.Windows.Forms

''' <summary>Native child window hosted by the Windows Screen Saver Settings monitor.</summary>
Friend NotInheritable Class SystemPreview
    Inherits NativeWindow
    Implements IDisposable

    <StructLayout(LayoutKind.Sequential)>
    Private Structure NativeRect
        Public Left, Top, Right, Bottom As Integer
    End Structure

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function GetClientRect(hwnd As IntPtr, ByRef rect As NativeRect) As Boolean
    End Function
    <DllImport("user32.dll")>
    Private Shared Function IsWindow(hwnd As IntPtr) As Boolean
    End Function
    <DllImport("user32.dll")>
    Private Shared Function IsWindowVisible(hwnd As IntPtr) As Boolean
    End Function
    <DllImport("user32.dll")>
    Private Shared Function GetParent(hwnd As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetWindowPos(hwnd As IntPtr, after As IntPtr, x As Integer, y As Integer, width As Integer, height As Integer, flags As UInteger) As Boolean
    End Function
    <DllImport("user32.dll")>
    Private Shared Function GetWindowDpiAwarenessContext(hwnd As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetThreadDpiAwarenessContext(value As IntPtr) As IntPtr
    End Function

    Private Const ChildVisibleClipped As Integer = &H56000000 ' WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS | WS_CLIPCHILDREN
    Private Const NoActivateShow As UInteger = &H50UI ' SWP_NOACTIVATE | SWP_SHOWWINDOW
    Private ReadOnly parentHwnd As IntPtr
    Private ReadOnly loopContext As ApplicationContext
    Private ReadOnly frameTimer As New Global.System.Windows.Forms.Timer With {.Interval = 8}
    Private ReadOnly clock As New Stopwatch()
    Private ReadOnly settingsFile As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MatrixRainVB", "settings.json")
    Private config As SaverSettings
    Private surface As WglSurface
    Private renderer As RainRenderer
    Private width, height As Integer
    Private lastFrame As Double = -1
    Private nextSettingsCheck As Double
    Private lastSettingsText As String
    Private stopping As Boolean
    Private disposed As Boolean

    Private Sub New(parent As IntPtr, settings As SaverSettings, context As ApplicationContext)
        parentHwnd = parent
        config = settings.Snapshot()
        loopContext = context
        AddHandler frameTimer.Tick, AddressOf RenderFrame
    End Sub

    Public Shared Sub Run(parent As IntPtr, settings As SaverSettings)
        If parent = IntPtr.Zero OrElse Not IsWindow(parent) Then
            WriteFailure(New ArgumentException("Missing or invalid Windows preview HWND."))
            Return
        End If
        ' Match the host DPI context before querying size or creating its child.
        ' Do not reparent a top-level WinForms window across processes.
        Dim previousDpi As IntPtr = IntPtr.Zero
        Try
            Dim hostDpi = GetWindowDpiAwarenessContext(parent)
            If hostDpi <> IntPtr.Zero Then previousDpi = SetThreadDpiAwarenessContext(hostDpi)
            Using context As New ApplicationContext()
                Using preview As New SystemPreview(parent, settings, context)
                    preview.Initialize()
                    If Not preview.stopping Then Application.Run(context)
                End Using
            End Using
        Catch ex As Exception
            WriteFailure(ex)
        Finally
            If previousDpi <> IntPtr.Zero Then SetThreadDpiAwarenessContext(previousDpi)
        End Try
    End Sub

    Private Sub Initialize()
        Dim r As NativeRect
        If Not GetClientRect(parentHwnd, r) Then Throw New Win32Exception()
        width = Math.Max(1, r.Right - r.Left)
        height = Math.Max(1, r.Bottom - r.Top)
        Dim cp As New CreateParams With {
            .Caption = "Matrix Rain preview",
            .Parent = parentHwnd,
            .X = 0, .Y = 0, .Width = width, .Height = height,
            .Style = ChildVisibleClipped,
            .ClassStyle = &H20 ' CS_OWNDC: stable OpenGL device context
        }
        CreateHandle(cp)
        If Handle = IntPtr.Zero OrElse GetParent(Handle) <> parentHwnd Then
            Throw New InvalidOperationException("Could not create a child of the Windows preview monitor.")
        End If
        If Not SetWindowPos(Handle, IntPtr.Zero, 0, 0, width, height, NoActivateShow) Then Throw New Win32Exception()
        surface = New WglSurface(Handle, config.VSync)
        renderer = New RainRenderer(config)
        clock.Start()
        RenderFrame(Me, EventArgs.Empty)
        If Not stopping Then frameTimer.Start()
    End Sub

    Private Sub RenderFrame(sender As Object, e As EventArgs)
        If stopping OrElse disposed Then Return
        Try
            Dim r As NativeRect
            If Not IsWindow(parentHwnd) OrElse Handle = IntPtr.Zero OrElse Not IsWindow(Handle) OrElse Not GetClientRect(parentHwnd, r) Then
                StopPreview()
                Return
            End If
            If GetParent(Handle) <> parentHwnd Then
                StopPreview()
                Return
            End If
            Dim w = r.Right - r.Left
            Dim h = r.Bottom - r.Top
            If w < 1 OrElse h < 1 OrElse Not IsWindowVisible(parentHwnd) Then Return
            If w <> width OrElse h <> height Then
                If Not SetWindowPos(Handle, IntPtr.Zero, 0, 0, w, h, NoActivateShow) Then Throw New Win32Exception()
                width = w : height = h
                lastFrame = -1
            End If
            Dim t = clock.Elapsed.TotalSeconds
            surface.MakeCurrent()
            If t >= nextSettingsCheck Then
                nextSettingsCheck = t + 1.0
                RefreshSettings()
            End If
            If t - lastFrame < 1.0 / config.FPS Then Return
            renderer.Draw(width, height, CSng(t))
            surface.Present()
            lastFrame = t
        Catch ex As Exception
            WriteFailure(ex)
            StopPreview()
        End Try
    End Sub

    ' The Control Panel may keep /p alive while its Settings dialog saves changes.
    ' Only valid, saved JSON is applied; a partial write is retried on the next check.
    Private Sub RefreshSettings()
        Dim json As String
        Dim updated As SaverSettings
        Try
            If Not File.Exists(settingsFile) Then Return
            json = File.ReadAllText(settingsFile)
            If String.Equals(json, lastSettingsText, StringComparison.Ordinal) Then Return
            updated = JsonSerializer.Deserialize(Of SaverSettings)(json)
            If updated Is Nothing Then Return
            updated.Normalize()
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            Return
        End Try
        renderer.UpdateSettings(updated)
        surface.SetVSync(updated.VSync)
        config = updated
        lastSettingsText = json
        lastFrame = -1
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        Select Case m.Msg
            Case &H14 ' WM_ERASEBKGND: OpenGL owns the client area.
                m.Result = New IntPtr(1)
                Return
            Case &H21 ' WM_MOUSEACTIVATE: never take focus from Control Panel.
                m.Result = New IntPtr(3) ' MA_NOACTIVATE
                Return
            Case &H2 ' WM_DESTROY: release GL before the HWND disappears.
                StopPreview()
        End Select
        MyBase.WndProc(m)
    End Sub

    Private Sub StopPreview()
        If stopping Then Return
        stopping = True
        frameTimer.Stop()
        clock.Stop()
        ReleaseRenderer()
        loopContext.ExitThread()
    End Sub

    Private Sub ReleaseRenderer()
        Try
            If surface IsNot Nothing Then surface.MakeCurrent()
            If renderer IsNot Nothing Then renderer.Dispose()
        Catch
            ' If the host destroyed the window, deleting the context frees GL resources.
        Finally
            renderer = Nothing
            If surface IsNot Nothing Then surface.Dispose()
            surface = Nothing
        End Try
    End Sub

    Private Shared Sub WriteFailure(ex As Exception)
        Try
            Dim folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MatrixRainVB")
            Directory.CreateDirectory(folder)
            File.AppendAllText(Path.Combine(folder, "preview-error.log"), DateTime.Now.ToString("O") & Environment.NewLine & ex.ToString() & Environment.NewLine & Environment.NewLine)
        Catch
        End Try
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If disposed Then Return
        disposed = True
        stopping = True
        frameTimer.Stop()
        clock.Stop()
        ReleaseRenderer()
        If Handle <> IntPtr.Zero Then DestroyHandle()
        frameTimer.Dispose()
    End Sub
End Class
