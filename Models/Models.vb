Imports System.Globalization
Imports System.Linq

Public Class EquipmentOption
    Public Property EquipmentId As Integer
    Public Property Name As String
    Public Property Mask As Integer
    Public Property Description As String
    Public Property SortOrder As Integer
    Public Property IsActive As Boolean = True
    Public Property ExerciseCount As Integer

    ''' <summary>Si tiene dibujo propio; el material creado por un administrador comparte el genérico.</summary>
    Public ReadOnly Property HasOwnIcon As Boolean
        Get
            Return Mask = EquipmentInfo.Manoplas OrElse EquipmentInfo.Defaults().Any(Function(e) e.Mask = Mask)
        End Get
    End Property

    ''' <summary>Icono SVG del material (los seis iniciales tienen el suyo; el resto, uno genérico).</summary>
    Public ReadOnly Property IconSvg As String
        Get
            Dim path As String
            Select Case Mask
                Case EquipmentInfo.Mancuernas
                    path = "<g transform=""rotate(-45 12 12)""><rect x=""3.5"" y=""7"" width=""4.5"" height=""10"" rx=""1.4""></rect><rect x=""16"" y=""7"" width=""4.5"" height=""10"" rx=""1.4""></rect><path d=""M8 12h8""></path></g>"
                Case EquipmentInfo.Banca
                    path = "<path d=""M3 10.5h18M5.5 10.5V7M18.5 10.5V7M6.5 10.5V18M17.5 10.5V18M6.5 14.5h11""></path>"
                Case EquipmentInfo.Cajon
                    path = "<path d=""M12 3 4 7v10l8 4 8-4V7z""></path><path d=""M4 7l8 4 8-4M12 11v10""></path>"
                Case EquipmentInfo.Comba
                    path = "<path d=""M8 5c0 9 1.6 12 4 12s4-3 4-12""></path><rect x=""6"" y=""2.5"" width=""4"" height=""5"" rx=""1.6""></rect><rect x=""14"" y=""2.5"" width=""4"" height=""5"" rx=""1.6""></rect>"
                Case EquipmentInfo.Barra
                    path = "<path d=""M1.5 12h21M4.5 5.5v13M7.5 8v8M16.5 8v8M19.5 5.5v13""></path>"
                Case EquipmentInfo.Saco
                    path = "<path d=""M12 1.5v2.5M12 4 8.5 7.5M12 4l3.5 3.5""></path><rect x=""7.5"" y=""7.5"" width=""9"" height=""15"" rx=""2.6""></rect><path d=""M7.5 11.5h9M7.5 18.5h9""></path>"
                Case EquipmentInfo.Manoplas
                    path = "<rect x=""3"" y=""4"" width=""8"" height=""13"" rx=""4""></rect><rect x=""13"" y=""4"" width=""8"" height=""13"" rx=""4""></rect><circle cx=""7"" cy=""9.5"" r=""1.6""></circle><circle cx=""17"" cy=""9.5"" r=""1.6""></circle><path d=""M5 17v3.5h4V17M15 17v3.5h4V17""></path>"
                Case Else
                    path = "<rect x=""4"" y=""7"" width=""16"" height=""12"" rx=""2""></rect><path d=""M9 7V5.5A1.5 1.5 0 0 1 10.5 4h3A1.5 1.5 0 0 1 15 5.5V7M4 12h16""></path>"
            End Select
            Return "<svg viewBox=""0 0 24 24"" width=""22"" height=""22"" fill=""none"" stroke=""currentColor"" stroke-width=""1.7"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true"">" & path & "</svg>"
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Return If(IsActive, "Activo", "Inactivo")
        End Get
    End Property

    Public ReadOnly Property UsageText As String
        Get
            If ExerciseCount = 0 Then Return "Ningún ejercicio activo lo usa"
            If ExerciseCount = 1 Then Return "1 ejercicio activo lo usa"
            Return ExerciseCount.ToString(Globalization.CultureInfo.InvariantCulture) & " ejercicios activos lo usan"
        End Get
    End Property
End Class

