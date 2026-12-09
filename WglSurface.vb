Imports System.Runtime.InteropServices
Imports System.ComponentModel

Friend NotInheritable Class WglSurface
    Implements IDisposable

    <StructLayout(LayoutKind.Sequential)>
    Private Structure PixelFormatDescriptor
        Public nSize, nVersion As UShort
        Public dwFlags As UInteger
        Public iPixelType, cColorBits, cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift, cAlphaBits, cAlphaShift As Byte
        Public cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits, cDepthBits, cStencilBits, cAuxBuffers, iLayerType, bReserved As Byte
        Public dwLayerMask, dwVisibleMask, dwDamageMask As UInteger
    End Structure

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function GetDC(hwnd As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll")>
    Private Shared Function ReleaseDC(hwnd As IntPtr, dc As IntPtr) As Integer
    End Function
    <DllImport("gdi32.dll", SetLastError:=True)>
    Private Shared Function ChoosePixelFormat(dc As IntPtr, ByRef pfd As PixelFormatDescriptor) As Integer
    End Function
    <DllImport("gdi32.dll", SetLastError:=True)>
    Private Shared Function SetPixelFormat(dc As IntPtr, format As Integer, ByRef pfd As PixelFormatDescriptor) As Boolean
    End Function
    <DllImport("gdi32.dll", SetLastError:=True)>
    Private Shared Function SwapBuffers(dc As IntPtr) As Boolean
    End Function
    <DllImport("opengl32.dll", EntryPoint:="wglCreateContext", SetLastError:=True)>
    Private Shared Function CreateContext(dc As IntPtr) As IntPtr
    End Function
    <DllImport("opengl32.dll", EntryPoint:="wglMakeCurrent", SetLastError:=True)>
    Private Shared Function SetCurrent(dc As IntPtr, rc As IntPtr) As Boolean
    End Function
    <DllImport("opengl32.dll", EntryPoint:="wglDeleteContext")>
    Private Shared Function DeleteContext(rc As IntPtr) As Boolean
    End Function

    Private ReadOnly window As IntPtr
    Private dc, rc As IntPtr

    Public Sub New(hwnd As IntPtr, Optional vsync As Boolean = True)
        window = hwnd
        Try
            dc = GetDC(window)
            If dc = IntPtr.Zero Then Throw New Win32Exception()
            Dim pfd As New PixelFormatDescriptor With {
                .nSize = CUShort(Marshal.SizeOf(Of PixelFormatDescriptor)()), .nVersion = 1,
                .dwFlags = &H25UI, .iPixelType = 0, .cColorBits = 32, .cAlphaBits = 8, .iLayerType = 0}
            Dim format = ChoosePixelFormat(dc, pfd)
            If format = 0 OrElse Not SetPixelFormat(dc, format, pfd) Then Throw New Win32Exception()
            rc = CreateContext(dc)
            If rc = IntPtr.Zero Then Throw New Win32Exception()
            MakeCurrent()
            NativeGL.LoadFunctions()
            SetVSync(vsync)
        Catch
            Dispose()
            Throw
        End Try
    End Sub

    Public Sub MakeCurrent()
        If Not SetCurrent(dc, rc) Then Throw New Win32Exception()
    End Sub

    Public Sub SetVSync(enabled As Boolean)
        If NativeGL.wglSwapIntervalEXT IsNot Nothing Then NativeGL.wglSwapIntervalEXT(If(enabled, 1, 0))
    End Sub

    Public Sub Present()
        If Not SwapBuffers(dc) Then Throw New Win32Exception()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If rc <> IntPtr.Zero Then
            SetCurrent(IntPtr.Zero, IntPtr.Zero)
            DeleteContext(rc)
            rc = IntPtr.Zero
        End If
        If dc <> IntPtr.Zero Then
            ReleaseDC(window, dc)
            dc = IntPtr.Zero
        End If
    End Sub
End Class
