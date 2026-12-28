Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Web
Imports Newtonsoft.Json

''' <summary>Ejercicio elegido en una plantilla. Los del modo invitado llevan su copia completa (esa página no consulta el catálogo).</summary>
Public Class PlanTemplateExercise
    ''' <summary>Ejercicio del catálogo (0 en los propios del modo invitado).</summary>
    Public Property ExerciseId As Integer
    Public Property Name As String
    Public Property Category As String
    Public Property Metric As String
    Public Property Instructions As String
    Public Property Equipment As String
    Public Property Sets As Integer
    ''' <summary>Repeticiones o segundos, según Metric.</summary>
    Public Property Amount As Integer
    Public Property Rest As Integer
End Class

Public Class PlanTemplateBlock
    Public Property Title As String
    ''' <summary>BlockType: Calentamiento, Fuerza, Metabolico, Core, Boxeo (y Movilidad en el modo invitado).</summary>
    Public Property Type As String
    ''' <summary>Qué elige la app en un bloque automático de fuerza (zona) o de boxeo (PlanTemplate.Zone…).</summary>
    Public Property Zone As String = ""
    ''' <summary>True = la app elige los ejercicios; False = los de Exercises.</summary>
    Public Property Auto As Boolean
    ''' <summary>Series de cada ejercicio; 0 = las que tocan según la duración.</summary>
    Public Property Sets As Integer
    Public Property Exercises As New List(Of PlanTemplateExercise)
End Class

''' <summary>Plantilla de un tipo de sesión del generador (0.176) o de un entrenamiento de prueba (0.177).</summary>
Public Class PlanTemplate
    Public Const ZonePunches As String = "golpeo"
    Public Const ZoneBag As String = "saco"
    Public Const ZoneRope As String = "comba"
    ''' <summary>Calentamiento de los días de boxeo: acaba con el asalto «Calentamiento boxeo».</summary>
    Public Const ZoneBoxingWarmup As String = "boxeo"

    Public Property Title As String
    Public Property Focus As String
    ''' <summary>Solo entrenamientos de prueba.</summary>
    Public Property Level As String
    Public Property Equipment As String
    Public Property Blocks As New List(Of PlanTemplateBlock)
End Class