''' <summary>
''' Material disponible. Los tipos viven en dbo.Equipment (los gestiona el administrador);
''' cada uno tiene un bit (Mask) que se combina en Exercises.EquipmentMask y Trainings.EquipmentMask.
''' Un ejercicio está disponible si todo su material está entre el seleccionado.
''' </summary>
Public NotInheritable Class EquipmentInfo

    Public Const Mancuernas As Integer = 1
    Public Const Banca As Integer = 2
    Public Const Cajon As Integer = 4
    Public Const Comba As Integer = 8
    Public Const Barra As Integer = 16
    ''' <summary>Saco de boxeo (0.156, script 030).</summary>
    Public Const Saco As Integer = 32
    ''' <summary>Manoplas (0.157): en pareja sustituyen al saco. No es material de dbo.Equipment: solo nombre y dibujo.</summary>
    Public Const Manoplas As Integer = -1
    Public Const ManoplasName As String = "Manoplas"

    ''' <summary>Material por su nombre; «Manoplas» siempre existe. Si no está, uno con el dibujo genérico.</summary>
    Private Shared Function Find(source As List(Of EquipmentOption), name As String) As EquipmentOption
        Dim item = source.FirstOrDefault(Function(e) String.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
        If item Is Nothing AndAlso String.Equals(name, ManoplasName, StringComparison.OrdinalIgnoreCase) Then item = New EquipmentOption With {.Name = ManoplasName, .Mask = Manoplas}
        Return If(item, New EquipmentOption())
    End Function

    ''' <summary>Material inicial que se crea en dbo.Equipment si no existe.</summary>
    Public Shared Function Defaults() As List(Of EquipmentOption)
        Return New List(Of EquipmentOption) From {
            New EquipmentOption With {.Name = "Mancuernas", .Mask = Mancuernas, .SortOrder = 10, .Description = "Goblet, zancadas, remo, press y trabajo metabólico."},
            New EquipmentOption With {.Name = "Banca", .Mask = Banca, .SortOrder = 20, .Description = "Press, aperturas, fondos, step y apoyo para búlgaras."},
            New EquipmentOption With {.Name = "Cajón pliométrico", .Mask = Cajon, .SortOrder = 30, .Description = "Saltos, step-ups, flexiones declinadas y potencia."},
            New EquipmentOption With {.Name = "Comba", .Mask = Comba, .SortOrder = 40, .Description = "Calentamiento, dobles, ritmo y trabajo de boxeo."},
            New EquipmentOption With {.Name = "Barra", .Mask = Barra, .SortOrder = 50, .Description = "Fuerza, remo, press, peso muerto y potencia."},
            New EquipmentOption With {.Name = "Saco de boxeo", .Mask = Saco, .SortOrder = 60, .Description = "Asaltos de 3 minutos en los entrenamientos de boxeo."}
        }
    End Function

    ''' <summary>Todo el material (también el inactivo, para poder nombrarlo en planes antiguos).</summary>
    Public Shared Function All() As List(Of EquipmentOption)
        Return EquipmentService.GetAll()
    End Function

    ''' <summary>Material que se ofrece al crear un plan.</summary>
    Public Shared Function Active() As List(Of EquipmentOption)
        Return All().Where(Function(e) e.IsActive).ToList()
    End Function

    ''' <summary>Material activo para las ventanas de day-edit.js (JSON en data-equipment): [{ mask, name }].</summary>
    Public Shared Function ActiveJson() As String
        Return New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Active().Select(Function(e) New With {.mask = e.Mask, .name = e.Name}).ToList())
    End Function

    ''' <summary>Icono de cada material, por nombre, para el reproductor (0.151). Sin base de datos: solo el material inicial (modo invitado).</summary>
    Public Shared Function IconsByName(names As IEnumerable(Of String), useDatabase As Boolean) As Dictionary(Of String, String)
        Dim source = If(useDatabase, All(), Defaults())
        Dim result As New Dictionary(Of String, String)
        For Each name In names
            Dim current = name
            If Not result.ContainsKey(current) Then
                result(current) = Find(source, current).IconSvg
            End If
        Next
        Return result
    End Function

    ''' <summary>Icono de un material por su nombre (el genérico si ya no existe con ese nombre).</summary>
    Public Shared Function IconSvg(name As String) As String
        Return Find(All(), name).IconSvg
    End Function

    ''' <summary>Nombres de un texto como «Mancuernas · Banca», sin repetir ni «Peso corporal».</summary>
    Public Shared Function SplitNames(text As String) As List(Of String)
        Return If(text, "").Split({"·", ","}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(name) name.Trim()).
            Where(Function(name) name.Length > 0 AndAlso Not name.Equals("Peso corporal", StringComparison.OrdinalIgnoreCase)).
            Distinct(StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    ''' <summary>
    ''' Material con iconos separados por «+» (0.142), en HTML ya codificado. Sin material, una persona.
    ''' El material sin dibujo propio lleva también su nombre: con el icono genérico no se sabría cuál es.
    ''' </summary>
    Public Shared Function IconsHtml(names As List(Of String)) As String
        Dim parts As New List(Of String)
        Dim label = "Peso corporal"
        If names Is Nothing OrElse names.Count = 0 Then
            parts.Add("<svg viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""1.7"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true""><circle cx=""12"" cy=""4.5"" r=""2.3""></circle><path d=""M4.5 9.5 12 10.5l7.5-1M12 10.5v4.5M12 15l-3.5 6.5M12 15l3.5 6.5""></path></svg>")
        Else
            label = String.Join(" + ", names)
            For Each name In names
                Dim item = Find(All(), name)
                Dim icon = item.IconSvg
                parts.Add(If(item.HasOwnIcon, icon, icon & "<span>" & System.Web.HttpUtility.HtmlEncode(name) & "</span>"))
            Next
        End If
        Dim safeLabel = System.Web.HttpUtility.HtmlAttributeEncode(label)
        Return "<span class=""gear-icons"" role=""img"" aria-label=""" & safeLabel & """ title=""" & safeLabel & """>" &
            String.Join("<span class=""gear-plus"">+</span>", parts) & "</span>"
    End Function

    Public Shared Function Names(mask As Integer) As List(Of String)
        Dim result As New List(Of String)
        For Each item In All()
            If item.Mask <> 0 AndAlso (mask And item.Mask) = item.Mask Then result.Add(item.Name)
        Next
        Return result
    End Function

    Public Shared Function Text(mask As Integer) As String
        Dim items = Names(mask)
        If items.Count = 0 Then Return "Peso corporal"
        Return String.Join(" · ", items)
    End Function

End Class

''' <summary>Tipo de ejercicio que entiende el generador de planes (categoría + zona).</summary>
Public Class ExerciseTypeOption
    Public Property Key As String
    Public Property Category As String
    Public Property FocusArea As String
    Public Property Label As String
    Public Property IsWarmup As Boolean
    Public Property IsBoxing As Boolean
End Class

