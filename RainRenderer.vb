Imports System.Collections.Generic
Imports System.IO
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text

''' <summary>Native port of Rezmason's WebGL render pipeline (MIT).</summary>
Friend NotInheritable Class RainRenderer
    Implements IDisposable

    ' Original HTML defaults. Change these to customize the effect.
    Private Const BloomLevels As Integer = 5

    Private Const Texture2D As UInteger = &HDE1UI
    Private Const Framebuffer As UInteger = &H8D40UI
    Private Const ArrayBuffer As UInteger = &H8892UI
    Private Const Rgba As UInteger = &H1908UI
    Private Const Rgba8 As Integer = &H8058
    Private Const Rgba16f As Integer = &H881A
    Private Const FloatType As UInteger = &H1406UI
    Private Const UnsignedByte As UInteger = &H1401UI
    Private Const Triangles As UInteger = 4UI
    Private Const ColorBufferBit As UInteger = &H4000UI

    Private NotInheritable Class Target
        Public Texture, Fbo As UInteger
        Public Width, Height As Integer
        Public FloatingPoint As Boolean
    End Class

    Private NotInheritable Class ShaderProgram
        Public Id As UInteger
        Private ReadOnly locations As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        Public Function Location(name As String) As Integer
            Dim result As Integer
            If Not locations.TryGetValue(name, result) Then
                result = glGetUniformLocation(Id, name)
                locations.Add(name, result)
            End If
            Return result
        End Function
    End Class

    Private ReadOnly allTargets As New List(Of Target)
    Private ReadOnly allPrograms As New List(Of ShaderProgram)
    Private ReadOnly state(1) As Target
    Private ReadOnly high(BloomLevels - 1) As Target
    Private ReadOnly horizontal(BloomLevels - 1) As Target
    Private ReadOnly vertical(BloomLevels - 1) As Target
    Private rainOutput, bloomOutput, paletteOutput As Target
    Private computeProgram, rainProgram, highProgram, blurProgram, combineProgram, paletteProgram, fullscreenProgram As ShaderProgram
    Private fullGeometry, rainGeometry, atlasTexture, paletteTexture As UInteger
    Private activeProgram As ShaderProgram
    Private tick As Long
    Private renderWidth, renderHeight As Integer
    Private disposed As Boolean

    Private settings As SaverSettings

    Public Sub New(config As SaverSettings)
        settings = config.Snapshot()
        Try
            glDisable(&HB71UI) ' depth test
            glDisable(&HBE2UI) ' blending initially off
            glBlendFunc(1UI, 1UI) ' additive, all four channels
            glClearColor(0, 0, 0, 1)
            glPixelStorei(&HCF5UI, 1) ' unpack alignment

            fullscreenProgram = MakeProgram("fullscreen_vert", "fullscreen_frag")
            computeProgram = MakeProgram("fullscreen_vert", "rain_compute")
            rainProgram = MakeProgram("rain_vert", "rain_frag")
            highProgram = MakeProgram("fullscreen_vert", "bloom_high_pass")
            blurProgram = MakeProgram("fullscreen_vert", "bloom_blur")
            combineProgram = MakeProgram("fullscreen_vert", "bloom_combine")
            paletteProgram = MakeProgram("fullscreen_vert", "palette")

            fullGeometry = MakeGeometry({-4.0F, -4.0F, 4.0F, -4.0F, 0.0F, 4.0F})
            rainGeometry = MakeGeometry({0.0F, 0.0F, 0.0F, 1.0F, 1.0F, 1.0F, 0.0F, 0.0F, 1.0F, 1.0F, 1.0F, 0.0F})
            glEnableVertexAttribArray(0UI)

            ApplyUniforms()

            For i As Integer = 0 To 1
                state(i) = MakeTarget(True)
                Allocate(state(i), settings.Columns, settings.Rows)
                BindTarget(state(i))
                glClearColor(0, 0, 0, 0)
                glClear(ColorBufferBit)
            Next
            glClearColor(0, 0, 0, 1)
            rainOutput = MakeTarget(False)
            For i As Integer = 0 To BloomLevels - 1
                high(i) = MakeTarget(False)
                horizontal(i) = MakeTarget(False)
                vertical(i) = MakeTarget(False)
            Next
            bloomOutput = MakeTarget(False)
            paletteOutput = MakeTarget(False)
            atlasTexture = MakeTexture(True)
            Upload(atlasTexture, 512, 512, ReadResource("Assets.GlyphAtlas.rgba"))
            paletteTexture = MakeTexture(True)
            Upload(paletteTexture, 16, 1, ReadResource("Assets.Palette.rgba"))
            glBindFramebuffer(Framebuffer, 0UI)
            ' A context can expose GL 2.x via extensions; FBO allocation above verifies half-float support.
            CheckError("initialization")
        Catch
            Dispose()
            Throw
        End Try
    End Sub

    ' Caller must make this renderer's OpenGL context current first.
    Public Sub UpdateSettings(config As SaverSettings)
        Dim gridChanged = settings.Columns <> config.Columns OrElse settings.Rows <> config.Rows
        Dim glyphsChanged = settings.Glyphs <> config.Glyphs
        Dim bloomChanged = settings.BloomScale <> config.BloomScale
        settings = config.Snapshot()
        ApplyUniforms()
        If gridChanged Then
            For Each target In state
                Allocate(target, settings.Columns, settings.Rows)
                BindTarget(target)
                glClearColor(0, 0, 0, 0)
                glClear(ColorBufferBit)
            Next
            glClearColor(0, 0, 0, 1)
        End If
        If gridChanged OrElse glyphsChanged Then tick = 0
        If bloomChanged Then renderWidth = 0
        CheckError("settings update")
    End Sub

    Private Sub ApplyUniforms()
        Use(computeProgram, fullGeometry)
        F("numColumns", settings.Columns)
        F("numRows", settings.Rows)
        F("glyphSequenceLength", settings.Glyphs)
        F("fallSpeed", settings.FallSpeed)
        F("raindropLength", settings.TrailLength)
        F("cycleSpeed", settings.CycleSpeed)
        Use(rainProgram, rainGeometry)
        F("numColumns", settings.Columns)
        F("numRows", settings.Rows)
        F2("glyphTextureGridSize", 8, 8)
        F2("glyphMSDFSize", 512, 512)
        F("msdfPxRange", 4)
        F("glyphWeight", settings.GlyphWeight)
        Use(paletteProgram, fullGeometry)
        F("noiseAmount", settings.Noise)
        F("outputBrightness", settings.Brightness)
        F("cursorStrength", settings.CursorStrength)
        Dim tint = System.Drawing.Color.FromArgb(settings.Tint)
        Dim cursor = System.Drawing.Color.FromArgb(settings.CursorColor)
        F("customColor", If(settings.CustomColor, 1.0F, 0.0F))
        F("tintR", CSng(tint.R / 255.0F))
        F("tintG", CSng(tint.G / 255.0F))
        F("tintB", CSng(tint.B / 255.0F))
        F("cursorR", CSng(cursor.R / 255.0F))
        F("cursorG", CSng(cursor.G / 255.0F))
        F("cursorB", CSng(cursor.B / 255.0F))
        Use(highProgram, fullGeometry)
        F("highPassThreshold", settings.BloomThreshold)
        Use(combineProgram, fullGeometry)
        F("bloomStrength", settings.BloomStrength)
    End Sub

    Private Shared Function ReadResource(name As String) As Byte()
        Using input = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            If input Is Nothing Then Throw New FileNotFoundException("Missing embedded resource: " & name)
            Using output As New MemoryStream()
                input.CopyTo(output)
                Return output.ToArray()
            End Using
        End Using
    End Function

    Private Shared Function Compile(name As String, kind As UInteger) As UInteger
        Dim source = Encoding.UTF8.GetString(ReadResource("Shaders." & name & ".glsl"))
        Dim shader = glCreateShader(kind)
        If shader = 0UI Then Throw New InvalidOperationException("Cannot create shader " & name)
        Dim sourcePointer As IntPtr = IntPtr.Zero
        Dim pointerArray As IntPtr = IntPtr.Zero
        Try
            sourcePointer = Marshal.StringToHGlobalAnsi(source)
            pointerArray = Marshal.AllocHGlobal(IntPtr.Size)
            Marshal.WriteIntPtr(pointerArray, sourcePointer)
            glShaderSource(shader, 1, pointerArray, IntPtr.Zero)
            glCompileShader(shader)
            Dim ok As Integer
            glGetShaderiv(shader, &H8B81UI, ok)
            If ok = 0 Then
                Dim capacity As Integer
                glGetShaderiv(shader, &H8B84UI, capacity)
                Dim log As New StringBuilder(Math.Max(1, capacity))
                Dim written As Integer
                glGetShaderInfoLog(shader, log.Capacity, written, log)
                Throw New InvalidOperationException("Shader " & name & ": " & log.ToString())
            End If
            Return shader
        Catch
            glDeleteShader(shader)
            Throw
        Finally
            If pointerArray <> IntPtr.Zero Then Marshal.FreeHGlobal(pointerArray)
            If sourcePointer <> IntPtr.Zero Then Marshal.FreeHGlobal(sourcePointer)
        End Try
    End Function

    Private Function MakeProgram(vertex As String, fragment As String) As ShaderProgram
        Dim vs, fs, id As UInteger
        Try
            vs = Compile(vertex, &H8B31UI)
            fs = Compile(fragment, &H8B30UI)
            id = glCreateProgram()
            If id = 0UI Then Throw New InvalidOperationException("Cannot create shader program.")
            glAttachShader(id, vs)
            glAttachShader(id, fs)
            glBindAttribLocation(id, 0UI, "aPosition")
            glLinkProgram(id)
            Dim ok As Integer
            glGetProgramiv(id, &H8B82UI, ok)
            If ok = 0 Then
                Dim capacity As Integer
                glGetProgramiv(id, &H8B84UI, capacity)
                Dim log As New StringBuilder(Math.Max(1, capacity))
                Dim written As Integer
                glGetProgramInfoLog(id, log.Capacity, written, log)
                Throw New InvalidOperationException("Link " & fragment & ": " & log.ToString())
            End If
            Dim result As New ShaderProgram With {.Id = id}
            allPrograms.Add(result)
            Return result
        Catch
            If id <> 0UI Then glDeleteProgram(id)
            Throw
        Finally
            If vs <> 0UI Then glDeleteShader(vs)
            If fs <> 0UI Then glDeleteShader(fs)
        End Try
    End Function

    Private Shared Function MakeGeometry(vertices As Single()) As UInteger
        Dim id As UInteger
        glGenBuffers(1, id)
        glBindBuffer(ArrayBuffer, id)
        Dim pin = GCHandle.Alloc(vertices, GCHandleType.Pinned)
        Try
            glBufferData(ArrayBuffer, New IntPtr(vertices.Length * 4), pin.AddrOfPinnedObject(), &H88E4UI)
        Finally
            pin.Free()
        End Try
        Return id
    End Function

    Private Shared Function MakeTexture(linear As Boolean) As UInteger
        Dim id As UInteger
        glGenTextures(1, id)
        glActiveTexture(&H84C0UI)
        glBindTexture(Texture2D, id)
        Dim filter As Integer = If(linear, &H2601, &H2600)
        glTexParameteri(Texture2D, &H2801UI, filter)
        glTexParameteri(Texture2D, &H2800UI, filter)
        glTexParameteri(Texture2D, &H2802UI, &H812F)
        glTexParameteri(Texture2D, &H2803UI, &H812F)
        Return id
    End Function

    Private Shared Sub Upload(texture As UInteger, width As Integer, height As Integer, pixels As Byte())
        If pixels.Length <> width * height * 4 Then Throw New InvalidDataException("Invalid texture size.")
        glActiveTexture(&H84C0UI)
        glBindTexture(Texture2D, texture)
        Dim pin = GCHandle.Alloc(pixels, GCHandleType.Pinned)
        Try
            glTexImage2D(Texture2D, 0, Rgba8, width, height, 0, Rgba, UnsignedByte, pin.AddrOfPinnedObject())
        Finally
            pin.Free()
        End Try
    End Sub

    Private Function MakeTarget(floatingPoint As Boolean) As Target
        Dim result As New Target With {.FloatingPoint = floatingPoint, .Texture = MakeTexture(Not floatingPoint)}
        allTargets.Add(result)
        glGenFramebuffers(1, result.Fbo)
        Return result
    End Function

    Private Shared Sub Allocate(target As Target, width As Integer, height As Integer)
        target.Width = width
        target.Height = height
        glActiveTexture(&H84C0UI)
        glBindTexture(Texture2D, target.Texture)
        glTexImage2D(Texture2D, 0, If(target.FloatingPoint, Rgba16f, Rgba8), width, height, 0, Rgba, If(target.FloatingPoint, FloatType, UnsignedByte), IntPtr.Zero)
        glBindFramebuffer(Framebuffer, target.Fbo)
        glFramebufferTexture2D(Framebuffer, &H8CE0UI, Texture2D, target.Texture, 0)
        Dim status = glCheckFramebufferStatus(Framebuffer)
        If status <> &H8CD5UI Then Throw New NotSupportedException($"Incomplete OpenGL framebuffer: 0x{status:X} ({width}x{height}).")
    End Sub

    Private Shared Sub BindTarget(target As Target)
        glBindFramebuffer(Framebuffer, target.Fbo)
        glViewport(0, 0, target.Width, target.Height)
    End Sub

    Private Sub Use(program As ShaderProgram, geometry As UInteger)
        activeProgram = program
        glUseProgram(program.Id)
        glBindBuffer(ArrayBuffer, geometry)
        glVertexAttribPointer(0UI, 2, FloatType, 0, 0, IntPtr.Zero)
    End Sub

    Private Sub F(name As String, value As Single)
        glUniform1f(activeProgram.Location(name), value)
    End Sub

    Private Sub F2(name As String, x As Single, y As Single)
        glUniform2f(activeProgram.Location(name), x, y)
    End Sub

    Private Sub Bind(name As String, texture As UInteger, unit As Integer)
        glActiveTexture(&H84C0UI + CUInt(unit))
        glBindTexture(Texture2D, texture)
        glUniform1i(activeProgram.Location(name), unit)
    End Sub

    Private Sub ResizeTargets(width As Integer, height As Integer)
        renderWidth = width
        renderHeight = height
        Allocate(rainOutput, width, height)
        Allocate(bloomOutput, width, height)
        Allocate(paletteOutput, width, height)
        For i As Integer = 0 To BloomLevels - 1
            Dim scale As Double = settings.BloomScale / Math.Pow(2, i)
            Dim w As Integer = Math.Max(1, CInt(Math.Floor(width * scale)))
            Dim h As Integer = Math.Max(1, CInt(Math.Floor(height * scale)))
            Allocate(high(i), w, h)
            Allocate(horizontal(i), w, h)
            Allocate(vertical(i), w, h)
        Next
        Use(rainProgram, rainGeometry)
        F2("size", width, height)
    End Sub

    Public Sub Draw(windowWidth As Integer, windowHeight As Integer, time As Single)
        Dim w As Integer = Math.Max(1, CInt(Math.Ceiling(windowWidth * settings.RenderScale)))
        Dim h As Integer = Math.Max(1, CInt(Math.Ceiling(windowHeight * settings.RenderScale)))
        If w <> renderWidth OrElse h <> renderHeight Then ResizeTargets(w, h)
        tick += 1
        Dim front = state(CInt(tick Mod 2))
        Dim back = state(CInt((tick + 1) Mod 2))

        ' 1. GPU simulation: brightness, cursor, glyph index and glyph age.
        BindTarget(front)
        Use(computeProgram, fullGeometry)
        Bind("previousComputeState", back.Texture, 0)
        F("time", time)
        F("tick", CSng(tick))
        glDrawArrays(Triangles, 0, 3)

        ' 2. Render the original distance-field glyphs.
        BindTarget(rainOutput)
        glClear(ColorBufferBit)
        glEnable(&HBE2UI)
        Use(rainProgram, rainGeometry)
        Bind("computeState", front.Texture, 0)
        Bind("glyphMSDF", atlasTexture, 1)
        glDrawArrays(Triangles, 0, 6)
        glDisable(&HBE2UI)

        ' 3. Downsample and threshold the five-level bloom pyramid.
        Use(highProgram, fullGeometry)
        For i As Integer = 0 To BloomLevels - 1
            BindTarget(high(i))
            Bind("tex", If(i = 0, rainOutput.Texture, high(Math.Max(0, i - 1)).Texture), 0)
            glDrawArrays(Triangles, 0, 3)
        Next

        ' 4. Separable horizontal and vertical blur, using original weights.
        Use(blurProgram, fullGeometry)
        For i As Integer = 0 To BloomLevels - 1
            BindTarget(horizontal(i))
            F2("size", horizontal(i).Width, horizontal(i).Height)
            F2("direction", 1, 0)
            Bind("tex", high(i).Texture, 0)
            glDrawArrays(Triangles, 0, 3)
            BindTarget(vertical(i))
            F2("size", vertical(i).Width, vertical(i).Height)
            F2("direction", 0, 1)
            Bind("tex", horizontal(i).Texture, 0)
            glDrawArrays(Triangles, 0, 3)
        Next

        ' 5. Combine the five levels.
        BindTarget(bloomOutput)
        Use(combineProgram, fullGeometry)
        For i As Integer = 0 To BloomLevels - 1
            Bind("pyr_" & i.ToString(System.Globalization.CultureInfo.InvariantCulture), vertical(i).Texture, i)
        Next
        glDrawArrays(Triangles, 0, 3)

        ' 6. Palette lookup, cursor tint and original noise/dither.
        BindTarget(paletteOutput)
        Use(paletteProgram, fullGeometry)
        Bind("tex", rainOutput.Texture, 0)
        Bind("bloomTex", bloomOutput.Texture, 1)
        Bind("paletteTex", paletteTexture, 2)
        F("time", time)
        glDrawArrays(Triangles, 0, 3)

        ' 7. Upscale internal 75% target to physical window pixels.
        glBindFramebuffer(Framebuffer, 0UI)
        glViewport(0, 0, windowWidth, windowHeight)
        Use(fullscreenProgram, fullGeometry)
        Bind("tex", paletteOutput.Texture, 0)
        glDrawArrays(Triangles, 0, 3)
        CheckError("render frame")
    End Sub

    Private Shared Sub CheckError(stage As String)
        Dim code = glGetError()
        If code <> 0UI Then Throw New InvalidOperationException($"OpenGL error 0x{code:X} during {stage}.")
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If disposed Then Return
        disposed = True
        glUseProgram(0UI)
        glBindFramebuffer(Framebuffer, 0UI)
        glBindBuffer(ArrayBuffer, 0UI)
        For Each target In allTargets
            If target.Fbo <> 0UI Then glDeleteFramebuffers(1, target.Fbo)
            If target.Texture <> 0UI Then glDeleteTextures(1, target.Texture)
        Next
        For Each program In allPrograms
            glDeleteProgram(program.Id)
        Next
        If fullGeometry <> 0UI Then glDeleteBuffers(1, fullGeometry)
        If rainGeometry <> 0UI Then glDeleteBuffers(1, rainGeometry)
        If atlasTexture <> 0UI Then glDeleteTextures(1, atlasTexture)
        If paletteTexture <> 0UI Then glDeleteTextures(1, paletteTexture)
    End Sub
End Class
