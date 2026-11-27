Imports System.Reflection

''' <summary>
''' Versión de la aplicación (SemVer). Se define solo en My Project/AssemblyInfo.vb
''' (AssemblyInformationalVersion, p. ej. "0.1.0-beta") y se muestra en la cabecera y el pie.
''' </summary>
Public NotInheritable Class AppVersion

    Private Shared ReadOnly Informational As String = ReadInformationalVersion()

    ''' <summary>Versión completa, p. ej. "0.1.0-beta".</summary>
    Public Shared ReadOnly Property Display As String
        Get
            Return Informational
        End Get
    End Property

    ''' <summary>Número sin sufijo, p. ej. "0.1.0".</summary>
    Public Shared ReadOnly Property Number As String
        Get
            Dim dash = Informational.IndexOf("-"c)
            Return If(dash < 0, Informational, Informational.Substring(0, dash))
        End Get
    End Property

    ''' <summary>True mientras la versión lleve sufijo (beta, rc…).</summary>
    Public Shared ReadOnly Property IsPreRelease As Boolean
        Get
            Return Informational.Contains("-")
        End Get
    End Property

    ''' <summary>Etiqueta de la fase, p. ej. "Beta".</summary>
    Public Shared ReadOnly Property StageLabel As String
        Get
            If Not IsPreRelease Then Return ""
            Dim stage = Informational.Substring(Informational.IndexOf("-"c) + 1)
            Dim dot = stage.IndexOf("."c)
            If dot >= 0 Then stage = stage.Substring(0, dot)
            If stage.Length = 0 Then Return ""
            Return Char.ToUpperInvariant(stage(0)) & stage.Substring(1)
        End Get
    End Property

    Private Shared Function ReadInformationalVersion() As String
        Dim assembly = GetType(AppVersion).Assembly
        Dim attribute = assembly.GetCustomAttribute(Of AssemblyInformationalVersionAttribute)()
        If attribute IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(attribute.InformationalVersion) Then
            Return attribute.InformationalVersion.Trim()
        End If
        Dim version = assembly.GetName().Version
        Return version.Major & "." & version.Minor & "." & version.Build
    End Function

End Class