''' <summary>
''' Tipos de ejercicio cerrados: WorkoutGenerator reparte los ejercicios por estas categorías,
''' así que el administrador elige uno de ellos en vez de escribir texto libre.
''' </summary>
Public NotInheritable Class ExerciseTypes

    Public Shared ReadOnly All As New List(Of ExerciseTypeOption) From {
        New ExerciseTypeOption With {.Key = "warmup", .Category = "Calentamiento", .FocusArea = "Calentamiento", .Label = "Calentamiento", .IsWarmup = True},
        New ExerciseTypeOption With {.Key = "lower", .Category = "Fuerza", .FocusArea = "Tren inferior", .Label = "Fuerza · Tren inferior"},
        New ExerciseTypeOption With {.Key = "upper", .Category = "Fuerza", .FocusArea = "Tren superior", .Label = "Fuerza · Tren superior"},
        New ExerciseTypeOption With {.Key = "conditioning", .Category = "Metabolico", .FocusArea = "Acondicionamiento", .Label = "Metabólico · Acondicionamiento"},
        New ExerciseTypeOption With {.Key = "fullbody", .Category = "Metabolico", .FocusArea = "Full body", .Label = "Metabólico · Full body"},
        New ExerciseTypeOption With {.Key = "core", .Category = "Core", .FocusArea = "Core", .Label = "Core"},
        New ExerciseTypeOption With {.Key = "boxing", .Category = "Boxeo", .FocusArea = "Boxeo", .Label = "Boxeo", .IsBoxing = True}
    }

    Public Shared Function Find(key As String) As ExerciseTypeOption
        Return All.FirstOrDefault(Function(t) String.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase))
    End Function

    Public Shared Function KeyFor(category As String, focusArea As String) As String
        Dim match = All.FirstOrDefault(Function(t) String.Equals(t.Category, category, StringComparison.OrdinalIgnoreCase) AndAlso
                                                    String.Equals(t.FocusArea, focusArea, StringComparison.OrdinalIgnoreCase))
        If match Is Nothing Then match = All.FirstOrDefault(Function(t) String.Equals(t.Category, category, StringComparison.OrdinalIgnoreCase))
        Return If(match Is Nothing, "", match.Key)
    End Function

    Public Shared Function LabelFor(category As String, focusArea As String) As String
        Dim found = Find(KeyFor(category, focusArea))
        Return If(found Is Nothing, category & " · " & focusArea, found.Label)
    End Function

    ''' <summary>Nombre legible de una categoría (Metabolico → Metabólico).</summary>
    Public Shared Function CategoryText(category As String) As String
        If String.Equals(category, "Metabolico", StringComparison.OrdinalIgnoreCase) Then Return "Metabólico"
        Return If(category, "")
    End Function

End Class

Public Class ExerciseCatalogItem
    Public Property ExerciseId As Integer
    Public Property Name As String
    Public Property Description As String
    Public Property Category As String
    Public Property FocusArea As String
    Public Property EquipmentMask As Integer
    Public Property MetricType As String
    Public Property DefaultSets As Integer
    Public Property DefaultReps As Integer?
    Public Property DefaultSeconds As Integer?
    Public Property DefaultRestSeconds As Integer
    Public Property IsWarmup As Boolean
    Public Property IsBoxing As Boolean
    Public Property Difficulty As Integer
    Public Property Instructions As String
    Public Property IsActive As Boolean
    Public Property SeedKey As String
    Public Property UpdatedAt As DateTime?
    Public Property TimesUsed As Integer
    ''' <summary>Vídeo o imagen de demostración (https), o Nothing.</summary>
    Public Property MediaUrl As String

    ''' <summary>True si viene del catálogo inicial (SeedExercises).</summary>
    Public ReadOnly Property IsSeeded As Boolean
        Get
            Return Not String.IsNullOrEmpty(SeedKey)
        End Get
    End Property

    Public ReadOnly Property TypeLabel As String
        Get
            Return ExerciseTypes.LabelFor(Category, FocusArea)
        End Get
    End Property

    Public ReadOnly Property UsageText As String
        Get
            If TimesUsed = 0 Then Return "aún no está en ningún plan"
            If TimesUsed = 1 Then Return "en 1 plan"
            Return "en " & TimesUsed.ToString(CultureInfo.InvariantCulture) & " planes"
        End Get
    End Property

    Public ReadOnly Property OriginText As String
        Get
            If Not IsSeeded Then Return "Creado por admin"
            If UpdatedAt.HasValue Then Return "Catálogo · editado"
            Return "Catálogo"
        End Get
    End Property

    Public ReadOnly Property EquipmentText As String
        Get
            Return EquipmentInfo.Text(EquipmentMask)
        End Get
    End Property

    Public ReadOnly Property MetricLabel As String
        Get
            Return If(String.Equals(MetricType, "time", StringComparison.OrdinalIgnoreCase), "Tiempo", "Repeticiones")
        End Get
    End Property

    Public ReadOnly Property Prescription As String
        Get
            Dim sets = If(DefaultSets > 0, DefaultSets, 3)
            If String.Equals(MetricType, "time", StringComparison.OrdinalIgnoreCase) Then
                Dim secs = If(DefaultSeconds.GetValueOrDefault() > 0, DefaultSeconds.GetValueOrDefault(), 30)
                Return If(sets > 1, sets.ToString(CultureInfo.InvariantCulture) & " × " & AppDates.FormatSeconds(secs), AppDates.FormatSeconds(secs))
            End If
            Dim reps = If(DefaultReps.GetValueOrDefault() > 0, DefaultReps.GetValueOrDefault(), 10)
            Return If(sets > 1, sets.ToString(CultureInfo.InvariantCulture) & " × " & reps.ToString(CultureInfo.InvariantCulture) & " reps", reps.ToString(CultureInfo.InvariantCulture) & " reps")
        End Get
    End Property

    Public ReadOnly Property DisplayText As String
        Get
            Dim parts As New List(Of String) From {Name}
            If EquipmentMask <> 0 Then parts.Add(EquipmentText)
            parts.Add(Prescription)
            Return String.Join(" · ", parts)
        End Get
    End Property
End Class

Public Class Training
    Public Property TrainingId As Integer
    Public Property WeekStart As Date
    Public Property WeekEnd As Date
    Public Property Title As String
    Public Property IncludeBoxing As Boolean
    Public Property TrainingDays As Integer
    Public Property BoxingDays As Integer
    Public Property TargetMinutes As Integer
    Public Property EquipmentMask As Integer
    Public Property EquipmentText As String
    Public Property CreatedAt As DateTime
    Public Property TotalCompletedSessions As Integer
    Public Property Days As New List(Of TrainingDay)

    ''' <summary>Entrenamientos que cuentan para el progreso (sin descansos ni suspendidos).</summary>
    Public ReadOnly Property TrainingDayCount As Integer
        Get
            Return Days.Where(Function(d) Not d.IsRestDay AndAlso Not d.IsSuspended).Count()
        End Get
    End Property

    Public ReadOnly Property CompletedDayCount As Integer
        Get
            Return Days.Where(Function(d) Not d.IsRestDay AndAlso Not d.IsSuspended AndAlso d.IsCompleted).Count()
        End Get
    End Property

    Public ReadOnly Property ProgressPercent As Integer
        Get
            If TrainingDayCount = 0 Then Return 0
            Return CInt(Math.Round(CompletedDayCount * 100.0 / TrainingDayCount))
        End Get
    End Property

    Public ReadOnly Property WeekRangeText As String
        Get
            Return AppDates.FormatWeekRange(WeekStart)
        End Get
    End Property

    Public ReadOnly Property WeekParam As String
        Get
            Return AppDates.WeekStartParam(WeekStart)
        End Get
    End Property
End Class

