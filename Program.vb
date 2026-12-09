Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms
Imports System.Runtime.InteropServices

Friend Module Program
    Private Class OwnerWindow
        Implements IWin32Window
        Private ReadOnly hwnd As IntPtr
        Public Sub New(value As IntPtr)
            hwnd = value
        End Sub
        Public ReadOnly Property Handle As IntPtr Implements IWin32Window.Handle
            Get
                Return hwnd
            End Get
        End Property
    End Class
    <STAThread>
    Public Sub Main()
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Dim args = Environment.GetCommandLineArgs()
        Dim arg = If(args.Length > 1, args(1).Trim().ToLowerInvariant(), "/s")
        Dim parts = arg.Split(":"c, 2)
        Dim raw = If(parts.Length > 1, parts(1), If(args.Length > 2, args(2), ""))
        Dim value As Long
        Long.TryParse(raw, value)
        Dim parent As New IntPtr(value)
        Dim settings = SaverSettings.Load()
        Select Case parts(0)
            Case "/s", "-s", "--fullscreen"
                Dim screens = If(settings.AllMonitors, Screen.AllScreens, {Screen.PrimaryScreen})
                Dim context As New ApplicationContext()
                Dim forms As New List(Of RainForm)
                For Each monitor In screens
                    Dim f As New RainForm(settings, True, IntPtr.Zero, monitor.Bounds)
                    forms.Add(f)
                    AddHandler f.FormClosed, Sub() context.ExitThread()
                    f.Show()
                Next
                If forms.Exists(Function(f) f.IsDisposed) Then
                    For Each f In forms
                        f.Dispose()
                    Next
                    Return
                End If
                Application.Run(context)
                For Each f In forms
                    f.Close() : f.Dispose()
                Next
            Case "/p", "-p"
                SystemPreview.Run(parent, settings)
            Case "/c", "-c"
                Using dialog As New SettingsDialog()
                    If parent = IntPtr.Zero Then
                        dialog.ShowDialog()
                    Else
                        dialog.ShowDialog(New OwnerWindow(parent))
                    End If
                End Using
        End Select
    End Sub
End Module
