Imports System.Linq
Imports System.IO
Imports System.Text.Json
Imports System.Drawing

Public Enum SaverExitMode
    DoubleClick = 0
    MouseMove = 1
    KeyPress = 2
End Enum

Public Class SaverSettings
    Public Property Columns As Integer = 80
    Public Property Rows As Integer = 80
    Public Property Glyphs As Integer = 57
    Public Property FallSpeed As Single = 0.3F
    Public Property TrailLength As Single = 0.75F
    Public Property CycleSpeed As Single = 0.03F
    Public Property BloomThreshold As Single = 0.1F
    Public Property BloomStrength As Single = 0.7F
    Public Property BloomScale As Single = 0.4F
    Public Property RenderScale As Single = 0.75F
    Public Property Noise As Single = 0.0167F
    Public Property Brightness As Single = 1.0F
    Public Property GlyphWeight As Single = 0.0F
    Public Property CursorStrength As Single = 1.0F
    Public Shared ReadOnly OriginalRainColor As Color = Color.FromArgb(135, 247, 109)
    Public Property Tint As Integer = OriginalRainColor.ToArgb()
    Public Property CustomColor As Boolean = False
    Public Property CursorColor As Integer = Color.FromArgb(193, 255, 117).ToArgb()
    Public Property FPS As Integer = 60
    Public Property VSync As Boolean = True
    Public Property AllMonitors As Boolean = True
    Public Property MouseThreshold As Integer = 8
    Public Property ExitMode As SaverExitMode = SaverExitMode.DoubleClick
    Public Function Snapshot() As SaverSettings
        Return DirectCast(MemberwiseClone(), SaverSettings)
    End Function
    Private Shared ReadOnly SettingsPath As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MatrixRainVB", "settings.json")
    Public Shared Function Load() As SaverSettings
        Try
            Dim s = JsonSerializer.Deserialize(Of SaverSettings)(File.ReadAllText(SettingsPath))
            If s IsNot Nothing Then
                s.Normalize()
                Return s
            End If
        Catch
        End Try
        Return New SaverSettings()
    End Function
    Public Sub Save()
        Normalize()
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath))
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Me, New JsonSerializerOptions With {.WriteIndented = True}))
    End Sub
    Public Sub Normalize()
        If Not [Enum].IsDefined(GetType(SaverExitMode), ExitMode) Then ExitMode = SaverExitMode.DoubleClick
        If Not CustomColor Then Tint = OriginalRainColor.ToArgb()
        For Each p In GetType(SaverSettings).GetProperties()
            Dim a = SettingsDialog.Ranges.FirstOrDefault(Function(r) r.Name = p.Name)
            If a Is Nothing Then Continue For
            Dim v = Convert.ToDouble(p.GetValue(Me))
            If Not Double.IsFinite(v) Then v = Convert.ToDouble(p.GetValue(New SaverSettings()))
            v = Math.Clamp(v, CDbl(a.Min), CDbl(a.Max))
            p.SetValue(Me, Convert.ChangeType(v, p.PropertyType))
        Next
    End Sub
End Class