Public Class TrainingDay
    ''' <summary>Entrenamiento del club del que se copió este día (TrainingDays.ClubWorkoutId), o Nothing.</summary>
    Public Property ClubWorkoutId As Integer?

    Public ReadOnly Property IsClubWorkout As Boolean
        Get
            Return ClubWorkoutId.HasValue
        End Get
    End Property

    ''' <summary>Evento del club ese día (lo rellena la página), p. ej. «Local reservado: …».</summary>
    Public Property ClubEventText As String
    Public Property ClubEventCss As String

    Public ReadOnly Property HasClubEvent As Boolean
        Get
            Return Not String.IsNullOrEmpty(ClubEventText)
        End Get
    End Property

    Public Property TrainingDayId As Integer
    Public Property TrainingId As Integer
    Public Property DayIndex As Integer
    Public Property TrainingDate As Date
    Public Property Title As String
    Public Property Focus As String
    Public Property IsRestDay As Boolean
    ''' <summary>Suspendido por el usuario (TrainingDays.IsSuspended): se ve, pero no cuenta como pendiente.</summary>
    Public Property IsSuspended As Boolean
    Public Property EstimatedMinutes As Integer
    Public Property Participants As Integer = 1
    ''' <summary>Material del que hay para los dos (0.151, script 028): bits de dbo.Equipment. Nothing = nunca elegido.</summary>
    Public Property PairEquipmentMask As Integer?
    ''' <summary>Cuenta atrás antes del primer bloque (0.154, script 029; 0 = se empieza directamente).</summary>
    Public Property StartRestSeconds As Integer = WorkoutGenerator.DefaultStartRestSeconds

    ''' <summary>Material elegido para este día (0.160); Nothing = el de su semana.</summary>
    Public Property DayEquipmentMask As Integer?

    ''' <summary>Se hace en pareja (PairWorkout). Los días hechos antes de la 0.151 con «2 personas» se quedan como se hicieron.</summary>
    Public ReadOnly Property IsPair As Boolean
        Get
            Return Participants = 2 AndAlso (PairEquipmentMask.HasValue OrElse Not IsCompleted)
        End Get
    End Property

    Public Property WeekStart As Date
    Public Property EquipmentText As String
    Public Property IncludeBoxing As Boolean
    Public Property BlockCount As Integer
    Public Property ExerciseCount As Integer
    Public Property CompletedSessionCount As Integer
    Public Property LastCompletedAt As DateTime?
    Public Property LastDurationSeconds As Integer
    Public Property Blocks As New List(Of TrainingBlock)

    Public ReadOnly Property IsCompleted As Boolean
        Get
            Return CompletedSessionCount > 0
        End Get
    End Property

    Public ReadOnly Property DayName As String
        Get
            Return AppDates.DayName(TrainingDate)
        End Get
    End Property

    Public ReadOnly Property DayShort As String
        Get
            Return AppDates.DayShort(TrainingDate)
        End Get
    End Property

    Public ReadOnly Property DateNumber As Integer
        Get
            Return TrainingDate.Day
        End Get
    End Property

    Public ReadOnly Property IsToday As Boolean
        Get
            Return TrainingDate.Date = Date.Today
        End Get
    End Property

    Public ReadOnly Property StatusLabel As String
        Get
            If IsRestDay Then Return "Descanso"
            If IsCompleted Then Return "Completado"
            If IsSuspended Then Return "Suspendido"
            If IsToday Then Return "Hoy"
            If TrainingDate.Date > Date.Today Then Return "Planificado"
            Return "Pendiente"
        End Get
    End Property

    Public ReadOnly Property DurationText As String
        Get
            If IsRestDay Then Return "Recuperación"
            If IsCompleted AndAlso LastDurationSeconds > 0 Then Return AppDates.FormatDuration(LastDurationSeconds)
            Return EstimatedMinutes.ToString(CultureInfo.InvariantCulture) & " min"
        End Get
    End Property

    Public ReadOnly Property SummaryText As String
        Get
            If IsRestDay Then Return "Movilidad suave, paseo y estiramientos. El descanso también entrena."
            Dim text = BlockCount.ToString(CultureInfo.InvariantCulture) & " bloques · " & ExerciseCount.ToString(CultureInfo.InvariantCulture) & " ejercicios"
            If Participants > 1 Then text &= " · " & ParticipantsText
            Return text
        End Get
    End Property

    Public ReadOnly Property ParticipantsText As String
        Get
            If Participants <= 1 Then Return "Individual"
            If Participants = 2 Then Return "En pareja"
            If Participants >= 9 Then Return "9+ personas"
            Return Participants.ToString(CultureInfo.InvariantCulture) & " personas"
        End Get
    End Property

    Public ReadOnly Property CardCss As String
        Get
            Dim classes As New List(Of String) From {"day-card"}
            If IsRestDay Then classes.Add("is-rest")
            If IsSuspended AndAlso Not IsCompleted Then classes.Add("is-suspended")
            If IsCompleted Then classes.Add("is-completed")
            If IsToday Then classes.Add("is-today")
            Return String.Join(" ", classes)
        End Get
    End Property

    ''' <summary>Se puede copiar a otro día (0.102): cualquier entrenamiento, hecho o no.</summary>
    Public ReadOnly Property CanCopy As Boolean
        Get
            Return Not IsRestDay
        End Get
    End Property

    ''' <summary>Se puede mover de día o suspender: entrenamientos aún sin hacer.</summary>
    Public ReadOnly Property CanReschedule As Boolean
        Get
            Return Not IsRestDay AndAlso Not IsCompleted
        End Get
    End Property

    Public ReadOnly Property TrainingDateParam As String
        Get
            Return TrainingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property StripCss As String
        Get
            Dim classes As New List(Of String) From {"week-strip-day"}
            If IsRestDay Then classes.Add("is-rest")
            If IsSuspended AndAlso Not IsCompleted Then classes.Add("is-suspended")
            If IsCompleted Then classes.Add("is-completed")
            If IsToday Then classes.Add("is-today")
            Return String.Join(" ", classes)
        End Get
    End Property

    Public ReadOnly Property DayUrl As String
        Get
            Return "Day.aspx?id=" & TrainingDayId.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property WeekUrl As String
        Get
            Return "Week.aspx?week=" & AppDates.WeekStartParam(WeekStart) & "#day-" & TrainingDayId.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property CompletedText As String
        Get
            If Not IsCompleted OrElse Not LastCompletedAt.HasValue Then Return ""
            Return "Última sesión: " & LastCompletedAt.Value.ToString("d MMM · HH:mm", CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property
End Class

Public Class TrainingBlock
    Public Property BlockId As Integer
    Public Property TrainingDayId As Integer
    Public Property BlockOrder As Integer
    Public Property Title As String
    Public Property BlockType As String
    Public Property Rounds As Integer
    Public Property RestSeconds As Integer
    ''' <summary>Descanso después de este bloque, antes del siguiente (0.97; 2 min por defecto).</summary>
    Public Property RestAfterSeconds As Integer = WorkoutGenerator.DefaultBlockRestSeconds
    ''' <summary>Material elegido a mano para el bloque (0.139, script 027): bits de dbo.Equipment, 0 = sin material. Nothing = el de sus ejercicios.</summary>
    Public Property EquipmentMask As Integer?
    ''' <summary>Mensaje de la pausa de antes de este bloque (0.179, script 036); "" = sin mensaje.</summary>
    Public Property PrepMessage As String = ""
    Public Property Notes As String
    Public Property Exercises As New List(Of TrainingExercise)

    Public ReadOnly Property RestAfterText As String
        Get
            Return If(RestAfterSeconds <= 0, "Sin descanso", AppDates.FormatSeconds(RestAfterSeconds))
        End Get
    End Property

    Public ReadOnly Property BlockTypeCss As String
        Get
            Dim value = If(BlockType, "").ToLowerInvariant()
            value = value.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
            Return value.Replace(" ", "-")
        End Get
    End Property

    Public ReadOnly Property Icon As String
        Get
            Select Case BlockTypeCss
                Case "calentamiento"
                    Return Svg("<circle cx=""12"" cy=""12"" r=""4""/><path d=""M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4""/>")
                Case "fuerza"
                    Return Svg("<path d=""M4 9v6M7 6.5v11M17 6.5v11M20 9v6M7 12h10""/>")
                Case "metabolico"
                    Return Svg("<path d=""M13 2 5 13h6l-1 9 9-12h-6l1-8z""/>")
                Case "boxeo"
                    Return Svg("<path d=""M7.5 12.5V8.8c0-2 1.4-3.3 3.4-3.3h2c2 0 3.3 1.3 3.3 3.3v4.4c0 1.4-.6 2.4-1.9 2.9l-3.8 1.4c-1.7.6-3-.4-3-2.2z""/><path d=""M10.5 5.5v6M13.2 5.5v5.5""/><path d=""M7.5 13c-1.3.1-2.2 1-2.2 2.2 0 1.1.8 1.9 1.9 1.9""/>")
                Case "core"
                    Return Svg("<circle cx=""12"" cy=""12"" r=""8""/><circle cx=""12"" cy=""12"" r=""3.5""/><circle cx=""12"" cy=""12"" r=""0.8"" fill=""currentColor"" stroke=""none""/>")
                Case "pareja", "grupo"
                    Return Svg("<circle cx=""9"" cy=""8"" r=""3""/><circle cx=""17"" cy=""9"" r=""2.5""/><path d=""M3.5 19c.6-3.2 2.8-5 5.5-5s4.9 1.8 5.5 5M14.5 14.3c.8-.5 1.6-.8 2.5-.8 2.2 0 3.9 1.5 4.4 4""/>")
                Case "movilidad"
                    Return Svg("<circle cx=""12"" cy=""5"" r=""2""/><path d=""M5 9l7 2 7-2M12 11v4l-4 6M12 15l4 6""/>")
                Case Else
                    Return Svg("<circle cx=""12"" cy=""12"" r=""8""/><path d=""M12 8v4l2.5 2""/>")
            End Select
        End Get
    End Property

    Private Shared Function Svg(content As String) As String
        Return "<svg viewBox=""0 0 24 24"" width=""22"" height=""22"" fill=""none"" stroke=""currentColor"" stroke-width=""1.8"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true"">" & content & "</svg>"
    End Function

    Public ReadOnly Property ExerciseCount As Integer
        Get
            Return Exercises.Count
        End Get
    End Property

    ''' <summary>Material que necesita el bloque: el elegido a mano (0.139) o, si no, el de sus ejercicios (vacío = solo peso corporal).</summary>
    Public ReadOnly Property EquipmentNeeded As List(Of String)
        Get
            Return If(EquipmentMask.HasValue, EquipmentInfo.Names(EquipmentMask.Value), ExerciseEquipment)
        End Get
    End Property

    ''' <summary>Material de los ejercicios del bloque, sin repetir.</summary>
    Public ReadOnly Property ExerciseEquipment As List(Of String)
        Get
            Dim result As New List(Of String)
            For Each exercise In Exercises
                For Each name In exercise.EquipmentNames
                    If Not result.Contains(name, StringComparer.OrdinalIgnoreCase) Then result.Add(name)
                Next
            Next
            Return result
        End Get
    End Property

    ''' <summary>Tiene algún ejercicio de saco que hoy se hace con manoplas (en pareja, 0.157).</summary>
    Public ReadOnly Property HasMitts As Boolean
        Get
            Return Exercises.Any(Function(e) e.IsMitts)
        End Get
    End Property

    ''' <summary>Título, material y material de los ejercicios tal como se ven hoy; para guardar o editar, los normales.</summary>
    Public ReadOnly Property ShownTitle As String
        Get
            Return If(HasMitts, PairWorkout.MittsText(Title), Title)
        End Get
    End Property

    Public ReadOnly Property ShownEquipment As List(Of String)
        Get
            Return If(HasMitts, PairWorkout.MittsEquipment(EquipmentNeeded), EquipmentNeeded)
        End Get
    End Property

    Public ReadOnly Property ShownExerciseEquipment As List(Of String)
        Get
            Return If(HasMitts, PairWorkout.MittsEquipment(ExerciseEquipment), ExerciseEquipment)
        End Get
    End Property

    Public ReadOnly Property EquipmentNeededText As String
        Get
            Dim items = EquipmentNeeded
            Return If(items.Count = 0, "Sin material: peso corporal", "Material: " & String.Join(" · ", items))
        End Get
    End Property

    Public ReadOnly Property MetaText As String
        Get
            If Exercises.Count = 0 Then Return "Sin ejercicios"
            Select Case BlockTypeCss
                Case "calentamiento"
                    Return Exercises.Count.ToString(CultureInfo.InvariantCulture) & " movimientos de activación"
                Case "boxeo"
                    Dim seconds = Exercises.Select(Function(e) e.Seconds.GetValueOrDefault()).DefaultIfEmpty(180).Max()
                    Dim perPerson = If(HasMitts, " cada uno", "")
                    ' Una sola ronda (p. ej. el saco): cada ejercicio es un asalto.
                    If Rounds <= 1 Then Return Exercises.Count.ToString(CultureInfo.InvariantCulture) & If(Exercises.Count = 1, " asalto", " asaltos") & perPerson & " · " & AppDates.FormatSeconds(seconds) & " por asalto"
                    Return Rounds.ToString(CultureInfo.InvariantCulture) & " rondas" & perPerson & " · " & AppDates.FormatSeconds(seconds) & " por ronda"
                Case "metabolico"
                    Return Rounds.ToString(CultureInfo.InvariantCulture) & " rondas · " & Exercises.Count.ToString(CultureInfo.InvariantCulture) & " estaciones"
                Case Else
                    Return Exercises.Count.ToString(CultureInfo.InvariantCulture) & " ejercicios · " & TotalSets.ToString(CultureInfo.InvariantCulture) & " series totales"
            End Select
        End Get
    End Property

    Public ReadOnly Property TotalSets As Integer
        Get
            Return Exercises.Sum(Function(e) e.EffectiveSets)
        End Get
    End Property
