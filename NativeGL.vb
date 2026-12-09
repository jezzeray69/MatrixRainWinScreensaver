Imports System.Runtime.InteropServices
Imports System.Text

Friend Module NativeGL
    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Function glGetString(name As UInteger) As IntPtr
    End Function

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Function glGetError() As UInteger
    End Function

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glGenTextures(n As Integer, ByRef texture As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glDeleteTextures(n As Integer, ByRef texture As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glBindTexture(target As UInteger, texture As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glTexParameteri(target As UInteger, pname As UInteger, param As Integer)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glTexImage2D(target As UInteger, level As Integer, internalFormat As Integer, width As Integer, height As Integer, border As Integer, format As UInteger, [type] As UInteger, pixels As IntPtr)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glViewport(x As Integer, y As Integer, width As Integer, height As Integer)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glClearColor(r As Single, g As Single, b As Single, a As Single)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glClear(mask As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glEnable(cap As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glDisable(cap As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glBlendFunc(sfactor As UInteger, dfactor As UInteger)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glDrawArrays(mode As UInteger, first As Integer, count As Integer)
    End Sub

    <DllImport("opengl32.dll", ExactSpelling:=True)>
    Friend Sub glPixelStorei(pname As UInteger, param As Integer)
    End Sub

    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Function D_glCreateShader(kind As UInteger) As UInteger
    Friend glCreateShader As D_glCreateShader
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glShaderSource(shader As UInteger, count As Integer, strings As IntPtr, lengths As IntPtr)
    Friend glShaderSource As D_glShaderSource
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glCompileShader(shader As UInteger)
    Friend glCompileShader As D_glCompileShader
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGetShaderiv(shader As UInteger, pname As UInteger, ByRef result As Integer)
    Friend glGetShaderiv As D_glGetShaderiv
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGetShaderInfoLog(shader As UInteger, capacity As Integer, ByRef length As Integer, log As StringBuilder)
    Friend glGetShaderInfoLog As D_glGetShaderInfoLog
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glDeleteShader(shader As UInteger)
    Friend glDeleteShader As D_glDeleteShader
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Function D_glCreateProgram() As UInteger
    Friend glCreateProgram As D_glCreateProgram
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glAttachShader(program As UInteger, shader As UInteger)
    Friend glAttachShader As D_glAttachShader
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glBindAttribLocation(program As UInteger, index As UInteger, <MarshalAs(UnmanagedType.LPStr)> name As String)
    Friend glBindAttribLocation As D_glBindAttribLocation
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glLinkProgram(program As UInteger)
    Friend glLinkProgram As D_glLinkProgram
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGetProgramiv(program As UInteger, pname As UInteger, ByRef result As Integer)
    Friend glGetProgramiv As D_glGetProgramiv
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGetProgramInfoLog(program As UInteger, capacity As Integer, ByRef length As Integer, log As StringBuilder)
    Friend glGetProgramInfoLog As D_glGetProgramInfoLog
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glDeleteProgram(program As UInteger)
    Friend glDeleteProgram As D_glDeleteProgram
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glUseProgram(program As UInteger)
    Friend glUseProgram As D_glUseProgram
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Function D_glGetUniformLocation(program As UInteger, <MarshalAs(UnmanagedType.LPStr)> name As String) As Integer
    Friend glGetUniformLocation As D_glGetUniformLocation
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glUniform1f(location As Integer, value As Single)
    Friend glUniform1f As D_glUniform1f
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glUniform2f(location As Integer, x As Single, y As Single)
    Friend glUniform2f As D_glUniform2f
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glUniform1i(location As Integer, value As Integer)
    Friend glUniform1i As D_glUniform1i
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glActiveTexture(texture As UInteger)
    Friend glActiveTexture As D_glActiveTexture
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGenFramebuffers(n As Integer, ByRef framebuffer As UInteger)
    Friend glGenFramebuffers As D_glGenFramebuffers
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glDeleteFramebuffers(n As Integer, ByRef framebuffer As UInteger)
    Friend glDeleteFramebuffers As D_glDeleteFramebuffers
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glBindFramebuffer(target As UInteger, framebuffer As UInteger)
    Friend glBindFramebuffer As D_glBindFramebuffer
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glFramebufferTexture2D(target As UInteger, attachment As UInteger, textarget As UInteger, texture As UInteger, level As Integer)
    Friend glFramebufferTexture2D As D_glFramebufferTexture2D
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Function D_glCheckFramebufferStatus(target As UInteger) As UInteger
    Friend glCheckFramebufferStatus As D_glCheckFramebufferStatus
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glGenBuffers(n As Integer, ByRef buffer As UInteger)
    Friend glGenBuffers As D_glGenBuffers
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glDeleteBuffers(n As Integer, ByRef buffer As UInteger)
    Friend glDeleteBuffers As D_glDeleteBuffers
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glBindBuffer(target As UInteger, buffer As UInteger)
    Friend glBindBuffer As D_glBindBuffer
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glBufferData(target As UInteger, size As IntPtr, data As IntPtr, usage As UInteger)
    Friend glBufferData As D_glBufferData
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glEnableVertexAttribArray(index As UInteger)
    Friend glEnableVertexAttribArray As D_glEnableVertexAttribArray
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Sub D_glVertexAttribPointer(index As UInteger, size As Integer, [type] As UInteger, normalized As Byte, stride As Integer, pointer As IntPtr)
    Friend glVertexAttribPointer As D_glVertexAttribPointer
    <UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet:=CharSet.Ansi)>
    Friend Delegate Function D_wglSwapIntervalEXT(interval As Integer) As Integer
    Friend wglSwapIntervalEXT As D_wglSwapIntervalEXT

    Friend Sub LoadFunctions()
        glCreateShader = Resolve(Of D_glCreateShader)("glCreateShader")
        glShaderSource = Resolve(Of D_glShaderSource)("glShaderSource")
        glCompileShader = Resolve(Of D_glCompileShader)("glCompileShader")
        glGetShaderiv = Resolve(Of D_glGetShaderiv)("glGetShaderiv")
        glGetShaderInfoLog = Resolve(Of D_glGetShaderInfoLog)("glGetShaderInfoLog")
        glDeleteShader = Resolve(Of D_glDeleteShader)("glDeleteShader")
        glCreateProgram = Resolve(Of D_glCreateProgram)("glCreateProgram")
        glAttachShader = Resolve(Of D_glAttachShader)("glAttachShader")
        glBindAttribLocation = Resolve(Of D_glBindAttribLocation)("glBindAttribLocation")
        glLinkProgram = Resolve(Of D_glLinkProgram)("glLinkProgram")
        glGetProgramiv = Resolve(Of D_glGetProgramiv)("glGetProgramiv")
        glGetProgramInfoLog = Resolve(Of D_glGetProgramInfoLog)("glGetProgramInfoLog")
        glDeleteProgram = Resolve(Of D_glDeleteProgram)("glDeleteProgram")
        glUseProgram = Resolve(Of D_glUseProgram)("glUseProgram")
        glGetUniformLocation = Resolve(Of D_glGetUniformLocation)("glGetUniformLocation")
        glUniform1f = Resolve(Of D_glUniform1f)("glUniform1f")
        glUniform2f = Resolve(Of D_glUniform2f)("glUniform2f")
        glUniform1i = Resolve(Of D_glUniform1i)("glUniform1i")
        glActiveTexture = Resolve(Of D_glActiveTexture)("glActiveTexture")
        glGenFramebuffers = Resolve(Of D_glGenFramebuffers)("glGenFramebuffers")
        glDeleteFramebuffers = Resolve(Of D_glDeleteFramebuffers)("glDeleteFramebuffers")
        glBindFramebuffer = Resolve(Of D_glBindFramebuffer)("glBindFramebuffer")
        glFramebufferTexture2D = Resolve(Of D_glFramebufferTexture2D)("glFramebufferTexture2D")
        glCheckFramebufferStatus = Resolve(Of D_glCheckFramebufferStatus)("glCheckFramebufferStatus")
        glGenBuffers = Resolve(Of D_glGenBuffers)("glGenBuffers")
        glDeleteBuffers = Resolve(Of D_glDeleteBuffers)("glDeleteBuffers")
        glBindBuffer = Resolve(Of D_glBindBuffer)("glBindBuffer")
        glBufferData = Resolve(Of D_glBufferData)("glBufferData")
        glEnableVertexAttribArray = Resolve(Of D_glEnableVertexAttribArray)("glEnableVertexAttribArray")
        glVertexAttribPointer = Resolve(Of D_glVertexAttribPointer)("glVertexAttribPointer")
        wglSwapIntervalEXT = Resolve(Of D_wglSwapIntervalEXT)("wglSwapIntervalEXT", False)
    End Sub

    Private Function Resolve(Of T As Class)(name As String, Optional required As Boolean = True) As T
        Dim address = WglGetProcAddress(name)
        If address = IntPtr.Zero OrElse address.ToInt64() = 1 OrElse address.ToInt64() = 2 OrElse address.ToInt64() = 3 OrElse address.ToInt64() = -1 Then
            If required Then Throw New NotSupportedException("OpenGL driver does not expose " & name & ". Install the vendor GPU driver.")
            Return Nothing
        End If
        Return DirectCast(CObj(Marshal.GetDelegateForFunctionPointer(address, GetType(T))), T)
    End Function

    <DllImport("opengl32.dll", EntryPoint:="wglGetProcAddress", ExactSpelling:=True, CharSet:=CharSet.Ansi)>
    Private Function WglGetProcAddress(name As String) As IntPtr
    End Function
End Module