''' <summary>
''' Planes por defecto cambiados por un administrador (script 035, AdminPlans.aspx): una fila por plantilla
''' cambiada, con su contenido en JSON; borrarla es volver a la de fábrica. Son iguales para todos y no llevan
''' datos de usuarios. Se guardan en memoria: el generador y el modo invitado no van a la base de datos cada vez,
''' y si no responde usan lo último que se leyó (o las de fábrica).
''' </summary>
Public NotInheritable Class PlanTemplateService

    Public Const SessionPrefix As String = "session:"
    Public Const GuestPrefix As String = "guest:"
    Private Const CacheKey As String = "plan-templates"

    Private Shared ReadOnly SyncRoot As New Object()
    Private Shared _last As New Dictionary(Of String, PlanTemplate)(StringComparer.Ordinal)

    ''' <summary>Plantilla cambiada, o Nothing si se usa la de fábrica. No modificar lo que devuelve: es la copia en memoria.</summary>
    Public Shared Function Find(key As String) As PlanTemplate
        Dim result As PlanTemplate = Nothing
        Return If(All().TryGetValue(key, result), result, Nothing)
    End Function

    Private Shared Function All() As Dictionary(Of String, PlanTemplate)
        Dim cached = TryCast(HttpRuntime.Cache(CacheKey), Dictionary(Of String, PlanTemplate))
        If cached IsNot Nothing Then Return cached
        SyncLock SyncRoot
            cached = TryCast(HttpRuntime.Cache(CacheKey), Dictionary(Of String, PlanTemplate))
            If cached IsNot Nothing Then Return cached
            Dim minutes = 10
            Try
                _last = Load()
            Catch ex As SqlException
                minutes = 1 ' el modo invitado funciona sin base de datos: se vuelve a probar en un minuto
            End Try
            HttpRuntime.Cache.Insert(CacheKey, _last, Nothing, Date.UtcNow.AddMinutes(minutes), Caching.Cache.NoSlidingExpiration)
            Return _last
        End SyncLock
    End Function

    Private Shared Function Load() As Dictionary(Of String, PlanTemplate)
        Dim result As New Dictionary(Of String, PlanTemplate)(StringComparer.Ordinal)
        For Each row As DataRow In Db.Query("SELECT TemplateKey, Content FROM dbo.PlanTemplates").Rows
            Try
                Dim template = JsonConvert.DeserializeObject(Of PlanTemplate)(Db.StringValue(row, "Content"))
                If template IsNot Nothing AndAlso template.Blocks IsNot Nothing AndAlso template.Blocks.Count > 0 Then
                    result(Db.StringValue(row, "TemplateKey")) = template
                End If
            Catch ex As JsonException
                ' Contenido estropeado: esa plantilla vuelve a la de fábrica.
            End Try
        Next
        Return result
    End Function

    Public Shared Sub Save(key As String, template As PlanTemplate, adminUserId As Integer)
        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRANSACTION; " &
            "UPDATE dbo.PlanTemplates WITH (UPDLOCK, HOLDLOCK) SET Content = @Content, UpdatedAt = SYSDATETIME(), UpdatedByUserId = @AdminId WHERE TemplateKey = @Key; " &
            "IF @@ROWCOUNT = 0 INSERT INTO dbo.PlanTemplates (TemplateKey, Content, UpdatedByUserId) VALUES (@Key, @Content, @AdminId); " &
            "COMMIT TRANSACTION;",
            Db.Param("@Key", key), Db.Param("@Content", JsonConvert.SerializeObject(template)), Db.Param("@AdminId", adminUserId))
        ClearCache()
    End Sub

    ''' <summary>Vuelve a la plantilla de fábrica.</summary>
    Public Shared Sub Reset(key As String)
        Db.Execute("DELETE FROM dbo.PlanTemplates WHERE TemplateKey = @Key", Db.Param("@Key", key))
        ClearCache()
    End Sub

    Private Shared Sub ClearCache()
        HttpRuntime.Cache.Remove(CacheKey)
    End Sub

    ' ---- Comprobación de lo que manda el editor

    Public Const MaxBlocks As Integer = 12
    Public Const MaxBlockExercises As Integer = 20

    Private Shared ReadOnly BlockTypes As String() = {"Calentamiento", "Fuerza", "Metabolico", "Core", "Boxeo"}

    Private Shared Function ZonesFor(type As String) As String()
        Select Case type
            Case "Fuerza"
                Return {"Tren inferior", "Tren superior", "Full body"}
            Case "Boxeo"
                Return {PlanTemplate.ZonePunches, PlanTemplate.ZoneBag, PlanTemplate.ZoneRope}
            Case "Calentamiento"
                Return {"", PlanTemplate.ZoneBoxingWarmup}
            Case Else
                Return {""}
        End Select
    End Function

    ''' <summary>
    ''' Plantilla lista para guardar a partir de lo que manda el editor; ArgumentException con el motivo si algo no vale.
    ''' resolve da los datos del ejercicio (nunca los del navegador), o Nothing si no existe.
    ''' </summary>
    Public Shared Function Clean(input As PlanTemplate, isGuest As Boolean, resolve As Func(Of PlanTemplateExercise, PlanTemplateExercise)) As PlanTemplate
        If input Is Nothing Then Throw New ArgumentException("No se ha recibido el plan.")
        Dim result As New PlanTemplate With {
            .Title = CleanText(input.Title, 120, "Escribe el nombre del plan."),
            .Focus = CleanText(input.Focus, 120, "Escribe la descripción."),
            .Level = If(isGuest, CleanText(input.Level, 40, "Escribe el nivel."), Nothing)
        }
        Dim blocks = If(input.Blocks, New List(Of PlanTemplateBlock)()).Where(Function(b) b IsNot Nothing).ToList()
        If blocks.Count = 0 Then Throw New ArgumentException("Añade al menos un bloque.")
        If blocks.Count > MaxBlocks Then Throw New ArgumentException("Como mucho " & MaxBlocks.ToString(CultureInfo.InvariantCulture) & " bloques.")

        For Each source In blocks
            Dim title = CleanText(source.Title, 120, "Escribe el nombre de todos los bloques.")
            If Not BlockTypes.Contains(source.Type) AndAlso Not (isGuest AndAlso source.Type = "Movilidad") Then
                Throw New ArgumentException("El tipo del bloque «" & title & "» no existe.")
            End If
            Dim block As New PlanTemplateBlock With {.Title = title, .Type = source.Type, .Auto = source.Auto AndAlso Not isGuest}
            If block.Auto Then
                Dim zone = If(source.Zone, "")
                If Not ZonesFor(block.Type).Contains(zone) Then Throw New ArgumentException("Elige qué ejercicios pone la app en «" & title & "».")
                block.Zone = zone
            Else
                Dim items = If(source.Exercises, New List(Of PlanTemplateExercise)()).Where(Function(e) e IsNot Nothing).ToList()
                If items.Count = 0 Then Throw New ArgumentException("Añade al menos un ejercicio a «" & title & "».")
                If items.Count > MaxBlockExercises Then Throw New ArgumentException("Como mucho " & MaxBlockExercises.ToString(CultureInfo.InvariantCulture) & " ejercicios en «" & title & "».")
                For Each item In items
                    Dim exercise = resolve(item)
                    If exercise Is Nothing Then Throw New ArgumentException("Uno de los ejercicios de «" & title & "» ya no existe. Quítalo y vuelve a guardar.")
                    If isGuest Then
                        Dim isTime = exercise.Metric = "time"
                        If item.Sets < 1 OrElse item.Sets > 10 Then Throw New ArgumentException(exercise.Name & ": las series deben estar entre 1 y 10.")
                        If item.Amount < If(isTime, 5, 1) OrElse item.Amount > If(isTime, 900, 200) Then
                            Throw New ArgumentException(exercise.Name & If(isTime, ": los segundos deben estar entre 5 y 900.", ": las repeticiones deben estar entre 1 y 200."))
                        End If
                        If item.Rest < 0 OrElse item.Rest > WorkoutGenerator.MaxRestSeconds Then Throw New ArgumentException(exercise.Name & ": el descanso debe estar entre 0 y 60 segundos.")
                        exercise.Sets = item.Sets
                        exercise.Amount = item.Amount
                        exercise.Rest = item.Rest
                    End If
                    block.Exercises.Add(exercise)
                Next
            End If
            If Not isGuest Then
                If source.Sets < 0 OrElse source.Sets > 10 Then Throw New ArgumentException("Las series de «" & title & "» deben estar entre 1 y 10.")
                block.Sets = source.Sets
            End If
            result.Blocks.Add(block)
        Next
        Return result
    End Function

    Private Shared Function CleanText(value As String, maxLength As Integer, emptyMessage As String) As String
        Dim text = If(value, "").Trim()
        If text.Length = 0 Then Throw New ArgumentException(emptyMessage)
        Return If(text.Length > maxLength, text.Substring(0, maxLength), text)
    End Function

End Class
