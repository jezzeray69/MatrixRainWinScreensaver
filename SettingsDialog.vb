Imports System.Linq
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms

Public Class SettingsDialog
    Inherits Form
    Public Class RangeSpec
        Public Name, Label As String
        Public Min, Max, StepSize As Decimal
        Public Sub New(n As String, l As String, lo As Decimal, hi As Decimal, st As Decimal)
            Name = n : Label = l : Min = lo : Max = hi : StepSize = st
        End Sub
    End Class
    Public Shared ReadOnly Ranges As RangeSpec() = {
        New RangeSpec("Columns", "Columns", 10, 240, 1), New RangeSpec("Rows", "Rows", 10, 240, 1),
        New RangeSpec("Glyphs", "Glyph count", 1, 57, 1), New RangeSpec("FallSpeed", "Fall speed", 0, 3, 0.01D),
        New RangeSpec("TrailLength", "Rain spacing / trail length", 0.05D, 3, 0.01D), New RangeSpec("CycleSpeed", "Glyph cycling per frame", 0, 1, 0.01D),
        New RangeSpec("GlyphWeight", "Glyph weight", -0.2D, 0.2D, 0.01D), New RangeSpec("BloomThreshold", "Bloom threshold", 0, 1, 0.01D),
        New RangeSpec("BloomStrength", "Bloom strength (0 = off)", 0, 3, 0.05D), New RangeSpec("BloomScale", "Bloom resolution", 0.1D, 1, 0.05D),
        New RangeSpec("RenderScale", "Render resolution", 0.25D, 1, 0.05D), New RangeSpec("Noise", "Dither / noise", 0, 0.1D, 0.0001D),
        New RangeSpec("Brightness", "Brightness", 0, 2, 0.05D), New RangeSpec("CursorStrength", "Head intensity", 0, 3, 0.05D),
        New RangeSpec("FPS", "Target frame rate", 15, 144, 1), New RangeSpec("MouseThreshold", "Mouse exit threshold (pixels)", 1, 100, 1)}
    Private config As SaverSettings = SaverSettings.Load()
    Private ReadOnly tabs As New TabControl With {.Dock = DockStyle.Fill}
    Private ReadOnly editors As New Dictionary(Of String, Control)
    Private ReadOnly preview As New LivePreview With {.Dock = DockStyle.Fill, .Margin = New Padding(8, 2, 8, 6)}
    Private ReadOnly tips As New ToolTip()
    Private populating As Boolean
    Public Sub New()
        Text = "Matrix Rain — Screensaver Settings"
        ClientSize = New Size(600, 710)
        MinimumSize = New Size(540, 570)
        StartPosition = FormStartPosition.CenterScreen
        ShowInTaskbar = False
        Dim bar As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .Height = 52, .FlowDirection = FlowDirection.RightToLeft, .Padding = New Padding(8)}
        Dim ok As New Button With {.Text = "OK", .Width = 80}
        Dim cancel As New Button With {.Text = "Cancel", .DialogResult = DialogResult.Cancel, .Width = 80}
        Dim reset As New Button With {.Text = "Defaults", .Width = 85}
        Dim test As New Button With {.Text = "Test", .Width = 80}
        bar.Controls.AddRange({ok, cancel, reset, test})
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .Padding = New Padding(6)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 25))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 38))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 62))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 52))
        layout.Controls.Add(New Label With {.Text = "Live preview — changes appear immediately", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft}, 0, 0)
        layout.Controls.Add(preview, 0, 1)
        layout.Controls.Add(tabs, 0, 2)
        bar.Dock = DockStyle.Fill
        layout.Controls.Add(bar, 0, 3)
        Controls.Add(layout)
        AcceptButton = ok : CancelButton = cancel
        AddHandler ok.Click, Sub()
                                 Try
                                     ReadControls() : config.Save() : DialogResult = DialogResult.OK : Close()
                                 Catch ex As Exception
                                     MessageBox.Show(Me, ex.Message, "Unable to save settings")
                                 End Try
                             End Sub
        AddHandler reset.Click, Sub()
                                    config = New SaverSettings() : Populate()
                                End Sub
        AddHandler test.Click, Sub()
                                   ReadControls()
                                   Dim instruction = If(config.ExitMode = SaverExitMode.DoubleClick, "Double-click anywhere to exit.", If(config.ExitMode = SaverExitMode.MouseMove, "Move the mouse to exit.", "Press a key to exit."))
                                   MessageBox.Show(Me, instruction, "Fullscreen test", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                   preview.PausePreview(True)
                                   Try
                                       Using f As New RainForm(config.Snapshot(), True, IntPtr.Zero, Screen.FromControl(Me).Bounds)
                                           f.ShowDialog(Me)
                                       End Using
                                   Finally
                                       preview.PausePreview(False)
                                   End Try
                               End Sub
        Populate()
    End Sub
    Private Sub Populate()
        populating = True
        tabs.SuspendLayout()
        Dim selectedTab = Math.Max(0, tabs.SelectedIndex)
        For Each page As TabPage In tabs.TabPages.Cast(Of TabPage)().ToArray()
            tabs.TabPages.Remove(page) : page.Dispose()
        Next
        editors.Clear()
        Dim rain = MakePage("Rain"), appearance = MakePage("Appearance"), performance = MakePage("Performance"), behavior = MakePage("Behavior")
        For i = 0 To Ranges.Length - 1
            Dim r = Ranges(i)
            Dim panel = If(i <= 6, rain, If(i <= 8 OrElse (i >= 11 AndAlso i <= 13), appearance, If(i = 15, behavior, performance)))
            Dim n As New NumericUpDown With {.Minimum = r.Min, .Maximum = r.Max, .Increment = r.StepSize, .DecimalPlaces = If(r.StepSize = 1D, 0, If(r.StepSize < 0.01D, 4, 2)), .Width = 120, .Value = Convert.ToDecimal(GetType(SaverSettings).GetProperty(r.Name).GetValue(config))}
            AddRow(panel, r.Label, n) : editors.Add(r.Name, n)
            AddHandler n.ValueChanged, AddressOf EditorChanged
        Next
        AddCheck(appearance, "CustomColor", "Use custom rain color")
        AddColor(appearance, "Tint", "Rain color")
        AddColor(appearance, "CursorColor", "Leading glyph color")
        AddCheck(performance, "VSync", "Vertical synchronization")
        AddCheck(behavior, "AllMonitors", "Cover all monitors")
        Dim exitChoice As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill}
        exitChoice.Items.AddRange(New Object() {"Double-click anywhere", "Mouse movement", "Keypress"})
        exitChoice.SelectedIndex = CInt(config.ExitMode)
        AddRow(behavior, "Close screensaver using", exitChoice)
        editors.Add("ExitMode", exitChoice)
        AddHandler exitChoice.SelectedIndexChanged, AddressOf EditorChanged
        AddAboutPage()
        tabs.SelectedIndex = Math.Min(selectedTab, tabs.TabPages.Count - 1)
        tabs.ResumeLayout()
        populating = False
        EditorChanged(Me, EventArgs.Empty)
    End Sub
    Private Sub AddAboutPage()
        Dim panel = MakePage("About")
        panel.ColumnStyles(0).Width = 36
        panel.ColumnStyles(1).Width = 64

        Dim heading As New Label With {
            .Text = "Matrix Rain Screensaver", .AutoSize = True,
            .Anchor = AnchorStyles.Left, .Margin = New Padding(3, 3, 3, 12)}
        AddAboutWideRow(panel, heading, 38)
        AddRow(panel, "Creator:", New Label With {.Text = "ill1ogik", .AutoSize = True})
        AddRow(panel, "License:", MakeAboutLink("MIT License", "https://github.com/Rezmason/matrix/blob/master/LICENSE"))
        AddRow(panel, "Original creator:", New Label With {.Text = "Rezmason", .AutoSize = True})
        AddRow(panel, "Original project:", New Label With {.Text = "Rezmason/matrix", .AutoSize = True})
        AddAboutWideRow(panel, MakeAboutLink("https://github.com/Rezmason/matrix", "https://github.com/Rezmason/matrix"), 32)
        AddAboutWideRow(panel, New Label With {
            .Text = "Native VB.NET / OpenGL port of the original web-based Matrix digital rain.",
            .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft}, 48)
        AddAboutWideRow(panel, New Label With {
            .Text = "Original project copyright (c) 2018 Rezmason.",
            .AutoSize = True, .Anchor = AnchorStyles.Left}, 32)
    End Sub

    Private Sub AddAboutWideRow(panel As TableLayoutPanel, control As Control, height As Integer)
        Dim i = panel.RowCount
        panel.RowCount += 1
        panel.RowStyles.Add(New RowStyle(SizeType.Absolute, height))
        panel.Controls.Add(control, 0, i)
        panel.SetColumnSpan(control, 2)
    End Sub

    Private Function MakeAboutLink(caption As String, url As String) As LinkLabel
        Dim link As New LinkLabel With {
            .Text = caption, .AutoSize = True, .Anchor = AnchorStyles.Left,
            .TabStop = True, .UseMnemonic = False}
        AddHandler link.LinkClicked, Sub(sender As Object, e As LinkLabelLinkClickedEventArgs)
                                         Try
                                             Using launched As System.Diagnostics.Process = System.Diagnostics.Process.Start(
                                                 New System.Diagnostics.ProcessStartInfo(url) With {.UseShellExecute = True})
                                             End Using
                                             link.LinkVisited = True
                                         Catch ex As Exception
                                             MessageBox.Show(Me, "Unable to open the link:" & Environment.NewLine & url & Environment.NewLine & ex.Message,
                                                             "Matrix Rain", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                         End Try
                                     End Sub
        Return link
    End Function

    Private Function MakePage(name As String) As TableLayoutPanel
        Dim page As New TabPage(name)
        Dim panel As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoScroll = True, .ColumnCount = 2, .Padding = New Padding(12), .RowCount = 0}
        panel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 65)) : panel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 35))
        page.Controls.Add(panel) : tabs.TabPages.Add(page)
        Return panel
    End Function
    Private Sub AddRow(panel As TableLayoutPanel, caption As String, editor As Control)
        Dim i = panel.RowCount : panel.RowCount += 1
        panel.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))
        panel.Controls.Add(New Label With {.Text = caption, .AutoSize = True, .Anchor = AnchorStyles.Left}, 0, i)
        If editor.Dock = DockStyle.None Then editor.Anchor = AnchorStyles.Left
        panel.Controls.Add(editor, 1, i)
    End Sub
    Private Sub AddCheck(panel As TableLayoutPanel, name As String, caption As String)
        Dim c As New CheckBox With {.Checked = CBool(GetType(SaverSettings).GetProperty(name).GetValue(config))}
        AddRow(panel, caption, c) : editors.Add(name, c)
        AddHandler c.CheckedChanged, AddressOf EditorChanged
    End Sub
    Private Sub AddColor(panel As TableLayoutPanel, name As String, caption As String)
        Dim b As New ColorSwatch(Color.FromArgb(CInt(GetType(SaverSettings).GetProperty(name).GetValue(config)))) With {.AccessibleName = caption}
        tips.SetToolTip(b, "Click to open Windows color picker")
        AddHandler b.Click, Sub()
                                Using picker As New ColorDialog With {.Color = b.SelectedColor, .FullOpen = True, .AnyColor = True}
                                    If picker.ShowDialog(Me) = DialogResult.OK Then
                                        If name = "Tint" Then
                                            populating = True
                                            DirectCast(editors("CustomColor"), CheckBox).Checked = True
                                            b.SelectedColor = picker.Color
                                            populating = False
                                            EditorChanged(Me, EventArgs.Empty)
                                        Else
                                            b.SelectedColor = picker.Color
                                        End If
                                    End If
                                End Using
                            End Sub
        AddHandler b.ColorChanged, AddressOf EditorChanged
        AddRow(panel, caption, b) : editors.Add(name, b)
    End Sub
    Private Sub EditorChanged(sender As Object, e As EventArgs)
        If populating Then Return
        ReadControls()
        populating = True
        DirectCast(editors("Tint"), ColorSwatch).SelectedColor = Color.FromArgb(config.Tint)
        editors("MouseThreshold").Enabled = (config.ExitMode = SaverExitMode.MouseMove)
        populating = False
        preview.SetSettings(config)
    End Sub
    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then tips.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    Private Sub InitializeComponent()

    End Sub

    Private Sub ReadControls()
        For Each entry In editors
            Dim p = GetType(SaverSettings).GetProperty(entry.Key)
            Dim v As Object
            If TypeOf entry.Value Is NumericUpDown Then
                v = Convert.ChangeType(DirectCast(entry.Value, NumericUpDown).Value, p.PropertyType)
            ElseIf TypeOf entry.Value Is CheckBox Then
                v = DirectCast(entry.Value, CheckBox).Checked
            ElseIf TypeOf entry.Value Is ComboBox Then
                v = CType(DirectCast(entry.Value, ComboBox).SelectedIndex, SaverExitMode)
            Else
                v = DirectCast(entry.Value, ColorSwatch).SelectedColor.ToArgb()
            End If
            p.SetValue(config, v)
        Next
        config.Normalize()
    End Sub
End Class