End Class

Public Class TrainingExercise
    Public Property TrainingExerciseId As Integer
    Public Property BlockId As Integer
    Public Property ExerciseOrder As Integer
    Public Property ExerciseId As Integer?
    Public Property Name As String
    Public Property MetricType As String
    Public Property Sets As Integer
    Public Property Reps As Integer?
    Public Property Seconds As Integer?
    Public Property RestSeconds As Integer
    ''' <summary>Tiempo límite de cada serie en segundos (0.173, script 034): en vez de descansar, se tiene ese tiempo para llegar a las repeticiones. Nothing = con descanso.</summary>
    Public Property TimeCapSeconds As Integer?
    Public Property Instructions As String
    Public Property EquipmentText As String
    ''' <summary>Vídeo o imagen del ejercicio del catálogo (Exercises.MediaUrl).</summary>
    Public Property MediaUrl As String
    ''' <summary>Clave del ejercicio en el catálogo inicial (Exercises.SeedKey); solo para elegir la animación 3D.</summary>
    Public Property SeedKey As String

    ''' <summary>Asalto de duración fija (0.175): al generar el plan, WeekAdaptation no le cambia los minutos. No se guarda.</summary>
    Friend Property KeepSeconds As Boolean

    ''' <summary>Animación 3D (0.174, Exercise3D); "" si no tiene. Va antes que el GIF, que queda de reserva.</summary>
    Public ReadOnly Property Model3D As String
        Get
            Return Exercise3D.ModelFor(SeedKey, Name)
        End Get
    End Property

    ''' <summary>GIF o imagen del catálogo; "" si no hay.</summary>
    Public ReadOnly Property ImageUrl As String
        Get
            Return If(HasImage, MediaUrl.Trim(), "")
        End Get
    End Property

    ''' <summary>True si hay algo que ver con el ojo: animación 3D o GIF.</summary>
    Public ReadOnly Property HasAnimation As Boolean
        Get
            Return HasImage OrElse Model3D.Length > 0
        End Get
    End Property

    Public ReadOnly Property HasMedia As Boolean
        Get
            Return ExerciseMedia.IsSafe(MediaUrl)
        End Get
    End Property

    Public ReadOnly Property HasImage As Boolean
        Get
            Return ExerciseMedia.IsImage(MediaUrl)
        End Get
    End Property

    Public ReadOnly Property HasVideoLink As Boolean
        Get
            Return HasMedia AndAlso Not HasImage
        End Get
    End Property

    ''' <summary>Búsqueda de Shorts de YouTube con el nombre del ejercicio (enlace, se abre en otra pestaña).</summary>
    Public ReadOnly Property YouTubeShortsUrl As String
        Get
            Return YouTubeShorts.SearchUrl(ShownName)
        End Get
    End Property

    Public ReadOnly Property IsTimed As Boolean
        Get
            Return String.Equals(MetricType, "time", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public ReadOnly Property Prescription As String
        Get
            Dim safeSets = EffectiveSets
            If RunsByTime Then
                Dim secs = If(Seconds.GetValueOrDefault() > 0, Seconds.GetValueOrDefault(), 30)
                Return If(safeSets > 1, safeSets.ToString(CultureInfo.InvariantCulture) & " × " & AppDates.FormatSeconds(secs), AppDates.FormatSeconds(secs))
            End If
            Dim safeReps = EffectiveReps
            Return If(safeSets > 1, safeSets.ToString(CultureInfo.InvariantCulture) & " × " & safeReps.ToString(CultureInfo.InvariantCulture) & " reps", safeReps.ToString(CultureInfo.InvariantCulture) & " reps")
        End Get
    End Property

    ''' <summary>Cantidad para el resumen del entrenamiento (0.141.1): «3 × 15» sin «reps»; por tiempo, como Prescription.</summary>
    Public ReadOnly Property SummaryAmount As String
        Get
            If RunsByTime Then Return Prescription
            Dim safeReps = EffectiveReps
            Return EffectiveSets.ToString(CultureInfo.InvariantCulture) & " × " & safeReps.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Va con tiempo límite (solo los ejercicios por repeticiones).</summary>
    Public ReadOnly Property HasTimeCap As Boolean
        Get
            Return Not IsTimed AndAlso TimeCapSeconds.GetValueOrDefault() > 0
        End Get
    End Property

    ''' <summary>Lo que dura una serie: su tiempo, su límite o, por repeticiones, lo que se calcula.</summary>
    Public ReadOnly Property WorkSeconds As Integer
        Get
            If IsTimed Then Return Seconds.GetValueOrDefault(30)
            Return If(HasTimeCap, TimeCapSeconds.Value, PairWorkout.RepsSetSeconds)
        End Get
    End Property

    ''' <summary>Prescription y, si lo lleva, el tiempo límite (listas de favoritos).</summary>
    Public ReadOnly Property DoseText As String
        Get
            Return If(HasTimeCap, Prescription & ", límite " & AppDates.FormatSeconds(TimeCapSeconds.Value), Prescription)
        End Get
    End Property

    Public ReadOnly Property RestText As String
        Get
            If HasTimeCap Then Return "Límite " & AppDates.FormatSeconds(TimeCapSeconds.Value)
            If EffectiveRestSeconds <= 0 Then Return "Sin descanso"
            Return "Descanso " & AppDates.FormatSeconds(EffectiveRestSeconds)
        End Get
    End Property

    ''' <summary>Modo elegido a mano para entrenar en pareja (0.151, script 028): PairWorkout.Synchro / IGoYouGo; Nothing = automático.</summary>
    Public Property PairChoice As Integer?
    ''' <summary>Modo en un día en pareja (lo rellena PairWorkout.Apply; 0 = individual).</summary>
    Public Property PairMode As Integer
    ''' <summary>En pareja, no hay material de este ejercicio para los dos.</summary>
    Public Property PairSharesGear As Boolean

    Public ReadOnly Property IsPairExercise As Boolean
        Get
            Return PairMode <> 0
        End Get
    End Property

    Public ReadOnly Property IsTurns As Boolean
        Get
            Return PairMode = PairWorkout.IGoYouGo
        End Get
    End Property

    ''' <summary>Ejercicio de saco en pareja (0.157): con manoplas, siempre por tiempo y las mismas rondas para cada uno.</summary>
    Public ReadOnly Property IsMitts As Boolean
        Get
            Return PairMode = PairWorkout.Mitts
        End Get
    End Property

    ''' <summary>Series que se hacen hoy: con manoplas, el doble (en unas pega uno y en otras el otro).</summary>
    Public ReadOnly Property EffectiveSets As Integer
        Get
            Return Math.Max(1, Sets) * If(IsMitts, 2, 1)
        End Get
    End Property

    ''' <summary>Nombre, instrucciones y material tal como se ven hoy; para guardar o editar, los normales.</summary>
    Public ReadOnly Property ShownName As String
        Get
            Return If(IsMitts, PairWorkout.MittsText(Name), Name)
        End Get
    End Property

    Public ReadOnly Property ShownInstructions As String
        Get
            Return If(IsMitts, PairWorkout.MittsInstructions(Instructions), Instructions)
        End Get
    End Property

    Public ReadOnly Property ShownEquipment As List(Of String)
        Get
            Return If(IsMitts, PairWorkout.MittsEquipment(EquipmentNames), EquipmentNames)
        End Get
    End Property

    ''' <summary>Se puede cambiar de modo: por repeticiones y con material para los dos (o sin material).</summary>
    Public ReadOnly Property CanChoosePairMode As Boolean
        Get
            Return IsPairExercise AndAlso Not IsTimed AndAlso Not PairSharesGear
        End Get
    End Property

    Public ReadOnly Property PairText As String
        Get
            If Not IsPairExercise Then Return ""
            If IsMitts Then Return EquipmentInfo.ManoplasName
            Return If(IsTurns, "I go, you go", "Synchro")
        End Get
    End Property

    ''' <summary>Repeticiones con las que se hace por turnos un ejercicio que en individual va por tiempo (PairWorkout.Apply).</summary>
    Public Property PairReps As Integer?

    ''' <summary>Se hace por tiempo tal como toca hoy (en pareja, un ejercicio por tiempo puede ir por repeticiones).</summary>
    Public ReadOnly Property RunsByTime As Boolean
        Get
            Return IsTimed AndAlso Not PairReps.HasValue
        End Get
    End Property

    ''' <summary>Repeticiones que se hacen hoy.</summary>
    Public ReadOnly Property EffectiveReps As Integer
        Get
            If PairReps.HasValue Then Return PairReps.Value
            Return If(Reps.GetValueOrDefault() > 0, Reps.GetValueOrDefault(), 10)
        End Get
    End Property

    ''' <summary>Descanso real: por turnos se descuenta lo que ya se descansa mientras trabaja el otro. Con tiempo límite, ninguno (se descansa lo que sobre).</summary>
    Public ReadOnly Property EffectiveRestSeconds As Integer
        Get
            If HasTimeCap Then Return 0
            Return If(IsTurns, PairWorkout.RestAfterTurns(RestSeconds), RestSeconds)
        End Get
    End Property

    Public ReadOnly Property EquipmentLabel As String
        Get
            If String.IsNullOrWhiteSpace(EquipmentText) Then Return "Peso corporal"
            Return EquipmentText
        End Get
    End Property

    ''' <summary>Material del ejercicio, sin repetir (vacío = solo peso corporal).</summary>
    Public ReadOnly Property EquipmentNames As List(Of String)
        Get
            Return EquipmentInfo.SplitNames(EquipmentText)
        End Get
    End Property
End Class

''' <summary>Enlace a la búsqueda de Shorts de YouTube de un ejercicio (mismo formato que Scripts/workout-player.js).</summary>
Public NotInheritable Class YouTubeShorts
    Public Shared Function SearchUrl(exerciseName As String) As String
        Dim query = (If(exerciseName, "").Trim() & " ejercicio técnica #shorts").Trim()
        Return "https://www.youtube.com/results?search_query=" & Uri.EscapeDataString(query)
    End Function
End Class

Public Class SessionSummary
    Public Property SessionId As Integer
    Public Property TrainingDayId As Integer
    Public Property Title As String
    Public Property Focus As String
    Public Property TrainingDate As Date
    Public Property WeekStart As Date
    Public Property DurationSeconds As Integer
    Public Property TotalSets As Integer
    Public Property ExercisesCompleted As Integer
    Public Property Participants As Integer = 1
    Public Property CompletedAt As DateTime
    ''' <summary>Esfuerzo percibido 1-10 (Nothing si no se valoró).</summary>
    Public Property Effort As Integer?
    Public Property Notes As String
    ''' <summary>Kilocalorías aproximadas (CalorieEstimator); 0 si no se han calculado.</summary>
    Public Property Calories As Integer

    Public ReadOnly Property CaloriesText As String
        Get
            Return CalorieEstimator.Text(Calories)
        End Get
    End Property

    Public ReadOnly Property HasCalories As Boolean
        Get
            Return Calories > 0
        End Get
    End Property

    Public ReadOnly Property HasEffort As Boolean
        Get
            Return Effort.HasValue
        End Get
    End Property

    Public ReadOnly Property EffortText As String
        Get
            If Not Effort.HasValue Then Return ""
            Return "Esfuerzo " & Effort.Value.ToString(CultureInfo.InvariantCulture) & "/10"
        End Get
    End Property

    ''' <summary>Clase CSS por tramo de esfuerzo: suave (1-4), medio (5-7), duro (8-10).</summary>
    Public ReadOnly Property EffortCss As String
        Get
            If Not Effort.HasValue Then Return ""
            If Effort.Value >= 8 Then Return "is-hard"
            If Effort.Value >= 5 Then Return "is-medium"
            Return "is-easy"
        End Get
    End Property

    Public ReadOnly Property HasNotes As Boolean
        Get
            Return Not String.IsNullOrWhiteSpace(Notes)
        End Get
    End Property

    Public ReadOnly Property DurationText As String
        Get
            Return AppDates.FormatDuration(DurationSeconds)
        End Get
    End Property

    Public ReadOnly Property DateNumber As Integer
        Get
            Return TrainingDate.Day
        End Get
    End Property

    Public ReadOnly Property MonthShort As String
        Get
            Return AppDates.ShortMonth(TrainingDate.Month)
        End Get
    End Property

    Public ReadOnly Property DateText As String
        Get
            Return AppDates.FormatShortDate(TrainingDate) & " · " & TrainingDate.ToString("HH:mm", CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property

    Public ReadOnly Property DayUrl As String
        Get
            Return "Day.aspx?id=" & TrainingDayId.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property CompletedTimeText As String
        Get
            Return CompletedAt.ToString("HH:mm", CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property

    Public ReadOnly Property SetsText As String
        Get
            Dim text = TotalSets.ToString(CultureInfo.InvariantCulture) & " series"
            If Participants > 1 Then
                text &= If(Participants = 2, " · en pareja", If(Participants >= 9, " · 9+ personas", " · " & Participants.ToString(CultureInfo.InvariantCulture) & " personas"))
            End If
            Return text
        End Get
    End Property
End Class

''' <summary>Primeros pasos de un usuario nuevo en el inicio (0.165).</summary>
Public Class FirstSteps
    Public Property IsVisible As Boolean
    Public Property HasWorkout As Boolean
    Public Property HasSession As Boolean
    Public Property HasRating As Boolean
    ''' <summary>El entrenamiento sin hacer más cercano (0 = ninguno).</summary>
    Public Property NextDayId As Integer
    ''' <summary>El último entrenamiento hecho (0 = ninguno).</summary>
    Public Property LastDoneDayId As Integer
End Class

Public Class DashboardStats
    Public Property TotalSessions As Integer
    Public Property TotalMinutes As Integer
    Public Property MonthSessions As Integer
    Public Property StreakDays As Integer
End Class

''' <summary>Sesión de surf apuntada por el usuario (dbo.SurfSessions).</summary>
Public Class SurfSession
    Public Property SurfSessionId As Integer
    Public Property SessionDate As Date
    Public Property DurationMinutes As Integer
    Public Property Spot As String
    ''' <summary>Clave del spot en SurfSpots (Nothing = otro sitio o sesión antigua).</summary>
    Public Property SpotKey As String
    Public Property SpotLatitude As Double?
    Public Property SpotLongitude As Double?
    ''' <summary>Condiciones del día en el spot (Open-Meteo); Nothing si aún no se tienen.</summary>
    Public Property Conditions As SurfConditions

    ''' <summary>Energía de las olas en kJ (Surf-Forecast o escrita a mano, 0.169); Nothing si no se sabe.</summary>
    Public Property WaveEnergy As Integer?
    ''' <summary>Franja de Surf-Forecast (AM, PM, Night) o «manual».</summary>
    Public Property WaveEnergySource As String

    Public ReadOnly Property WaveEnergyText As String
        Get
            Return If(WaveEnergy.HasValue, WaveEnergy.Value.ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & " kJ", "")
        End Get
    End Property

    Public ReadOnly Property HasConditions As Boolean
        Get
            Return Conditions IsNot Nothing AndAlso Conditions.HasData
        End Get
    End Property

    Public Property Notes As String
    Public Property CreatedAt As DateTime
    Public Property Calories As Integer

    Public ReadOnly Property DateIso As String
        Get
            Return SessionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property DurationText As String
        Get
            Return AppDates.FormatDuration(DurationMinutes * 60)
        End Get
    End Property

    Public ReadOnly Property CaloriesText As String
        Get
            Return CalorieEstimator.Text(Calories)
        End Get
    End Property

    Public ReadOnly Property Title As String
        Get
            Return If(String.IsNullOrWhiteSpace(Spot), "Surf", "Surf · " & Spot.Trim())
        End Get
    End Property

    Public ReadOnly Property HasNotes As Boolean
        Get
            Return Not String.IsNullOrWhiteSpace(Notes)
        End Get
    End Property

    Public ReadOnly Property DateText As String
        Get
            Return SessionDate.ToString("dddd, d 'de' MMMM", CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property
End Class

Public Class CalendarCell
    Public Property CellDate As Date?
    Public Property DayNumber As Integer
    Public Property IsCurrentMonth As Boolean
    Public Property IsToday As Boolean
    Public Property IsRestDay As Boolean
    Public Property HasTraining As Boolean
    Public Property IsCompleted As Boolean
    Public Property Title As String
    Public Property StatusText As String
    Public Property Url As String
    ''' <summary>Entrenamientos de ese día (puede haber varios), para arrastrarlos a otra fecha.</summary>
    Public Property Workouts As New List(Of TrainingDay)
    Public Property IsSuspended As Boolean
    ''' <summary>Se puede añadir un entrenamiento: día sin entrenamientos (vacío o de descanso) a ±60 días de hoy.</summary>
    Public Property CanAdd As Boolean

    Public ReadOnly Property DateParam As String
        Get
            Return If(CellDate.HasValue, CellDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "")
        End Get
    End Property

    ''' <summary>Evento del club ese día (ClubEvents), o vacío.</summary>
    Public Property EventText As String
    Public Property EventCss As String

    Public ReadOnly Property HasEvent As Boolean
        Get
            Return Not String.IsNullOrEmpty(EventText)
        End Get
    End Property

    Public ReadOnly Property IsBlank As Boolean
        Get
            Return Not CellDate.HasValue
        End Get
    End Property

    Public ReadOnly Property CssClass As String
        Get
            Dim classes As New List(Of String) From {"cal-cell"}
            If Not CellDate.HasValue Then
                classes.Add("is-blank")
                Return String.Join(" ", classes)
            End If
            If Not IsCurrentMonth Then classes.Add("is-outside")
            If IsToday Then classes.Add("is-today")
            If IsRestDay Then classes.Add("is-rest")
            If HasTraining Then classes.Add("has-training")
            If IsCompleted Then classes.Add("is-completed")
            If IsSuspended Then classes.Add("is-suspended")
            Return String.Join(" ", classes)
        End Get
    End Property
End Class
